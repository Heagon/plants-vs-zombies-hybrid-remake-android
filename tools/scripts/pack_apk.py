"""Fast & size-optimized Android APK builder for PvZ Hybrid Remake v0.34 (Godot 4.7 + .NET 9).

Copies unchanged entries from the official APK, applies one or more overlay directories
(trilingual assets, localized WebP textures, shared fontdata, patched project.binary),
prunes removed duplicate entries from both the APK and assets.sparsepck (GDPC v4),
updates PlantsVsZombies.deps.json & .dotnet-publish-manifest (SHA-512), uses max DEFLATE level 9
(including raw ETC2 .ctex files matching official .ctexarray compression), aligns STORED entries
(4096B for .so, 4B for others), and signs with Heagon's release keystore.
"""
import argparse
import base64
import hashlib
import json
import os
import re
import shutil
import struct
import subprocess
import time
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OFFICIAL_APK = os.path.join(ROOT, "source", "PvZ_Hybrid_Remake_0.34_Official.apk")
MANIFEST_APK = os.path.join(ROOT, "work", "manifest_shell.apk")
JAVA = os.environ.get("PVZ_JAVA", "java")
UBER_SIGNER = os.environ.get("PVZ_UBER_SIGNER", "uber-apk-signer.jar")
KEYSTORE = os.environ.get("PVZ_KEYSTORE", "")
KS_ALIAS = os.environ.get("PVZ_KS_ALIAS", "")
KS_PASS = os.environ.get("PVZ_KS_PASS", "")

STORED_EXTS = {".ctex", ".webp", ".png", ".fontdata", ".so", ".arsc", ".dex", ".jar", ".sparsepck", ".prof", ".profm"}
BUILD_RE = re.compile(r"^B\.(\d+)\.(\d+)$")
APK_BUILD_RE = re.compile(r"-B\.(\d+)\.(\d+)\.apk$")
TRILINGUAL_VARIANT = "CN-EN-VI"


def is_signature_entry(path: str) -> bool:
    directory, _, name = path.upper().partition("/")
    return directory == "META-INF" and "/" not in name and (
        name == "MANIFEST.MF"
        or name.startswith("SIG-")
        or name.endswith((".SF", ".RSA", ".DSA", ".EC"))
    )


def is_base_texture(path: str) -> bool:
    return path.startswith("assets/Asset/Texture/") or (
        path.startswith("assets/.godot/imported/") and path.endswith((".ctex", ".ctexarray"))
    )


def resolve_versioned_out_apk(out_apk: str, cli_build: str = "") -> str:
    cfg = os.path.join(ROOT, "build_versions.json")
    default_build = "B.0.6"
    if os.path.isfile(cfg):
        try:
            data = json.load(open(cfg, "r", encoding="utf-8"))
            val = data.get("builds", {}).get("0.34")
            if val and BUILD_RE.match(val):
                default_build = val
        except Exception:
            pass
    build_id = cli_build.strip() if cli_build else ""
    if build_id and not BUILD_RE.match(build_id):
        raise SystemExit(f"Invalid --build '{build_id}': expected B.<major>.<minor> (e.g. B.0.6, B.0.7)")

    parent = os.path.dirname(out_apk)
    bn = os.path.basename(out_apk)
    m = APK_BUILD_RE.search(bn)
    if build_id:
        if m:
            existing = f"B.{m.group(1)}.{m.group(2)}"
            if existing != build_id:
                raise SystemExit(f"Output APK build mismatch: {bn} has {existing}, expected {build_id}")
            return out_apk
        if bn.endswith(".apk"):
            return os.path.join(parent, f"{bn[:-4]}-{build_id}.apk")
    elif bn.startswith("PvZ-Hybrid-Remake") and not m and bn.endswith(".apk"):
        return os.path.join(parent, f"{bn[:-4]}-{default_build}.apk")
    return out_apk


def sha512_b64(data: bytes) -> str:
    return base64.b64encode(hashlib.sha512(data).digest()).decode("ascii")


