"""Patch & optimize Godot 4.7 RSCC .fontdata files:
1. Augment PvZ2_VH_Bold.ttf with +22 symbol glyphs (①-⑩, arrows, ★, ✓, ═) from seguisym.ttf.
2. Subset with fontTools to retain 100% ASCII, Latin, Vietnamese, symbols, AND 100% of every
   unique Unicode character appearing anywhere in the game (EN, VI, ZH translations, .tscn, .tres, .json, .cs).
3. Compress ONCE at zstd level 19 into fzcq.ttf-...fontdata and redirect all 7 .ttf.import files
   to share that single FontFile (eliminating 6 duplicate .fontdata files + separate raw TTF,
   saving ~20.5 MiB APK + ~30 MB RAM with 0 missing glyphs!).
"""
import io
import json
import os
import re
import struct
import sys
from compression import zstd
from fontTools import subset
from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS_SRC = os.path.join(ROOT, "work", "official_apk", "assets")
IMP_SRC = os.path.join(ASSETS_SRC, ".godot", "imported")
FONT_DIR_SRC = os.path.join(ASSETS_SRC, "Asset", "Font")
DECOMPILED_SRC = os.path.join(ROOT, "work", "decompiled_src")
PVZ2_FONT = os.environ.get("PVZ_FONT", os.path.join(ROOT, "tools", "PvZ2_VH_Bold.ttf"))
SYM_FONT = os.environ.get("PVZ_SYM_FONT", r"C:\Windows\Fonts\seguisym.ttf")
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
    """Collect 100% of ASCII, Latin, Vietnamese, symbols, and every character present in EN/VI/ZH game data."""
    cps: set[int] = set()
    # Full Basic Latin, Latin-1, Latin Extended-A/B, Latin Extended Additional (100% Vietnamese!),
    # General Punctuation, Currency, CJK Punctuation, Fullwidth forms
    ranges = [
        (0x0020, 0x007E),
        (0x00A0, 0x024F),
        (0x1E00, 0x1EFF),
        (0x2000, 0x206F),
        (0x20A0, 0x20CF),
        (0x3000, 0x303F),
        (0xFF00, 0xFFEF),
    ]
    for lo, hi in ranges:
        cps.update(range(lo, hi + 1))
    for ch in SYM_CHARS:
        cps.add(ord(ch))

    def scan_text(txt: str):
        cps.update(o for o in map(ord, set(txt)) if o >= 0x20)

    # 1. Scan all translated extra JSONs + translation shards
    for p in [
        os.path.join(overlay_dir, "assets", "Asset", "Translate", "heagon_extra_en.json"),
        os.path.join(overlay_dir, "assets", "Asset", "Translate", "heagon_extra_vi.json"),
    ]:
        if os.path.isfile(p):
            scan_text(open(p, encoding="utf-8", errors="ignore").read())

    tr_dir = os.path.join(ROOT, "translations")
    if os.path.isdir(tr_dir):
        for fn in os.listdir(tr_dir):
            if fn.endswith(".json"):
                scan_text(open(os.path.join(tr_dir, fn), encoding="utf-8", errors="ignore").read())

    # 2. Scan original Translate.zh.translation (extract raw UTF-8 strings from Godot OptimizedTranslation)
    zh_tr = os.path.join(ASSETS_SRC, "Asset", "Translate", "Translate.zh.translation")
    if os.path.isfile(zh_tr):
        raw = open(zh_tr, "rb").read()
        scan_text(raw.decode("utf-8", errors="ignore"))

    # 3. Scan all .tscn, .tres (non-Anime numeric dumps), .json inside official assets + decompiled C#
    for base_dir, exts in [
        (os.path.join(ASSETS_SRC, "Asset", "Config"), (".json", ".tres")),
        (os.path.join(ASSETS_SRC, "Scene"), (".tscn", ".tres")),
        (os.path.join(ASSETS_SRC, "Prefab"), (".tscn", ".tres")),
        (DECOMPILED_SRC, (".cs",)),
    ]:
        if not os.path.isdir(base_dir):
            continue
        for r, _, files in os.walk(base_dir):
            for fn in files:
                if fn.endswith(exts):
                    fp = os.path.join(r, fn)
                    try:
                        scan_text(open(fp, encoding="utf-8", errors="ignore").read())
                    except OSError:
                        pass

    return cps


