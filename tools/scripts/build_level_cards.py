"""Generate res://Asset/Translate/heagon_level_cards.json mapping every SaveKey (661 levels)
to concise localized [en, vi] card titles for DragMenuSelectItemlevel runtime plaques.
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "work", "official_apk", "assets")
OV = os.path.join(ROOT, "work", "overlay", "assets", "Asset", "Translate")
sys.path.insert(0, os.path.join(ROOT, "scripts"))
from build_translations import parse_rsrc_opt_translation_raw

CJK_RE = re.compile(r"[\u4e00-\u9fff]")


def godot_hash(d: int, s: str) -> int:
    if d == 0:
        d = 0x1000193
    for b in s.encode("utf-8"):
        d = ((d * 0x1000193) ^ b) & 0xFFFFFFFF
    return d


def build_lookup(path: str):
    data = open(path, "rb").read()
    _, _, _, _, props, _ = parse_rsrc_opt_translation_raw(data)
    ht, bt, sb = props["hash_table"], props["bucket_table"], props["strings"]

    def lookup(key: str):
        h = godot_hash(0, key)
        bidx = ht[h % len(ht)]
        if bidx == 0xFFFFFFFF:
            return None
        size = bt[bidx]
        func = bt[bidx + 1]
        h2 = godot_hash(func, key)
        base = bidx + 2
        for j in range(size):
            if bt[base + j * 4] == h2:
                sofs, clen, ulen = bt[base + j * 4 + 1], bt[base + j * 4 + 2], bt[base + j * 4 + 3]
                if clen == ulen:
                    return sb[sofs : sofs + clen].decode("utf-8", "replace").rstrip("\x00")
        return None

    return lookup


def shorten_card_title(mode: str, save_key: str, text: str, lang: str) -> str:
    """Make level card plaque title punchy & readable on 411x342 cards (and 0.5x flattened grid)."""
    t = text.strip()
    # Adventure levels: "Front Yard 1 - 1" -> "Level 1-1" / "Màn 1-1"
    m_adv = re.match(r"^Level(\d+)_(\d+)$", save_key)
    if mode == "Adventure" and m_adv:
        ch, lv = m_adv.group(1), m_adv.group(2)
        return f"Level {ch}-{lv}" if lang == "en" else f"Màn {ch}-{lv}"

    # IZM2 levels: "IZM2_Level1_1" -> "IZM 1-1" / "Màn 1-1\nTôi Là Zombie"
    m_izm2 = re.match(r"^IZM2_Level(\d+)_(\d+)$", save_key)
    if mode == "IZM2" and m_izm2:
        ch, lv = m_izm2.group(1), m_izm2.group(2)
        return f"Level {ch}-{lv}\nI, Zombie" if lang == "en" else f"Màn {ch}-{lv}\nTôi Là Zombie"

    # Challenge levels: "Pea Cannon Challenge - 1" -> "Pea Cannon\nChallenge 1"
    if mode == "Challenge":
        if lang == "en":
            t = re.sub(r"\s+Challenge\s*-\s*(\d+)$", r"\nChallenge \1", t)
            t = re.sub(r"\s*-\s*(\d+)$", r" #\1", t)
        else:
            m_vi = re.match(r"^Thử\s+thách\s+(.+?)\s*-\s*(\d+)$", t, re.I)
            if m_vi:
                t = f"{m_vi.group(1)}\nThử Thách {m_vi.group(2)}"
            else:
                t = re.sub(r"\s*-\s*(\d+)$", r" #\1", t)
        return t

    # Survival levels: tidy "(Basic)" / "- Endless" onto clean 2nd line
    if mode == "Survival":
        t = re.sub(r"\s*\(([^)]+)\)$", r"\n(\1)", t)
        t = re.sub(r"\s*-\s*(.+)$", r"\n\1", t)
        return t

    # Clean up redundant trailing spaces/colons
    t = re.sub(r"\s+", " ", t).strip()
    return t


def main():
    lu_en = build_lookup(os.path.join(OV, "Translate.en.translation"))
    lu_vi = build_lookup(os.path.join(OV, "Translate.vi.translation"))
    en_extra = json.load(open(os.path.join(OV, "heagon_extra_en.json"), encoding="utf-8"))
    vi_extra = json.load(open(os.path.join(OV, "heagon_extra_vi.json"), encoding="utf-8"))

    # Map UID -> .tres path under Asset/Config/Level
    uid_map = {}
    for root, _, files in os.walk(os.path.join(ASSETS, "Asset", "Config", "Level")):
        for f in files:
            if f.endswith(".tres"):
                p = os.path.join(root, f)
                head = open(p, encoding="utf-8", errors="ignore").read(200)
                m = re.search(r'uid="(uid://[^"]+)"', head)
                if m:
                    uid_map[m.group(1)] = p

    lr = json.load(open(os.path.join(ASSETS, "Asset", "Config", "Level", "LevelResource.json"), encoding="utf-8"))

    cards = {}  # SaveKey -> [en, vi]
    cjk_issues = []
    placeholder_issues = []
    empty_sk = 0

    for mode, mdata in lr.items():
        for ch in mdata.get("Chapter", []):
            for lv in ch.get("Level", []):
                sk = lv.get("SaveKey", "")
                if not sk:
                    empty_sk += 1
                    continue
                lcfg_uid = lv.get("Level", {}).get("Normal", "")
                fp = uid_map.get(lcfg_uid, "")
                ln_key = ""
                lv_num = 1
                if fp and os.path.exists(fp):
                    txt = open(fp, encoding="utf-8", errors="ignore").read()
                    idx = txt.rfind("[resource]")
                    tail = txt[idx:] if idx != -1 else txt
                    m_ln = re.search(r'^levelName\s*=\s*"([^"]*)"', tail, re.M)
                    if m_ln:
                        ln_key = m_ln.group(1).strip()
                    m_num = re.search(r"^levelNumber\s*=\s*(\d+)", tail, re.M)
                    if m_num:
                        lv_num = int(m_num.group(1))
                    else:
                        # Check external JSON if levelNumber is inside JSON
                        m_j = re.search(r'path="res://([^"]+\.json)"', txt)
                        if m_j:
                            jfp = os.path.join(ASSETS, m_j.group(1).replace("/", os.sep))
                            if os.path.exists(jfp):
                                try:
                                    jd = json.load(open(jfp, encoding="utf-8"))
                                    if "LevelNumber" in jd:
                                        lv_num = int(jd["LevelNumber"])
                                except Exception:
                                    pass

                en_raw = (lu_en(ln_key) or en_extra.get(ln_key) or ln_key or sk).replace("{LevelNumber}", str(lv_num))
                vi_raw = (lu_vi(ln_key) or vi_extra.get(ln_key) or ln_key or sk).replace("{LevelNumber}", str(lv_num))

                en_t = shorten_card_title(mode, sk, en_raw, "en")
                vi_t = shorten_card_title(mode, sk, vi_raw, "vi")

                if CJK_RE.search(en_t) or CJK_RE.search(vi_t):
                    cjk_issues.append((sk, ln_key, en_t, vi_t))
                if "{" in en_t or "{" in vi_t:
                    placeholder_issues.append((sk, en_t, vi_t))

                cards[sk] = f"{en_t}\x1f{vi_t}"

    out_path = os.path.join(OV, "heagon_level_cards.json")
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(cards, f, ensure_ascii=False, separators=(",", ":"))

    print(f"Generated {out_path}: {len(cards)} levels ({os.path.getsize(out_path):,} bytes), empty_sk={empty_sk}")
    print(f"CJK issues: {len(cjk_issues)}, placeholder issues: {len(placeholder_issues)}")
    if cjk_issues:
        for x in cjk_issues[:20]:
            print("  CJK:", x)
    if placeholder_issues:
        for x in placeholder_issues[:20]:
            print("  PH:", x)

    # Print diverse samples
    sample_keys = [
        "Level1_1", "Level6_11", "Level10_20",
        "Challenge_Level1_1", "Challenge_Level_Diamond1_1",
        "Survival_Level1_1", "Survival_Level_Entertainment1_1",
        "Vase_Level1", "IZM_Level1",
        "MiniGames_Level1_1", "Shooting_Level1_1", "Shooting_Level1_3",
        "IZM2_Level1_1", "HybridPark_Level1_1",
    ]
    print("\nSample card titles:")
    for k in sample_keys:
        if k in cards:
            en_v, vi_v = cards[k].split("\x1f", 1)
            print(f"  {k:32s} -> EN={en_v!r} | VI={vi_v!r}")


if __name__ == "__main__":
    main()
