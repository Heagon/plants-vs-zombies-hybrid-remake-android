"""Fast Android APK builder for PvZ Hybrid Remake v0.33 (Godot 4.7 + .NET 9).

Copies unchanged entries directly from the official APK, applies overlay files
(modified/added assets, patched AndroidManifest.xml/resources.arsc), automatically
updates PlantsVsZombies.deps.json, .dotnet-publish-manifest (SHA-512), and
assets.sparsepck (GDPC v4), aligns STORED entries (4096B for .so, 4B for others),
and signs with Heagon's unified release keystore.
"""
import base64
import hashlib
import json
import os
import shutil
import struct
import subprocess
import sys
import time
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OFFICIAL_APK = os.path.join(ROOT, "source", "PvZ_Hybrid_Remake_0.33_Official.apk")
MANIFEST_APK = os.path.join(ROOT, "work", "manifest_shell.apk")
JAVA = os.environ.get("PVZ_JAVA", "java")
UBER_SIGNER = os.environ.get("PVZ_UBER_SIGNER", "uber-apk-signer.jar")
KEYSTORE = os.environ.get("PVZ_KEYSTORE", "")
KS_ALIAS = os.environ.get("PVZ_KS_ALIAS", "")
KS_PASS = os.environ.get("PVZ_KS_PASS", "")

STORED_EXTS = {".ctex", ".webp", ".png", ".fontdata", ".so", ".arsc", ".dex", ".jar", ".sparsepck", ".prof", ".profm"}


def sha512_b64(data: bytes) -> str:
    return base64.b64encode(hashlib.sha512(data).digest()).decode("ascii")


def update_deps_json(orig_bytes: bytes, extra_dlls: list[str]) -> bytes:
    """Register extra DLLs (e.g. PvzheAddon.dll) in PlantsVsZombies.deps.json."""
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
    """Update SHA-512 base64 hashes in .dotnet-publish-manifest."""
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


def update_sparsepck(orig_pck: bytes, asset_overrides: dict[str, bytes]) -> bytes:
    """Update sizes & MD5s in Godot 4.7 GDPC v4 assets.sparsepck, and append new asset entries.

    asset_overrides keys must be relative to 'assets/' (no leading 'assets/' or 'res://').
    """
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
        # 30-byte local header + filename + extra must place data on `align`-byte boundary
        zout_fp.flush()
        cur_pos = zout_fp.tell()
        header_len = 30 + len(arcname.encode("utf-8"))
        rem = (cur_pos + header_len) % align
        if rem != 0:
            pad_needed = align - rem
            if pad_needed < 4:
                pad_needed += align
            # Standard zipalign extra field: 0xD935 (or 0x0000) header id + u16 data len + zeros
            extra_data_len = pad_needed - 4
            zi.extra = struct.pack("<HH", 0xD935, extra_data_len) + (b"\x00" * extra_data_len)
    zout.writestr(zi, data, compress_type=compress_type)


def build_apk(overlay_dir: str, out_apk: str, use_manifest_shell: bool = True):
    t0 = time.time()
    # Collect overlay files relative to APK root (e.g. 'assets/...')
    overrides: dict[str, bytes] = {}
    if overlay_dir and os.path.isdir(overlay_dir):
        for r, _, files in os.walk(overlay_dir):
            for fn in files:
                fp = os.path.join(r, fn)
                rel = os.path.relpath(fp, overlay_dir).replace(os.sep, "/")
                with open(fp, "rb") as f:
                    overrides[rel] = f.read()

    # Load optional manifest/resources shell from apktool rebuild (AndroidManifest.xml + resources.arsc + res/*)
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

    with zipfile.ZipFile(OFFICIAL_APK, "r") as zin:
        # Auto-update deps.json & .dotnet-publish-manifest if publish/arm64 DLLs changed/added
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

        # Auto-update assets/assets.sparsepck for all assets/* overrides
        asset_overrides = {
            k[len("assets/"):]: v
            for k, v in overrides.items()
            if k.startswith("assets/") and k != "assets/assets.sparsepck"
        }
        if asset_overrides:
            pck_orig = zin.read("assets/assets.sparsepck")
            overrides["assets/assets.sparsepck"] = update_sparsepck(pck_orig, asset_overrides)
            print(f"Updated assets.sparsepck ({len(asset_overrides)} modified/added assets)")

        unsigned_apk = out_apk + ".unsigned.apk"
        os.makedirs(os.path.dirname(os.path.abspath(out_apk)), exist_ok=True)
        if os.path.exists(unsigned_apk):
            os.remove(unsigned_apk)

        seen_arc = set()
        with open(unsigned_apk, "wb") as raw_fp:
            with zipfile.ZipFile(raw_fp, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zout:
                for info in zin.infolist():
                    arc = info.filename
                    if arc.startswith("META-INF/"):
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
                    align = 4096 if arc.endswith(".so") else 4
                    align_zip_entry(raw_fp, zout, arc, data, ctype, align=align)

                # Add any shell res/* files not present in original APK
                for arc, (data, ctype) in sorted(shell_overrides.items()):
                    if arc in seen_arc:
                        continue
                    seen_arc.add(arc)
                    align_zip_entry(raw_fp, zout, arc, data, ctype, align=4)

                # Add brand-new files from overlay
                for arc, data in sorted(overrides.items()):
                    if arc in seen_arc:
                        continue
                    ext = ("." + arc.rsplit(".", 1)[1].lower()) if "." in arc.split("/")[-1] else ""
                    ctype = zipfile.ZIP_STORED if ext in STORED_EXTS else zipfile.ZIP_DEFLATED
                    align = 4096 if arc.endswith(".so") else 4
                    align_zip_entry(raw_fp, zout, arc, data, ctype, align=align)

    print(f"Packed unsigned APK in {time.time() - t0:.1f}s ({os.path.getsize(unsigned_apk):,} bytes)")

    # Sign with uber-apk-signer (does zipalign + v1/v2/v3 signing)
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


if __name__ == "__main__":
    if len(sys.argv) < 3:
        print("Usage: python pack_apk.py <overlay_dir> <out_apk> [--no-shell]")
        sys.exit(1)
    build_apk(sys.argv[1], sys.argv[2], use_manifest_shell="--no-shell" not in sys.argv)