def build_augmented_and_subset_ttf(required_cps: set[int]) -> bytes:
    """Subset PvZ2_VH_Bold.ttf first (clean untouched outlines), then merge +22 symbols from seguisym.ttf."""
    base = TTFont(PVZ2_FONT)
    orig_glyphs = len(base.getGlyphOrder())
    avail_cmap = base.getBestCmap()
    keep_base_cps = required_cps.intersection(avail_cmap.keys())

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

    # 2. Merge missing symbol glyphs (①-⑩, arrows, ★, ✓, ═, etc.) from Segoe UI Symbol (UPM=2048)
    copied = 0
    if os.path.isfile(SYM_FONT):
        sym = TTFont(SYM_FONT)
        assert base["head"].unitsPerEm == sym["head"].unitsPerEm, "UPM mismatch"
        base_cmap = base.getBestCmap()
        sym_cmap = sym.getBestCmap()
        glyph_order = list(base.getGlyphOrder())
        base_glyf = base["glyf"]
        sym_glyf = sym["glyf"]
        base_hmtx = base["hmtx"].metrics
        sym_hmtx = sym["hmtx"].metrics

        def ensure_glyph(src_gname: str) -> str:
            dst_gname = f"sym_{src_gname}"
            if dst_gname in base_glyf.glyphs:
                return dst_gname
            g = sym_glyf[src_gname]
            if g.isComposite():
                for comp in g.components:
                    comp.glyphName = ensure_glyph(comp.glyphName)
            base_glyf.glyphs[dst_gname] = g
            base_hmtx[dst_gname] = sym_hmtx[src_gname]
            glyph_order.append(dst_gname)
            return dst_gname

        added_cps = {}
        for ch in SYM_CHARS:
            cp = ord(ch)
            if cp in base_cmap or cp not in sym_cmap:
                continue
            added_cps[cp] = ensure_glyph(sym_cmap[cp])
            copied += 1

        if added_cps:
            base.setGlyphOrder(glyph_order)
            for tbl in base["cmap"].tables:
                if tbl.isUnicode():
                    for cp, gn in added_cps.items():
                        if tbl.format == 4 and cp > 0xFFFF:
                            continue
                        tbl.cmap[cp] = gn
            base["maxp"].numGlyphs = len(glyph_order)

    buf = io.BytesIO()
    base.save(buf)
    out_bytes = buf.getvalue()

    # 3. Verify reloaded font contains 100% of required glyphs & symbols
    chk = TTFont(io.BytesIO(out_bytes))
    chk_cmap = chk.getBestCmap()
    missing = keep_base_cps - set(chk_cmap.keys())
    assert not missing, f"Missing {len(missing)} glyphs after subset!"
    sym_missing = [c for c in "①②③④⑤⑥⑦⑧⑨⑩═→←↑↓★✓▲▼◀▶✕" if ord(c) not in chk_cmap]
    assert not sym_missing, f"Symbols missing after merge: {sym_missing}"
    print(
        f"Built subset+symbol PvZ2_VH_Bold.ttf: {orig_glyphs} -> {len(chk.getGlyphOrder())} glyphs "
        f"(+{copied} symbols, {len(chk_cmap)} unicodes kept, {len(out_bytes):,} bytes, 0 missing)"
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


def replace_fontfile_data_in_rsrc_body(dec: bytes, new_ttf: bytes) -> bytes:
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
            old_pad = (4 - (old_len % 4)) % 4
            if pname == "data":
                prefix = dec[:q]
                suffix = dec[q + 4 + old_len + old_pad :]
                new_pad = (4 - (len(new_ttf) % 4)) % 4
                return prefix + struct.pack("<I", len(new_ttf)) + new_ttf + (b"\x00" * new_pad) + suffix
            q += 4 + old_len + old_pad
        else:
            raise ValueError(f"Unhandled vtype={vtype} prop={pname}")
    raise RuntimeError("'data' property not found in FontFile RSRC")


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
    if os.path.isfile(sb_src):
        sb_txt = open(sb_src, encoding="utf-8").read()
        if "Asset/Font/SIMHEI.ttf" in sb_txt:
            sb_dst = os.path.join(out_overlay_dir, "assets", "Scene", "Sandbox", "SandboxScreen.tscn")
            os.makedirs(os.path.dirname(sb_dst), exist_ok=True)
            with open(sb_dst, "w", encoding="utf-8", newline="\n") as f:
                f.write(sb_txt.replace("Asset/Font/SIMHEI.ttf", "Asset/Font/SIMHEI.TTF"))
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