def update_deps_json(orig_bytes: bytes, extra_dlls: list[str]) -> bytes:
    deps = json.loads(orig_bytes.decode("utf-8"))
    target_key = next(k for k in deps["targets"] if "android-arm64" in k)
    target = deps["targets"][target_key]
    pvz_key = next(k for k in target if k.startswith("PlantsVsZombies/"))
    pvz_deps = target[pvz_key].setdefault("dependencies", {})
    libs = deps.setdefault("libraries", {})

    for dll_name in extra_dlls:
        asm = dll_name[:-4] if dll_name.lower().endswith(".dll") else dll_name
        pkg_key = f"{asm}/1.0.0"
        pvz_deps[asm] = "1.0.0"
        target[pkg_key] = {
            "runtime": {
                dll_name: {
                    "assemblyVersion": "1.0.0.0",
                    "fileVersion": "1.0.0.0",
                }
            }
        }
        libs[pkg_key] = {
            "type": "project",
            "serviceable": False,
            "sha512": "",
        }
    return (json.dumps(deps, indent=2) + "\n").encode("utf-8")


def update_publish_manifest(orig_bytes: bytes, updated_publish_files: dict[str, bytes]) -> bytes:
    lines = orig_bytes.decode("utf-8").splitlines()
    entries = []
    seen = set()
    for line in lines:
        if not line.strip():
            continue
        fname, hval = line.split("\t", 1)
        if fname in updated_publish_files:
            hval = sha512_b64(updated_publish_files[fname])
        entries.append((fname, hval))
        seen.add(fname)
    for fname, data in sorted(updated_publish_files.items()):
        if fname not in seen:
            entries.append((fname, sha512_b64(data)))
    return ("\n".join(f"{f}\t{h}" for f, h in entries) + "\n").encode("utf-8")


def update_sparsepck(orig_pck: bytes, asset_overrides: dict[str, bytes], removed_assets: set[str]) -> bytes:
    """Update sizes/MD5s, drop pruned assets, and append new entries in Godot 4.7 GDPC v4 assets.sparsepck."""
    magic = orig_pck[:4]
    assert magic == b"GDPC", f"Bad sparsepck magic: {magic!r}"
    ver, maj, min_, pat, flags = struct.unpack_from("<IIIII", orig_pck, 4)
    file_base, dir_base = struct.unpack_from("<QQ", orig_pck, 24)
    assert ver == 4 and dir_base == 104, f"Unexpected GDPC header ver={ver} dir_base={dir_base}"
    header = orig_pck[:104]

    count = struct.unpack_from("<I", orig_pck, 104)[0]
    p = 108
    entries = []
    seen = set()
    pruned = 0
    for _ in range(count):
        plen = struct.unpack_from("<I", orig_pck, p)[0]
        p += 4
        path_raw = orig_pck[p : p + plen]
        path = path_raw.rstrip(b"\x00").decode("utf-8")
        p += plen
        ofs, size = struct.unpack_from("<QQ", orig_pck, p)
        p += 16
        md5 = orig_pck[p : p + 16]
        p += 16
        eflags = struct.unpack_from("<I", orig_pck, p)[0]
        p += 4

        if path in removed_assets and path not in asset_overrides:
            pruned += 1
            continue

        if path in asset_overrides:
            new_data = asset_overrides[path]
            size = len(new_data)
            md5 = hashlib.md5(new_data).digest()
        entries.append((path, ofs, size, md5, eflags))
        seen.add(path)

    for path, new_data in sorted(asset_overrides.items()):
        if path in seen or path == "assets.sparsepck" or path.startswith("dexopt/"):
            continue
        entries.append((path, 0, len(new_data), hashlib.md5(new_data).digest(), 0))

    if pruned:
        print(f"Pruned {pruned} removed entries from assets.sparsepck")

    out = bytearray(header)
    out.extend(struct.pack("<I", len(entries)))
    for path, ofs, size, md5, eflags in entries:
        pb = path.encode("utf-8")
        pad = (4 - (len(pb) % 4)) % 4
        padded = pb + (b"\x00" * pad)
        out.extend(struct.pack("<I", len(padded)))
        out.extend(padded)
        out.extend(struct.pack("<QQ", ofs, size))
        out.extend(md5)
        out.extend(struct.pack("<I", eflags))
    return bytes(out)


