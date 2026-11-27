"""Patch Godot 4.7 RSCC .fontdata files to embed PvZ2_VH_Bold.ttf + missing symbol glyphs (①-⑩, arrows, ★, ✓, ═)."""
import io
import os
import struct
from compression import zstd
from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMP_SRC = os.path.join(ROOT, "work", "official_apk", "assets", ".godot", "imported")
PVZ2_FONT = r"D:\Torotic\PC\PVZ\pvz-hybrid-classic-workspace\tools\PvZ2_VH_Bold.ttf"
SYM_FONT = r"C:\Windows\Fonts\seguisym.ttf"
SYM_CHARS = "①②③④⑤⑥⑦⑧⑨⑩═→←↑↓★✓▲▼◀▶✕"

# All 7 main game fontdata files (keep ModEditor's Inter/JetBrainsMono untouched since they already have 0 missing VI)
TARGET_FONTDATAS = [
    "BrianneTod.ttf-e4147898c8ebc377b7c19341dee76827.fontdata",
    "SIMHEI.TTF-a4f54e2c57daa29fa1e51835a6f8d674.fontdata",
    "fzcq.ttf-3006907922870cf6be19b6165559db9e.fontdata",
    "fzjz.ttf-0ba7ae5dc8b719e26c9330fdcf846855.fontdata",
    "fzkt.ttf-51f3e2444400fe6fa7a6d2c81c9813e8.fontdata",
    "wryh+pico12num.ttf-a6c44c6904774e7bc811832465a53647.fontdata",
    "方正粗圆简体.ttf-9d88bca026c7909584a34cf194037810.fontdata",
]


def build_augmented_ttf() -> bytes:
    """Copy missing symbol glyphs (①..⑩, arrows, ★, ✓, ═) from Segoe UI Symbol into PvZ2_VH_Bold (both UPM=2048)."""
    base = TTFont(PVZ2_FONT)
    if not os.path.isfile(SYM_FONT):
        buf = io.BytesIO()
        base.save(buf)
        return buf.getvalue()

    sym = TTFont(SYM_FONT)
    assert base["head"].unitsPerEm == sym["head"].unitsPerEm, "UPM mismatch"
    base_cmap = base.getBestCmap()
    sym_cmap = sym.getBestCmap()
    glyph_order = list(base.getGlyphOrder())
    base_glyf = base["glyf"]
    sym_glyf = sym["glyf"]
    base_hmtx = base["hmtx"].metrics
    sym_hmtx = sym["hmtx"].metrics

    copied = 0
    def ensure_glyph(src_gname: str) -> str:
        dst_gname = f"sym_{src_gname}"
        if dst_gname in base_glyf.glyphs:
            return dst_gname
        g = sym_glyf[src_gname]
        # Recursively copy component glyphs if composite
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
        dst_gname = ensure_glyph(sym_cmap[cp])
        added_cps[cp] = dst_gname
        copied += 1

    if copied > 0:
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
    # Verify reloaded font has every symbol
    chk = TTFont(io.BytesIO(out_bytes))
    chk_cmap = chk.getBestCmap()
    still_missing = [c for c in SYM_CHARS if ord(c) not in chk_cmap]
    assert not still_missing, f"Symbols still missing after merge: {still_missing}"
    print(f"Built augmented PvZ2_VH_Bold.ttf: +{copied} symbol glyphs ({len(out_bytes):,} bytes, 0 missing symbols)")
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


def compress_rscc(payload: bytes, mode: int = 2, bsize: int = 4096) -> bytes:
    total = len(payload)
    bc = (total // bsize) + 1
    chunks = []
    for i in range(bc):
        blk = payload[i * bsize : (i + 1) * bsize]
        if mode == 2:
            cblk = zstd.compress(blk, level=3)
        else:
            raise ValueError(f"Unsupported RSCC mode {mode}")
        chunks.append(cblk)
    out = bytearray(b"RSCC")
    out.extend(struct.pack("<III", mode, bsize, total))
    for cblk in chunks:
        out.extend(struct.pack("<I", len(cblk)))
    for cblk in chunks:
        out.extend(cblk)
    return bytes(out)


def replace_fontfile_data_in_rsrc_body(dec: bytes, new_ttf: bytes) -> bytes:
    """Replace the 'data' PACKED_BYTE_ARRAY property inside an uncompressed RSRC body (post-'RSRC' magic)."""
    pos = 20  # big_endian..format_ver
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
    # Note: RSCC omits the 4-byte 'RSRC' magic, so internal offset may be ofs or ofs-4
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
        elif vtype == 31:  # PACKED_BYTE_ARRAY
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


def patch_all_fonts(out_overlay_dir: str):
    ttf_bytes = build_augmented_ttf()
    dst_imp = os.path.join(out_overlay_dir, "assets", ".godot", "imported")
    os.makedirs(dst_imp, exist_ok=True)
    # Also drop raw PvZ2_VH_Bold.ttf in assets/Asset/Translate/ for runtime UI (Touch Assist & Lang Switcher)
    dst_tr = os.path.join(out_overlay_dir, "assets", "Asset", "Translate")
    os.makedirs(dst_tr, exist_ok=True)
    with open(os.path.join(dst_tr, "PvZ2_VH_Bold.ttf"), "wb") as f:
        f.write(ttf_bytes)

    for fn in TARGET_FONTDATAS:
        src_p = os.path.join(IMP_SRC, fn)
        raw = open(src_p, "rb").read()
        dec, mode, bsize = decompress_rscc(raw)
        patched_dec = replace_fontfile_data_in_rsrc_body(dec, ttf_bytes)
        patched_rscc = compress_rscc(patched_dec, mode=mode, bsize=bsize)
        # Roundtrip self-test
        chk_dec, _, _ = decompress_rscc(patched_rscc)
        assert chk_dec == patched_dec, f"Roundtrip mismatch for {fn}"
        out_p = os.path.join(dst_imp, fn)
        with open(out_p, "wb") as f:
            f.write(patched_rscc)
        print(f"Patched fontdata: {fn} ({len(raw):,} -> {len(patched_rscc):,} bytes, roundtrip OK)")


if __name__ == "__main__":
    import sys
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "work", "overlay")
    patch_all_fonts(out_dir)
