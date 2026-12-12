"""Build and validate a single shared Godot font for the Chinese, English, and Vietnamese UI."""
import io
import json
import os
import re
import struct
import sys
import unicodedata
from compression import zstd
from pathlib import Path
from fontTools import subset
from fontTools.pens.cu2quPen import Cu2QuPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._c_m_a_p import CmapSubtable

from build_translations import parse_rsrc_opt_translation_raw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS_SRC = os.path.join(ROOT, "work", "official_apk", "assets")
IMP_SRC = os.path.join(ASSETS_SRC, ".godot", "imported")
FONT_DIR_SRC = os.path.join(ASSETS_SRC, "Asset", "Font")
DECOMPILED_SRC = os.path.join(ROOT, "work", "decompiled_src")
PVZ2_FONT = os.environ["PVZ_FONT"]
SYM_FONT = r"C:\Windows\Fonts\seguisym.ttf"
SYM_CHARS = "①②③④⑤⑥⑦⑧⑨⑩═→←↑↓★✓▲▼◀▶✕×÷±°•…—–“”‘’«»©®™♪♫♥♦♣♠"

SHARED_FONTDATA = "fzcq.ttf-3006907922870cf6be19b6165559db9e.fontdata"
ALL_TARGET_FONTDATAS = [
    "BrianneTod.ttf-e4147898c8ebc377b7c19341dee76827.fontdata",
    "SIMHEI.TTF-a4f54e2c57daa29fa1e51835a6f8d674.fontdata",
    "fzcq.ttf-3006907922870cf6be19b6165559db9e.fontdata",
    "fzjz.ttf-0ba7ae5dc8b719e26c9330fdcf846855.fontdata",
    "fzkt.ttf-51f3e2444400fe6fa7a6d2c81c9813e8.fontdata",
    "wryh+pico12num.ttf-a6c44c6904774e7bc811832465a53647.fontdata",
    "方正粗圆简体.ttf-9d88bca026c7909584a34cf194037810.fontdata",
]
FONT_IMPORTS = [
    "BrianneTod.ttf.import",
    "SIMHEI.TTF.import",
    "fzcq.ttf.import",
    "fzjz.ttf.import",
    "fzkt.ttf.import",
    "wryh+pico12num.ttf.import",
    "方正粗圆简体.ttf.import",
]


def collect_required_codepoints(overlay_dir: str) -> set[int]:
    """Collect printable UI characters and the full English and Vietnamese alphabets."""
    cps = set(range(0x20, 0x7F))

    def scan_text(txt: str):
        cps.update(ord(ch) for ch in set(txt) if ch.isprintable() or unicodedata.category(ch) == "Zs")

    scan_text(SYM_CHARS + "Đđ₫")
    for vowel in "aăâeêioôơuưyAĂÂEÊIOÔƠUƯY":
        for tone in ("", "\u0300", "\u0301", "\u0303", "\u0309", "\u0323"):
            scan_text(unicodedata.normalize("NFC", vowel + tone))
            scan_text(unicodedata.normalize("NFD", vowel + tone))

    overlay_translations = Path(overlay_dir, "assets", "Asset", "Translate")
    official_translations = Path(ASSETS_SRC, "Asset", "Translate")
    catalog_path = Path(ROOT, "translations", "extracted", "opt_translation_zh.json")
    zh_catalog = {
        (entry["slot"], entry["j"], entry["key_hash"]): entry["zh"]
        for entry in json.loads(catalog_path.read_text(encoding="utf-8"))
    }
    for locale in ("zh", "en", "vi"):
        directory = official_translations if locale == "zh" else overlay_translations
        path = directory / f"Translate.{locale}.translation"
        _, _, _, _, props, _ = parse_rsrc_opt_translation_raw(path.read_bytes())
        assert props["locale"] == locale, f"Unexpected locale in {path}"
        buckets, strings = props["bucket_table"], props["strings"]
        for slot, bucket in enumerate(props["hash_table"]):
            if bucket == 0xFFFFFFFF:
                continue
            for j in range(buckets[bucket]):
                offset = bucket + 2 + j * 4
                key, start, size, decoded_size = buckets[offset : offset + 4]
                if size == decoded_size:
                    scan_text(strings[start : start + size].decode("utf-8"))
                else:
                    assert locale == "zh", f"Unexpected compressed entry in {path}"
                    text = zh_catalog[slot, j, key]
                    assert len(text.encode("utf-8")) + 1 == decoded_size, f"Stale Chinese catalog at {slot}:{j}"
                    scan_text(text)

    for path in overlay_translations.glob("heagon_*.json"):
        scan_text(json.dumps(json.loads(path.read_text(encoding="utf-8")), ensure_ascii=False))

    for base_dir, exts in [
        (os.path.join(ASSETS_SRC, "Asset", "Config"), (".json", ".tres")),
        (os.path.join(ASSETS_SRC, "Scene"), (".tscn", ".tres")),
        (os.path.join(ASSETS_SRC, "Prefab"), (".tscn", ".tres")),
        (os.path.join(ASSETS_SRC, "Resource"), (".tscn", ".tres", ".json")),
        (DECOMPILED_SRC, (".cs",)),
        (os.path.join(ROOT, "src", "PvzheAddon"), (".cs",)),
    ]:
        for r, dirs, files in os.walk(base_dir):
            dirs[:] = [name for name in dirs if name not in ("bin", "obj")]
            for fn in files:
                if fn.endswith(exts):
                    path = Path(r, fn)
                    text = path.read_text(encoding="utf-8-sig")
                    if path.suffix == ".json":
                        try:
                            text = json.dumps(json.loads(text), ensure_ascii=False)
                        except ValueError:
                            pass
                    scan_text(text)

    cps.discard(0x9FFF)  # CJK upper-bound sentinel in XWTemplatePresentation.cs (`c <= '鿿'`)
    return cps