def align_zip_entry(zout_fp, zout: zipfile.ZipFile, arcname: str, data: bytes, compress_type: int, align: int = 4):
    zi = zipfile.ZipInfo(arcname)
    zi.compress_type = compress_type
    zi.create_system = 3
    zi.external_attr = 0o100644 << 16
    if compress_type == zipfile.ZIP_STORED:
        zout_fp.flush()
        cur_pos = zout_fp.tell()
        header_len = 30 + len(arcname.encode("utf-8"))
        rem = (cur_pos + header_len) % align
        if rem != 0:
            pad_needed = align - rem
            if pad_needed < 4:
                pad_needed += align
            extra_data_len = pad_needed - 4
            zi.extra = struct.pack("<HH", 0xD935, extra_data_len) + (b"\x00" * extra_data_len)
    zout.writestr(zi, data, compress_type=compress_type)


def is_raw_etc2_ctex(arc: str, data: bytes) -> bool:
    """Detect raw uncompressed ETC2/VRAM GST2 .ctex (data_format == 0) which compresses ~46% with DEFLATE."""
    return arc.endswith(".ctex") and len(data) >= 40 and data[:4] == b"GST2" and struct.unpack_from("<I", data, 36)[0] == 0


def build_apk(
    overlay_dirs: list[str],
    out_apk: str,
    use_manifest_shell: bool = True,
    removed_entries: set[str] | None = None,
    compress_etc2_ctex: bool = True,
    compress_level: int = 9,
    fix_chinese_sandbox: bool = False,
    preserve_base_textures: bool = True,
):
    t0 = time.time()
    removed_entries = set(removed_entries or ())

    # Merge overlays in order (later overlays override earlier ones)
    overrides: dict[str, bytes] = {}
    for odir in overlay_dirs:
        if odir and os.path.isdir(odir):
            cnt = 0
            for r, _, files in os.walk(odir):
                for fn in files:
                    fp = os.path.join(r, fn)
                    rel = os.path.relpath(fp, odir).replace(os.sep, "/")
                    with open(fp, "rb") as f:
                        overrides[rel] = f.read()
                    cnt += 1
            print(f"Loaded overlay {odir}: {cnt} files")

    shell_overrides: dict[str, tuple[bytes, int]] = {}
    shell_has_res = False
    if use_manifest_shell and os.path.isfile(MANIFEST_APK):
        with zipfile.ZipFile(MANIFEST_APK, "r") as zshell:
            for info in zshell.infolist():
                name = info.filename
                if name in ("AndroidManifest.xml", "resources.arsc") or name.startswith("res/"):
                    if name.startswith("res/"):
                        shell_has_res = True
                    ctype = zipfile.ZIP_STORED if (name == "resources.arsc" or name.endswith((".png", ".webp"))) else zipfile.ZIP_DEFLATED
                    shell_overrides[name] = (zshell.read(name), ctype)
    if use_manifest_shell and preserve_base_textures and "AndroidManifest.xml" not in shell_overrides:
        raise ValueError(f"{TRILINGUAL_VARIANT} requires the com.pvzh.rmk manifest shell: {MANIFEST_APK}")

    with zipfile.ZipFile(OFFICIAL_APK, "r") as zin:
        if preserve_base_textures:
            base_textures = {path for path in zin.namelist() if is_base_texture(path)}
            for path in base_textures & overrides.keys():
                del overrides[path]
            removed_entries.difference_update(base_textures)

        if fix_chinese_sandbox:
            scene_path = "assets/Scene/Sandbox/SandboxScreen.tscn"
            old_path = b"res://Asset/Font/SIMHEI.ttf"
            new_path = b"res://Asset/Font/SIMHEI.TTF"
            scene = zin.read(scene_path)
            if scene.count(old_path) != 1:
                raise ValueError("Unexpected Sandbox font reference in the official APK")
            zin.getinfo("assets/Asset/Font/SIMHEI.TTF.import")
            overrides[scene_path] = scene.replace(old_path, new_path)

        pub_prefix = "assets/.godot/mono/publish/arm64/"
        pub_overrides = {
            k[len(pub_prefix):]: v
            for k, v in overrides.items()
            if k.startswith(pub_prefix) and not k.endswith(".dotnet-publish-manifest")
        }
        if pub_overrides:
            extra_dlls = [
                fn for fn in sorted(pub_overrides)
                if fn.endswith(".dll") and (pub_prefix + fn) not in zin.namelist()
            ]
            if extra_dlls and (pub_prefix + "PlantsVsZombies.deps.json") not in overrides:
                deps_orig = zin.read(pub_prefix + "PlantsVsZombies.deps.json")
                new_deps = update_deps_json(deps_orig, extra_dlls)
                overrides[pub_prefix + "PlantsVsZombies.deps.json"] = new_deps
                pub_overrides["PlantsVsZombies.deps.json"] = new_deps
                print(f"Updated PlantsVsZombies.deps.json with {extra_dlls}")

            mf_orig = zin.read(pub_prefix + ".dotnet-publish-manifest")
            new_mf = update_publish_manifest(mf_orig, pub_overrides)
            overrides[pub_prefix + ".dotnet-publish-manifest"] = new_mf
            print(f"Updated .dotnet-publish-manifest ({len(pub_overrides)} files hashed)")

        asset_overrides = {
            k[len("assets/"):]: v
            for k, v in overrides.items()
            if k.startswith("assets/") and k != "assets/assets.sparsepck"
        }
        removed_assets = {
            r[len("assets/"):] for r in removed_entries if r.startswith("assets/")
        }
        if asset_overrides or removed_assets:
            pck_orig = zin.read("assets/assets.sparsepck")
            overrides["assets/assets.sparsepck"] = update_sparsepck(pck_orig, asset_overrides, removed_assets)
            print(f"Updated assets.sparsepck ({len(asset_overrides)} overrides, {len(removed_assets)} removed)")

        unsigned_apk = out_apk + ".unsigned.apk"
        os.makedirs(os.path.dirname(os.path.abspath(out_apk)), exist_ok=True)
        if os.path.exists(unsigned_apk):
            os.remove(unsigned_apk)

        seen_arc = set()
        etc2_deflated_cnt = 0
        with open(unsigned_apk, "wb") as raw_fp:
            with zipfile.ZipFile(raw_fp, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=compress_level) as zout:
                for info in zin.infolist():
                    arc = info.filename
                    if is_signature_entry(arc):
                        continue
                    if arc in removed_entries and arc not in overrides:
                        continue
                    if shell_has_res and arc.startswith("res/") and arc not in shell_overrides:
                        continue
                    seen_arc.add(arc)
                    if arc in shell_overrides:
                        data, ctype = shell_overrides[arc]
                    elif arc in overrides:
                        data = overrides[arc]
                        ctype = info.compress_type
                    else:
                        data = zin.read(arc)
                        ctype = info.compress_type

                    if compress_etc2_ctex and ctype == zipfile.ZIP_STORED and is_raw_etc2_ctex(arc, data):
                        ctype = zipfile.ZIP_DEFLATED
                        etc2_deflated_cnt += 1

                    align = 4096 if arc.endswith(".so") else 4
                    align_zip_entry(raw_fp, zout, arc, data, ctype, align=align)

                for arc, (data, ctype) in sorted(shell_overrides.items()):
                    if arc in seen_arc:
                        continue
                    seen_arc.add(arc)
                    align_zip_entry(raw_fp, zout, arc, data, ctype, align=4)

                for arc, data in sorted(overrides.items()):
                    if arc in seen_arc or is_signature_entry(arc):
                        continue
                    ext = ("." + arc.rsplit(".", 1)[1].lower()) if "." in arc.split("/")[-1] else ""
                    ctype = zipfile.ZIP_STORED if ext in STORED_EXTS else zipfile.ZIP_DEFLATED
                    align = 4096 if arc.endswith(".so") else 4
                    align_zip_entry(raw_fp, zout, arc, data, ctype, align=align)

    print(
        f"Packed unsigned APK in {time.time() - t0:.1f}s "
        f"({os.path.getsize(unsigned_apk):,} bytes, deflate_lvl={compress_level}, etc2_deflated={etc2_deflated_cnt})"
    )

    sign_dir = os.path.join(ROOT, "work", "_sign_tmp")
    shutil.rmtree(sign_dir, ignore_errors=True)
    os.makedirs(sign_dir, exist_ok=True)
    cmd = [
        JAVA, "-jar", UBER_SIGNER,
        "--apks", unsigned_apk,
        "--ks", KEYSTORE,
        "--ksAlias", KS_ALIAS,
        "--ksPass", KS_PASS,
        "--ksKeyPass", KS_PASS,
        "--out", sign_dir,
    ]
    subprocess.run(cmd, check=True)
    signed_files = [f for f in os.listdir(sign_dir) if f.endswith(".apk") and "Signed" in f]
    if not signed_files:
        signed_files = [f for f in os.listdir(sign_dir) if f.endswith(".apk")]
    signed_path = os.path.join(sign_dir, signed_files[0])
    shutil.move(signed_path, out_apk)
    os.remove(unsigned_apk)
    shutil.rmtree(sign_dir, ignore_errors=True)
    print(f"Signed APK ready: {out_apk} ({os.path.getsize(out_apk):,} bytes, total {time.time() - t0:.1f}s)")


