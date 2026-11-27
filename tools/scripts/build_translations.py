"""Compile all completed EN+VI translation shards into Godot 4.7 OptimizedTranslation binaries + runtime extra JSONs."""
import glob
import json
import os
import re
import struct

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "work", "official_apk", "assets")
EXT = os.path.join(ROOT, "translations", "extracted")
DONE = os.path.join(ROOT, "translations", "done")
CJK_RE = re.compile(r"[\u4e00-\u9fff]")


def parse_rsrc_opt_translation_raw(data: bytes):
    """Parse an OptimizedTranslation RSRC keeping exact header/meta and properties."""
    pos = 4 + 20
    tlen = struct.unpack_from("<I", data, pos)[0]
    pos += 4 + tlen + 20 + 44
    sc = struct.unpack_from("<I", data, pos)[0]
    pos += 4
    names = []
    for _ in range(sc):
        sl = struct.unpack_from("<I", data, pos)[0]
        pos += 4
        names.append(data[pos : pos + sl - 1].decode("utf-8"))
        pos += sl
    pos += 8
    pl = struct.unpack_from("<I", data, pos)[0]
    pos += 4 + pl
    ofs = struct.unpack_from("<Q", data, pos)[0]
    q = ofs
    cl = struct.unpack_from("<I", data, q)[0]
    class_hdr = data[q : q + 4 + cl]
    q += 4 + cl
    pc = struct.unpack_from("<I", data, q)[0]
    q += 4
    props = {}
    prop_order = []
    for _ in range(pc):
        nidx, vtype = struct.unpack_from("<II", data, q)
        q += 8
        pname = names[nidx]
        prop_order.append((nidx, pname, vtype))
        if vtype == 1:
            props[pname] = None
        elif vtype == 2:
            props[pname] = bool(struct.unpack_from("<I", data, q)[0])
            q += 4
        elif vtype == 4:
            sl = struct.unpack_from("<I", data, q)[0]
            q += 4
            props[pname] = data[q : q + sl].decode("utf-8", "replace").rstrip("\x00")
            q += sl + ((4 - (sl % 4)) % 4)
        elif vtype == 5:
            sl = struct.unpack_from("<I", data, q)[0]
            q += 4
            props[pname] = data[q : q + sl].decode("utf-8", "replace").rstrip("\x00")
            q += sl
        elif vtype == 31:
            bl = struct.unpack_from("<I", data, q)[0]
            q += 4
            props[pname] = data[q : q + bl]
            q += bl + ((4 - (bl % 4)) % 4)
        elif vtype == 32:
            cnt = struct.unpack_from("<I", data, q)[0]
            q += 4
            props[pname] = list(struct.unpack_from(f"<{cnt}I", data, q))
            q += cnt * 4
        else:
            raise ValueError(f"Unknown vtype {vtype} for {pname}")
    footer = data[q:]
    header_prefix = data[:ofs]
    return header_prefix, class_hdr, names, prop_order, props, footer


def build_opt_translation_from_template(template_bytes: bytes, locale: str, idx_to_text: dict[int, str], orig_entries: list[dict]) -> bytes:
    """Rebuild Godot 4.7 OptimizedTranslation with exact hash_table/key_hash layout and uncompressed UTF-8 strings."""
    header_prefix, class_hdr, names, prop_order, props, footer = parse_rsrc_opt_translation_raw(template_bytes)
    ht = list(props["hash_table"])
    bt = list(props["bucket_table"])

    # Rebuild string pool & update bucket_table offsets/lengths (comp_len == uncomp_len -> raw UTF-8 + NUL!)
    new_sb = bytearray()
    entry_cursor = 0
    for slot, bidx in enumerate(ht):
        if bidx == 0xFFFFFFFF:
            continue
        size = bt[bidx]
        base = bidx + 2
        for j in range(size):
            # Verify order matches extract_all_strings.py
            orig = orig_entries[entry_cursor]
            assert orig["slot"] == slot and orig["j"] == j and orig["key_hash"] == bt[base + j * 4]
            txt = idx_to_text.get(entry_cursor, orig["zh"])
            raw = txt.encode("utf-8") + b"\x00"
            str_ofs = len(new_sb)
            new_sb.extend(raw)
            bt[base + j * 4 + 1] = str_ofs
            bt[base + j * 4 + 2] = len(raw)
            bt[base + j * 4 + 3] = len(raw)
            entry_cursor += 1
    assert entry_cursor == len(orig_entries), f"Entry cursor mismatch: {entry_cursor} != {len(orig_entries)}"

    # Re-serialize RSRC properties
    out = bytearray(header_prefix)
    out.extend(class_hdr)
    out.extend(struct.pack("<I", len(prop_order)))
    for nidx, pname, vtype in prop_order:
        out.extend(struct.pack("<II", nidx, vtype))
        if pname == "locale":
            lb = locale.encode("utf-8") + b"\x00"
            if vtype == 5:
                out.extend(struct.pack("<I", len(lb)))
                out.extend(lb)
            else:
                pad = (4 - (len(lb) % 4)) % 4
                out.extend(struct.pack("<I", len(lb)))
                out.extend(lb + b"\x00" * pad)
        elif pname == "hash_table":
            out.extend(struct.pack("<I", len(ht)))
            out.extend(struct.pack(f"<{len(ht)}I", *ht))
        elif pname == "bucket_table":
            out.extend(struct.pack("<I", len(bt)))
            out.extend(struct.pack(f"<{len(bt)}I", *bt))
        elif pname == "strings":
            out.extend(struct.pack("<I", len(new_sb)))
            out.extend(new_sb)
            pad = (4 - (len(new_sb) % 4)) % 4
            out.extend(b"\x00" * pad)
        elif vtype == 1:
            pass
        elif vtype == 2:
            out.extend(struct.pack("<I", 1 if props[pname] else 0))
        else:
            raise ValueError(f"Unexpected prop {pname} vtype={vtype}")
    out.extend(footer)
    return bytes(out)