def build_augmented_and_subset_ttf(required_codepoints: set[int]) -> bytes:
    """Subset PvZ2_VH_Bold.ttf and fill gaps from the original APK fonts and Segoe UI Symbol."""
    base = TTFont(PVZ2_FONT)
    orig_glyphs = len(base.getGlyphOrder())
    avail_cmap = base.getBestCmap()
    keep_base_cps = required_codepoints & avail_cmap.keys()

    # 1. Normalize malformed glyf raw bytes before subsetting (PvZ2_VH_Bold.ttf has a FontForge-packed glyph)
    glyf_tbl = base["glyf"]
    keep_gnames_hint = {avail_cmap[cp] for cp in keep_base_cps if cp in avail_cmap}
    for gn in list(base.getGlyphOrder()):
        g = glyf_tbl[gn]
        try:
            g.expand(glyf_tbl)
            g.compile(glyf_tbl)
        except Exception:
            if gn not in keep_gnames_hint:
                glyf_tbl.glyphs[gn] = type(g)()

    opts = subset.Options()
    opts.hinting = True
    opts.layout_features = ["*"]
    opts.glyph_names = False
    opts.notdef_outline = True
    opts.retain_gids = False
    opts.desubroutinize = False

    try:
        subsetter = subset.Subsetter(options=opts)
        subsetter.populate(unicodes=keep_base_cps)
        subsetter.subset(base)
        tmp_buf = io.BytesIO()
        base.save(tmp_buf)
        base = TTFont(io.BytesIO(tmp_buf.getvalue()))
    except Exception as ex:
        print(f"[WARN] Subsetter hit malformed source glyph ({ex}); retrying with recalc/non-trimming clean subset...")
        base = TTFont(PVZ2_FONT)
        # Cleanly prune unused glyphs directly from cmap/glyf/hmtx without touching untouched glyph bytecodes!
        keep_gnames = {".notdef"}
        cmap = base.getBestCmap()
        for cp in keep_base_cps:
            if cp in cmap:
                keep_gnames.add(cmap[cp])
        glyf = base["glyf"]
        # Close over composite glyph dependencies
        stack = list(keep_gnames)
        while stack:
            gn = stack.pop()
            g = glyf.glyphs.get(gn)
            if g is not None and g.isComposite():
                g.expand(glyf)
                for comp in g.components:
                    if comp.glyphName not in keep_gnames:
                        keep_gnames.add(comp.glyphName)
                        stack.append(comp.glyphName)
        new_order = [gn for gn in base.getGlyphOrder() if gn in keep_gnames]
        glyf.glyphs = {gn: glyf.glyphs[gn] for gn in new_order}
        base["hmtx"].metrics = {gn: base["hmtx"].metrics[gn] for gn in new_order}
        for tbl in base["cmap"].tables:
            if tbl.isUnicode():
                tbl.cmap = {cp: gn for cp, gn in tbl.cmap.items() if gn in keep_gnames}
        base.setGlyphOrder(new_order)
        base["maxp"].numGlyphs = len(new_order)
        if "kern" in base:
            del base["kern"]
        for tbl_tag in ("GSUB", "GPOS", "GDEF"):
            if tbl_tag in base:
                del base[tbl_tag]
        tmp_buf = io.BytesIO()
        base.save(tmp_buf)
        base = TTFont(io.BytesIO(tmp_buf.getvalue()))

    base_cmap = base.getBestCmap()
    missing = required_codepoints - base_cmap.keys()
    added = {}
    glyph_order = list(base.getGlyphOrder())
    donor_paths = [os.path.join(IMP_SRC, fn) for fn in (SHARED_FONTDATA, *ALL_TARGET_FONTDATAS)]
    if os.path.isfile(SYM_FONT):
        donor_paths.append(SYM_FONT)
    for extra_sys_font in (r"C:\Windows\Fonts\arial.ttf", r"C:\Windows\Fonts\cambria.ttc"):
        if os.path.isfile(extra_sys_font):
            donor_paths.append(extra_sys_font)
    for path in dict.fromkeys(donor_paths):
        if not missing:
            break
        if path.endswith(".fontdata"):
            dec, _, _ = decompress_rscc(Path(path).read_bytes())
            pos, length = fontfile_data_range(dec)
            source = io.BytesIO(dec[pos : pos + length])
        else:
            source = path
        tt_kwargs = {"fontNumber": 0} if isinstance(source, str) and source.lower().endswith(".ttc") else {}
        with TTFont(source, **tt_kwargs) as donor:
            donor_cmap = donor.getBestCmap()
            glyphs = donor.getGlyphSet()
            scale = base["head"].unitsPerEm / donor["head"].unitsPerEm
            for cp in sorted(missing & donor_cmap.keys()):
                original = donor_cmap[cp]
                name = f"fallback{cp:06X}"
                outline = DecomposingRecordingPen(glyphs)
                glyphs[original].draw(outline)
                pen = TTGlyphPen(None)
                outline.replay(TransformPen(Cu2QuPen(pen, max_err=1), (scale, 0, 0, scale, 0, 0)))
                base["glyf"].glyphs[name] = pen.glyph()
                advance, lsb = donor["hmtx"].metrics[original]
                base["hmtx"].metrics[name] = (round(advance * scale), round(lsb * scale))
                glyph_order.append(name)
                added[cp] = name
        missing.difference_update(added)

    base.setGlyphOrder(glyph_order)
    base["maxp"].numGlyphs = len(glyph_order)
    for table in base["cmap"].tables:
        if table.isUnicode() and table.format in (4, 12):
            table.cmap.update({cp: name for cp, name in added.items() if cp <= 0xFFFF or table.format == 12})
    if added.keys() - base.getBestCmap().keys():
        full_cmap = CmapSubtable.newSubtable(12)
        full_cmap.platformID, full_cmap.platEncID, full_cmap.language = 3, 10, 0
        full_cmap.cmap = {**base_cmap, **added}
        base["cmap"].tables.append(full_cmap)

    buf = io.BytesIO()
    base.save(buf)
    out_bytes = buf.getvalue()

    # 3. Verify reloaded font contains 100% of required glyphs & symbols
    chk = TTFont(io.BytesIO(out_bytes))
    available_codepoints = {cp for cp, name in chk.getBestCmap().items() if name != ".notdef"}
    missing = required_codepoints - available_codepoints
    if missing:
        detail = ", ".join(f"U+{cp:04X}" for cp in sorted(missing))
        raise ValueError(f"Shared CN-EN-VI font is missing {len(missing)} required glyphs: {detail}")
    print(
        f"Built shared TTF: {orig_glyphs} -> {len(chk.getGlyphOrder())} glyphs "
        f"(+{len(added)} fallback glyphs, {len(available_codepoints)} codepoints, {len(out_bytes):,} bytes, 0 missing)"
    )
    return out_bytes