def main():
    ap = argparse.ArgumentParser(description="Build & sign optimized PvZ Hybrid Remake Android APK")
    ap.add_argument("overlay_dir", nargs="?", help="Primary overlay directory")
    ap.add_argument("out_apk", help="Output signed APK path")
    ap.add_argument("--extra-overlay", action="append", default=[], help="Additional overlay directory (repeatable)")
    ap.add_argument("--remove-list", default="", help="JSON file listing APK entries to prune")
    ap.add_argument("--no-shell", action="store_true", help="Skip manifest_shell.apk")
    ap.add_argument("--no-etc2-deflate", action="store_true", help="Keep raw ETC2 .ctex stored")
    ap.add_argument("--level", type=int, default=9, help="DEFLATE compression level (default: 9)")
    ap.add_argument("--build", default="", help="Optional Build ID (e.g. B.0.7) to enforce/append -B.x.y.apk")
    ap.add_argument("--variant", choices=[TRILINGUAL_VARIANT], default=TRILINGUAL_VARIANT, help="Localized build variant (default: CN-EN-VI)")
    ap.add_argument("--chinese", action="store_true", help="Keep the official Chinese assets and fix the Sandbox font reference")
    args = ap.parse_args()
    if args.chinese and (args.overlay_dir or args.extra_overlay or args.remove_list):
        ap.error("--chinese cannot be combined with overlays or a removal list")
    if not args.chinese and not args.overlay_dir:
        ap.error(f"overlay_dir is required for {args.variant} builds")
    if not args.chinese and args.no_shell:
        ap.error(f"{args.variant} requires the com.pvzh.rmk manifest shell")

    out_apk = resolve_versioned_out_apk(args.out_apk, args.build)
    removed = set()
    if args.remove_list and os.path.isfile(args.remove_list):
        removed = set(json.load(open(args.remove_list, encoding="utf-8")))

    overlays = [args.overlay_dir] + list(args.extra_overlay)
    build_apk(
        overlays,
        out_apk,
        use_manifest_shell=not (args.no_shell or args.chinese),
        removed_entries=removed,
        compress_etc2_ctex=not (args.no_etc2_deflate or args.chinese),
        compress_level=args.level,
        fix_chinese_sandbox=args.chinese,
        preserve_base_textures=not args.chinese,
    )


if __name__ == "__main__":
    main()
