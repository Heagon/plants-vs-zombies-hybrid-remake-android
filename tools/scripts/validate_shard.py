"""Validate a completed translation shard against its input shard."""
import json
import re
import sys

CJK_RE = re.compile(r"[\u4e00-\u9fff]")
TAG_RE = re.compile(r"\[/?(?:color(?:=[^\]]+)?|center|font_size=\d+|b|i|u)\]")
PH_RE = re.compile(r"\{[A-Za-z0-9_]+\}")

def validate(src_path, dst_path):
    src = json.load(open(src_path, encoding="utf-8"))
    dst = json.load(open(dst_path, encoding="utf-8"))
    assert isinstance(dst, list), "Output must be a JSON list"
    src_ids = [x["id"] for x in src]
    dst_by_id = {x["id"]: x for x in dst}
    missing = [i for i in src_ids if i not in dst_by_id]
    extra = [x["id"] for x in dst if x["id"] not in set(src_ids)]
    empty_en, empty_vi, cjk_en, cjk_vi, bad_tags, bad_ph = [], [], [], [], [], []
    for s in src:
        sid = s["id"]
        d = dst_by_id.get(sid)
        if not d:
            continue
        en = (d.get("en") or "").strip()
        vi = (d.get("vi") or "").strip()
        if not en: empty_en.append(sid)
        if not vi: empty_vi.append(sid)
        if CJK_RE.search(en): cjk_en.append((sid, en[:40]))
        if CJK_RE.search(vi): cjk_vi.append((sid, vi[:40]))
        stags = TAG_RE.findall(s["zh"])
        if len(TAG_RE.findall(en)) != len(stags) or len(TAG_RE.findall(vi)) != len(stags):
            bad_tags.append((sid, len(stags), len(TAG_RE.findall(en)), len(TAG_RE.findall(vi))))
        sph = sorted(PH_RE.findall(s["zh"]))
        if sph and (sorted(PH_RE.findall(en)) != sph or sorted(PH_RE.findall(vi)) != sph):
            bad_ph.append((sid, sph, PH_RE.findall(en), PH_RE.findall(vi)))

    print(f"VALIDATED {dst_path}: total={len(dst)}/{len(src)} missing={len(missing)} extra={len(extra)} empty_en={len(empty_en)} empty_vi={len(empty_vi)} cjk_en={len(cjk_en)} cjk_vi={len(cjk_vi)} bad_tags={len(bad_tags)} bad_ph={len(bad_ph)}")
    if missing: print("  MISSING:", missing[:10])
    if cjk_en: print("  CJK_EN:", cjk_en[:10])
    if cjk_vi: print("  CJK_VI:", cjk_vi[:10])
    if bad_tags: print("  BAD_TAGS:", bad_tags[:10])
    if bad_ph: print("  BAD_PH:", bad_ph[:10])
    ok = not (missing or extra or empty_en or empty_vi or cjk_en or cjk_vi or bad_tags or bad_ph)
    sys.exit(0 if ok else 1)

if __name__ == "__main__":
    validate(sys.argv[1], sys.argv[2])