def decompress_rscc(data: bytes) -> tuple[bytes, int, int]:
    assert data[:4] == b"RSCC", f"Expected RSCC, got {data[:4]!r}"
    mode, bsize, total = struct.unpack_from("<III", data, 4)
    bc = (total // bsize) + 1
    pos = 16
    csizes = struct.unpack_from(f"<{bc}I", data, pos)
    pos += bc * 4
    out = bytearray()
    for cs in csizes:
        chunk = data[pos : pos + cs]
        pos += cs
        if mode == 2:
            out.extend(zstd.decompress(chunk))
        else:
            raise ValueError(f"Unsupported RSCC mode {mode}")
    return bytes(out[:total]), mode, bsize


def compress_rscc(payload: bytes, mode: int = 2, bsize: int = 4096, level: int = 19) -> bytes:
    total = len(payload)
    bc = (total // bsize) + 1
    chunks = []
    for i in range(bc):
        blk = payload[i * bsize : (i + 1) * bsize]
        if mode == 2:
            chunks.append(zstd.compress(blk, level=level))
        else:
            raise ValueError(f"Unsupported RSCC mode {mode}")
    out = bytearray(b"RSCC")
    out.extend(struct.pack("<III", mode, bsize, total))
    for cblk in chunks:
        out.extend(struct.pack("<I", len(cblk)))
    for cblk in chunks:
        out.extend(cblk)
    return bytes(out)


def fontfile_data_range(dec: bytes) -> tuple[int, int]:
    pos = 20
    tlen = struct.unpack_from("<I", dec, pos)[0]
    pos += 4 + tlen + 20 + 44
    sc = struct.unpack_from("<I", dec, pos)[0]
    pos += 4
    names = []
    for _ in range(sc):
        sl = struct.unpack_from("<I", dec, pos)[0]
        pos += 4
        names.append(dec[pos : pos + sl - 1].decode("utf-8", "ignore"))
        pos += sl
    ext_c = struct.unpack_from("<I", dec, pos)[0]
    pos += 4
    int_c = struct.unpack_from("<I", dec, pos)[0]
    pos += 4
    assert ext_c == 0 and int_c == 1, f"Unexpected ext={ext_c} int={int_c}"
    pl = struct.unpack_from("<I", dec, pos)[0]
    pos += 4 + pl
    ofs = struct.unpack_from("<Q", dec, pos)[0]
    q = ofs if dec[ofs : ofs + 16].find(b"FontFile") != -1 else ofs - 4
    cl = struct.unpack_from("<I", dec, q)[0]
    q += 4 + cl
    pc = struct.unpack_from("<I", dec, q)[0]
    q += 4

    for _ in range(pc):
        nidx, vtype = struct.unpack_from("<II", dec, q)
        q += 8
        pname = names[nidx]
        if vtype == 1:
            pass
        elif vtype in (2, 3, 4):
            q += 4
        elif vtype == 5:
            sl = struct.unpack_from("<I", dec, q)[0]
            q += 4 + sl
        elif vtype == 31:
            old_len = struct.unpack_from("<I", dec, q)[0]
            if pname == "data":
                return q + 4, old_len
            q += 4 + old_len + (-old_len % 4)
        else:
            raise ValueError(f"Unhandled vtype={vtype} prop={pname}")
    raise RuntimeError("'data' property not found in FontFile RSRC")


def replace_fontfile_data_in_rsrc_body(dec: bytes, new_ttf: bytes) -> bytes:
    start, length = fontfile_data_range(dec)
    suffix = dec[start + length + (-length % 4) :]
    return dec[: start - 4] + struct.pack("<I", len(new_ttf)) + new_ttf + (b"\x00" * (-len(new_ttf) % 4)) + suffix


def patch_all_fonts(out_overlay_dir: str, remove_list_path: str | None = None):
    req_cps = collect_required_codepoints(out_overlay_dir)
    print(f"Collected {len(req_cps)} required Unicode codepoints across EN/VI/ZH game data.")
    ttf_bytes = build_augmented_and_subset_ttf(req_cps)

    dst_imp = os.path.join(out_overlay_dir, "assets", ".godot", "imported")
    os.makedirs(dst_imp, exist_ok=True)

    # Remove separate raw PvZ2_VH_Bold.ttf (LocaleManager now shares res://Asset/Font/fzcq.ttf!)
    raw_ttf_old = os.path.join(out_overlay_dir, "assets", "Asset", "Translate", "PvZ2_VH_Bold.ttf")
    if os.path.isfile(raw_ttf_old):
        os.remove(raw_ttf_old)
        print("Removed redundant raw Asset/Translate/PvZ2_VH_Bold.ttf")

    # Build the SINGLE shared .fontdata compressed with zstd level 19
    src_p = os.path.join(IMP_SRC, SHARED_FONTDATA)
    raw = open(src_p, "rb").read()
    dec, mode, bsize = decompress_rscc(raw)
    patched_dec = replace_fontfile_data_in_rsrc_body(dec, ttf_bytes)
    patched_rscc = compress_rscc(patched_dec, mode=mode, bsize=bsize, level=19)
    chk_dec, _, _ = decompress_rscc(patched_rscc)
    assert chk_dec == patched_dec, "Roundtrip mismatch on shared fontdata!"

    with open(os.path.join(dst_imp, SHARED_FONTDATA), "wb") as f:
        f.write(patched_rscc)
    print(f"Built shared fontdata: {SHARED_FONTDATA} ({len(raw):,} -> {len(patched_rscc):,} bytes, zstd-19 roundtrip OK)")

    # Remove the 6 duplicate .fontdata files from overlay & record them for APK/sparsepck pruning
    removed_arcs = []
    for fn in ALL_TARGET_FONTDATAS:
        if fn == SHARED_FONTDATA:
            continue
        old_ov = os.path.join(dst_imp, fn)
        if os.path.isfile(old_ov):
            os.remove(old_ov)
        removed_arcs.append(f"assets/.godot/imported/{fn}")

    # Redirect all 7 .ttf.import files to share SHARED_FONTDATA (preserving original uid://!)
    dst_font = os.path.join(out_overlay_dir, "assets", "Asset", "Font")
    os.makedirs(dst_font, exist_ok=True)
    shared_res_path = f'path="res://.godot/imported/{SHARED_FONTDATA}"'
    for imp_fn in FONT_IMPORTS:
        src_imp = os.path.join(FONT_DIR_SRC, imp_fn)
        txt = open(src_imp, encoding="utf-8").read()
        new_txt, n = re.subn(r'path="res://\.godot/imported/[^"]+"', shared_res_path, txt)
        assert n == 1, f"Failed rewriting path in {imp_fn}"
        with open(os.path.join(dst_font, imp_fn), "w", encoding="utf-8", newline="\n") as f:
            f.write(new_txt)
    print(f"Deduplicated {len(FONT_IMPORTS)} .ttf.import files -> single shared {SHARED_FONTDATA}")

    # Fix case-mismatch bug in official SandboxScreen.tscn ("SIMHEI.ttf" vs "SIMHEI.TTF" on Android VFS!)
    sb_src = os.path.join(ASSETS_SRC, "Scene", "Sandbox", "SandboxScreen.tscn")
    old_ref = "res://Asset/Font/SIMHEI.ttf"
    new_ref = "res://Asset/Font/SIMHEI.TTF"
    sb_txt = Path(sb_src).read_text(encoding="utf-8").replace(old_ref, new_ref)
    assert sb_txt.count(new_ref) == 1 and old_ref not in sb_txt, "Unexpected Sandbox SIMHEI reference"
    assert "SIMHEI.TTF.import" in os.listdir(FONT_DIR_SRC), "Missing case-sensitive SIMHEI.TTF import"
    sb_dst = Path(out_overlay_dir, "assets", "Scene", "Sandbox", "SandboxScreen.tscn")
    sb_dst.parent.mkdir(parents=True, exist_ok=True)
    sb_dst.write_text(sb_txt, encoding="utf-8", newline="\n")
    print("Fixed Android font-case error in Scene/Sandbox/SandboxScreen.tscn (SIMHEI.ttf -> SIMHEI.TTF)")

    if remove_list_path is None:
        remove_list_path = os.path.join(ROOT, "work", "removed_entries.json")
    with open(remove_list_path, "w", encoding="utf-8") as f:
        json.dump(removed_arcs, f, indent=2, ensure_ascii=False)
    print(f"Wrote {len(removed_arcs)} pruned fontdata entries -> {remove_list_path}")


if __name__ == "__main__":
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "work", "overlay")
    rm_path = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, "work", "removed_entries.json")
    patch_all_fonts(out_dir, rm_path)