def verify_opt_translation(blob: bytes, expected_locale: str, expected_count: int):
    _, _, _, _, props, _ = parse_rsrc_opt_translation_raw(blob)
    assert props.get("locale") == expected_locale, f"Locale mismatch: {props.get('locale')}"
    ht, bt, sb = props["hash_table"], props["bucket_table"], props["strings"]
    cnt, cjk_cnt = 0, 0
    for bidx in ht:
        if bidx == 0xFFFFFFFF:
            continue
        size = bt[bidx]
        base = bidx + 2
        for j in range(size):
            sofs, clen, ulen = bt[base + j * 4 + 1], bt[base + j * 4 + 2], bt[base + j * 4 + 3]
            assert clen == ulen
            s = sb[sofs : sofs + clen].decode("utf-8").rstrip("\x00")
            cnt += 1
            if CJK_RE.search(s):
                cjk_cnt += 1
    assert cnt == expected_count, f"Count mismatch: {cnt} != {expected_count}"
    print(f"  Verified locale={expected_locale!r}: {cnt} entries, remaining CJK={cjk_cnt}, size={len(blob):,} bytes")


def main(out_overlay_dir: str):
    opt_orig = json.load(open(os.path.join(EXT, "opt_translation_zh.json"), encoding="utf-8"))
    extra_orig = json.load(open(os.path.join(EXT, "extra_cjk_strings.json"), encoding="utf-8"))

    # Merge all done shards
    def clean_txt(s: str) -> str:
        return s.replace("＞", ">").replace("～", "~")

    by_id = {}
    shard_files = sorted(glob.glob(os.path.join(DONE, "shard_*.json")))
    print(f"Loading {len(shard_files)} completed shards...")
    for fp in shard_files:
        arr = json.load(open(fp, encoding="utf-8"))
        for it in arr:
            it["en"] = clean_txt(it["en"])
            it["vi"] = clean_txt(it["vi"])
            by_id[it["id"]] = it
    print(f"Total merged translated entries: {len(by_id):,}")

    # Build OPT en/vi maps
    opt_en, opt_vi = {}, {}
    missing_opt = []
    for x in opt_orig:
        oid = f"opt:{x['id']}"
        if not CJK_RE.search(x["zh"]):
            opt_en[x["id"]] = x["zh"]
            opt_vi[x["id"]] = x["zh"]
        elif oid in by_id:
            opt_en[x["id"]] = by_id[oid]["en"]
            opt_vi[x["id"]] = by_id[oid]["vi"]
        else:
            missing_opt.append(oid)

    # Build EXTRA en/vi dictionaries (zh -> translated) + ALSO add all OPT zh -> translated as fallback!
    extra_en, extra_vi = {}, {}
    missing_ext = []
    for x in opt_orig:
        oid = f"opt:{x['id']}"
        if oid in by_id and CJK_RE.search(x["zh"]):
            extra_en[x["zh"]] = by_id[oid]["en"]
            extra_vi[x["zh"]] = by_id[oid]["vi"]
    for i, x in enumerate(extra_orig):
        eid = f"ext:{i}"
        if eid in by_id:
            extra_en[x["zh"]] = by_id[eid]["en"]
            extra_vi[x["zh"]] = by_id[eid]["vi"]
        else:
            missing_ext.append(eid)

    print(f"Missing OPT: {len(missing_opt)}, Missing EXTRA: {len(missing_ext)}")
    if missing_opt or missing_ext:
        raise RuntimeError(f"Incomplete translations! missing_opt={missing_opt[:5]}, missing_ext={missing_ext[:5]}")

    tpl_bytes = open(os.path.join(ASSETS, "Asset/Translate/Translate.zh.translation"), "rb").read()
    tr_dir = os.path.join(out_overlay_dir, "assets", "Asset", "Translate")
    os.makedirs(tr_dir, exist_ok=True)

    en_bin = build_opt_translation_from_template(tpl_bytes, "en", opt_en, opt_orig)
    vi_bin = build_opt_translation_from_template(tpl_bytes, "vi", opt_vi, opt_orig)
    verify_opt_translation(en_bin, "en", len(opt_orig))
    verify_opt_translation(vi_bin, "vi", len(opt_orig))

    open(os.path.join(tr_dir, "Translate.en.translation"), "wb").write(en_bin)
    open(os.path.join(tr_dir, "Translate.vi.translation"), "wb").write(vi_bin)
    open(os.path.join(tr_dir, "heagon_extra_en.json"), "w", encoding="utf-8").write(
        json.dumps(extra_en, ensure_ascii=False, separators=(",", ":"))
    )
    open(os.path.join(tr_dir, "heagon_extra_vi.json"), "w", encoding="utf-8").write(
        json.dumps(extra_vi, ensure_ascii=False, separators=(",", ":"))
    )
    print(f"Wrote Translate.en.translation, Translate.vi.translation, heagon_extra_en.json ({len(extra_en)}), heagon_extra_vi.json ({len(extra_vi)})")


if __name__ == "__main__":
    import sys
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "work", "overlay")
    main(out_dir)
