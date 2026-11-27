"""Extract all translatable strings from PvZ Hybrid Remake v0.33 APK and cross-match Hybrid Classic glossary."""
import glob
import json
import os
import re
import struct
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "work", "official_apk", "assets")
DECOMP = os.path.join(ROOT, "work", "decompiled_src")
OUT_DIR = os.path.join(ROOT, "translations", "extracted")
CLASSIC_TRANS_DIR = r"D:\Torotic\PC\PVZ\pvz-hybrid-classic-workspace\translations"
os.makedirs(OUT_DIR, exist_ok=True)

SMAZ_RCB = [
    " ", "the", "e", "t", "a", "of", "o", "and", "i", "n", "s", "e ", "r", " th",
    " t", "in", "he", "th", "h", "he ", "to", "\r\n", "l", "s ", "d", " a", "an",
    "er", "c", " o", "d ", "on", " of", "re", "of ", "t ", ", ", "is", "u", "at",
    "   ", "n ", "or", "which", "f", "m", "as", "it", "that", "\n", "was", "en",
    "  ", " w", "es", " an", " i", "\r", "f ", "g", "p", "nd", " s", "nd ", "ed ",
    "w", "ed", "http://", "for", "te", "ing", "y ", "The", " c", "ti", "r ", "his",
    "st", " in", "ar", "nt", ",", " to", "y", "ng", " h", "with", "le", "al", "to ",
    "b", "ou", "be", "were", " b", "se", "o ", "ent", "ha", "ng ", "their", "\"",
    "hi", "from", " f", "in ", "de", "ion", "me", "v", ".", "ve", "all", "re ",
    "ri", "ro", "is ", "co", "f t", "are", "ea", ". ", "her", " m", "er ", " p",
    "es ", "by", "they", "di", "ra", "ic", "not", "s, ", "d t", "at ", "ce", "la",
    "h ", "ne", "as ", "tio", "on ", "n t", "io", "we", " a ", "om", ", a", "s o",
    "ur", "li", "ll", "ch", "had", "this", "e t", "g ", "e\r\n", " wh", "ere",
    " co", "e o", "a ", "us", " d", "ss", "\n\r\n", "\r\n\r", "=\"", " be", " e",
    "s a", "ma", "one", "t t", "or ", "but", "el", "so", "l ", "e s", "s,", "no",
    "ter", " wa", "iv", "ho", "e a", " r", "hat", "s t", "ns", "ch ", "wh", "tr",
    "ut", "/", "have", "ly ", "ta", " ha", " on", "tha", "-", " l", "ati", "en ",
    "pe", " re", "there", "ass", "si", " fo", "wa", "ec", "our", "who", "its", "z",
    "fo", "rs", ">", "ot", "un", "<", "im", "th ", "nc", "ate", "><", "ver", "ad",
    " we", "ly", "ee", " n", "id", " cl", "ac", "il", "</", "rt", " wi", "div",
    "e, ", " it", "whi", " ma", "ge", "x", "e c", "men", ".com"
]

CJK_RE = re.compile(r"[\u4e00-\u9fff]")


def smaz_decompress(buf: bytes) -> str:
    out = bytearray()
    i, n = 0, len(buf)
    while i < n:
        c = buf[i]
        if c == 254:
            if i + 1 < n:
                out.append(buf[i + 1])
            i += 2
        elif c == 255:
            if i + 1 < n:
                l = buf[i + 1] + 1
                out.extend(buf[i + 2 : i + 2 + l])
                i += 2 + l
            else:
                break
        else:
            out.extend(SMAZ_RCB[c].encode("latin1"))
            i += 1
    return out.decode("utf-8", "replace")


def parse_opt_translation(path: str):
    data = open(path, "rb").read()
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
    q += 4 + cl
    pc = struct.unpack_from("<I", data, q)[0]
    q += 4
    props = {}
    for _ in range(pc):
        nidx, vtype = struct.unpack_from("<II", data, q)
        q += 8
        pname = names[nidx]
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
            props[pname] = struct.unpack_from(f"<{cnt}I", data, q)
            q += cnt * 4
        else:
            raise ValueError(f"Unknown vtype {vtype} for {pname}")
    ht = props["hash_table"]
    bt = props["bucket_table"]
    sb = props["strings"]
    entries = []
    uncomp_samples = []
    for slot, bidx in enumerate(ht):
        if bidx == 0xFFFFFFFF:
            continue
        size = bt[bidx]
        func = bt[bidx + 1]
        base = bidx + 2
        for j in range(size):
            kh = bt[base + j * 4]
            sofs = bt[base + j * 4 + 1]
            clen = bt[base + j * 4 + 2]
            ulen = bt[base + j * 4 + 3]
            raw = sb[sofs : sofs + clen]
            if clen == ulen:
                if len(uncomp_samples) < 5:
                    uncomp_samples.append((clen, ulen, raw[:40]))
                txt = raw.decode("utf-8", "replace")
            else:
                txt = smaz_decompress(raw)
            has_nul = txt.endswith("\x00")
            entries.append({
                "slot": slot,
                "bucket_idx": bidx,
                "j": j,
                "func": func,
                "key_hash": kh,
                "text": txt.rstrip("\x00"),
                "had_nul": has_nul,
            })
    return props.get("locale", "en"), entries, uncomp_samples


def godot_hash(d: int, s: bytes) -> int:
    if d == 0:
        d = 0x1000193
    for b in s:
        d = ((d * 0x1000193) ^ b) & 0xFFFFFFFF
    return d


# 1) Parse Translate.zh.translation and Translate.en.translation
zh_loc, zh_entries, zh_uncomp = parse_opt_translation(os.path.join(ASSETS, "Asset/Translate/Translate.zh.translation"))
en_loc, en_entries, en_uncomp = parse_opt_translation(os.path.join(ASSETS, "Asset/Translate/Translate.en.translation"))
print(f"ZH entries: {len(zh_entries)} (uncomp samples: {zh_uncomp[:3]})")
print(f"EN entries: {len(en_entries)} (uncomp samples: {en_uncomp[:3]})")

# Collect candidate translation keys from all .tres, .tscn, .json, .cs to recover human-readable keys!
key_candidates = set()
key_pat = re.compile(r'"([A-Za-z0-9_.\-\u4e00-\u9fff ]{2,80})"')
for fp in glob.glob(os.path.join(ASSETS, "**", "*.tres"), recursive=True) + \
          glob.glob(os.path.join(ASSETS, "**", "*.tscn"), recursive=True) + \
          glob.glob(os.path.join(ASSETS, "Asset", "Config", "**", "*.json"), recursive=True) + \
          glob.glob(os.path.join(DECOMP, "*.cs")):
    try:
        txt = open(fp, encoding="utf-8", errors="ignore").read()
    except Exception:
        continue
    for m in key_pat.finditer(txt):
        key_candidates.add(m.group(1))
print(f"Collected {len(key_candidates):,} key candidates")

# Match keys against Translate.zh.translation hash_table!
zh_ht_len = 0
with open(os.path.join(ASSETS, "Asset/Translate/Translate.zh.translation"), "rb") as f:
    # quick count from max slot + 1? Let's get exact ht len
    pass
# Better: match by (slot, func, key_hash) using exact ht_len
def get_ht_len(path):
    data = open(path, "rb").read()
    pos = 4 + 20
    tlen = struct.unpack_from("<I", data, pos)[0]; pos += 4 + tlen + 20 + 44
    sc = struct.unpack_from("<I", data, pos)[0]; pos += 4
    names = []
    for _ in range(sc):
        sl = struct.unpack_from("<I", data, pos)[0]; pos += 4
        names.append(data[pos:pos+sl-1].decode("utf-8")); pos += sl
    pos += 8
    pl = struct.unpack_from("<I", data, pos)[0]; pos += 4 + pl
    q = struct.unpack_from("<Q", data, pos)[0]
    cl = struct.unpack_from("<I", data, q)[0]; q += 4 + cl
    pc = struct.unpack_from("<I", data, q)[0]; q += 4
    for _ in range(pc):
        nidx, vtype = struct.unpack_from("<II", data, q); q += 8
        pname = names[nidx]
        if vtype == 1: pass
        elif vtype == 2: q += 4
        elif vtype == 4: sl = struct.unpack_from("<I", data, q)[0]; q += 4 + sl + ((4-(sl%4))%4)
        elif vtype == 5: sl = struct.unpack_from("<I", data, q)[0]; q += 4 + sl
        elif vtype == 31: bl = struct.unpack_from("<I", data, q)[0]; q += 4 + bl + ((4-(bl%4))%4)
        elif vtype == 32:
            cnt = struct.unpack_from("<I", data, q)[0]; q += 4
            if pname == "hash_table": return cnt
            q += cnt * 4
    return 0

zh_ht_len = get_ht_len(os.path.join(ASSETS, "Asset/Translate/Translate.zh.translation"))
en_ht_len = get_ht_len(os.path.join(ASSETS, "Asset/Translate/Translate.en.translation"))
print(f"zh_ht_len={zh_ht_len}, en_ht_len={en_ht_len}")

zh_by_slot = defaultdict(list)
for idx, e in enumerate(zh_entries):
    zh_by_slot[e["slot"]].append((idx, e))
en_by_slot = defaultdict(list)
for e in en_entries:
    en_by_slot[e["slot"]].append(e)

matched_keys = 0
matched_en = 0
for cand in key_candidates:
    cb = cand.encode("utf-8")
    h0 = godot_hash(0, cb)
    zslot = h0 % zh_ht_len
    if zslot in zh_by_slot:
        for idx, e in zh_by_slot[zslot]:
            if "key" not in e and godot_hash(e["func"], cb) == e["key_hash"]:
                e["key"] = cand
                matched_keys += 1
                # Also look up official EN translation!
                eslot = h0 % en_ht_len
                for ee in en_by_slot.get(eslot, []):
                    if godot_hash(ee["func"], cb) == ee["key_hash"]:
                        e["official_en"] = ee["text"]
                        matched_en += 1
                        break
print(f"Recovered {matched_keys}/{len(zh_entries)} exact keys! Official EN matches: {matched_en}")

# 2) Build glossary from Classic workspace if available (Chinese -> EN/VI)
classic_zh_map = {}
classic_work = r"D:\Torotic\PC\PVZ\pvz-hybrid-classic-workspace"
# Pair Classic LawnStrings.txt (zh) with translations/strings_*.json (key -> en, vi)
classic_key_en_vi = {}
for fp in glob.glob(os.path.join(CLASSIC_TRANS_DIR, "strings_*.json")):
    try:
        arr = json.load(open(fp, encoding="utf-8"))
        if isinstance(arr, list):
            for it in arr:
                k = it.get("key")
                if k and it.get("en") and it.get("vi"):
                    classic_key_en_vi[k] = (it["en"], it["vi"])
                zh = it.get("zh") or it.get("cn") or it.get("orig") or ""
                if zh and it.get("en") and it.get("vi"):
                    classic_zh_map[zh.strip()] = (it["en"], it["vi"])
    except Exception:
        pass
# Find original Chinese LawnStrings.txt in classic workspace
for fp in glob.glob(os.path.join(classic_work, "**", "LawnStrings.txt"), recursive=True):
    if "en" in fp.lower() or "vi" in fp.lower():
        continue
    try:
        raw = open(fp, "rb").read()
        try:
            txt = raw.decode("utf-8")
        except UnicodeDecodeError:
            txt = raw.decode("gb18030", errors="ignore")
        if not CJK_RE.search(txt):
            continue
        cur_k, cur_v = None, []
        for line in txt.splitlines():
            m = re.match(r"^\[([A-Z0-9_]+)\]\s*$", line.strip())
            if m:
                if cur_k and cur_k in classic_key_en_vi:
                    zh_s = "\n".join(cur_v).strip()
                    if zh_s and CJK_RE.search(zh_s):
                        classic_zh_map[zh_s] = classic_key_en_vi[cur_k]
                cur_k, cur_v = m.group(1), []
            elif cur_k is not None:
                cur_v.append(line)
        if cur_k and cur_k in classic_key_en_vi:
            zh_s = "\n".join(cur_v).strip()
            if zh_s and CJK_RE.search(zh_s):
                classic_zh_map[zh_s] = classic_key_en_vi[cur_k]
    except Exception:
        pass
print(f"Classic direct zh->(en,vi) glossary entries: {len(classic_zh_map)}")
with open(os.path.join(OUT_DIR, "classic_glossary.json"), "w", encoding="utf-8") as f:
    json.dump({k: {"en": v[0], "vi": v[1]} for k, v in sorted(classic_zh_map.items())}, f, ensure_ascii=False, indent=2)

# Save full OptimizedTranslation dump (indexed 0..N-1)
out_opt = []
for i, e in enumerate(zh_entries):
    item = {
        "id": i,
        "slot": e["slot"],
        "bucket_idx": e["bucket_idx"],
        "j": e["j"],
        "func": e["func"],
        "key_hash": e["key_hash"],
        "key": e.get("key", ""),
        "zh": e["text"],
    }
    if "official_en" in e:
        item["official_en"] = e["official_en"]
    out_opt.append(item)

with open(os.path.join(OUT_DIR, "opt_translation_zh.json"), "w", encoding="utf-8") as f:
    json.dump(out_opt, f, ensure_ascii=False, indent=2)

# 3) Collect ALL extra hardcoded CJK strings from JSON, TRES (Config only), TSCN (UI text props only), and CS (core only)
extra_strings = {}  # zh -> set of sources

def add_extra(s, src):
    s = s.strip()
    if not s or not CJK_RE.search(s):
        return
    # Skip internal paths, animation layer names, debug log tags
    if s.startswith(("res://", "user://", "GUILayer/", "C:\\", "[TowerDefense", "[Loading]", "[GetFeature]", "[InvokeLifecycle]", "[Feature", "[Process", "[RemoveFeature]")):
        return
    if "复制" in s and ("图层" in s or "_" in s):
        return
    extra_strings.setdefault(s, set()).add(src)

# 3a) Config JSONs
for fp in glob.glob(os.path.join(ASSETS, "Asset", "Config", "**", "*.json"), recursive=True):
    rel = os.path.relpath(fp, ASSETS)
    txt = open(fp, encoding="utf-8", errors="ignore").read()
    for m in re.finditer(r'"(LevelName|Description|Text|Name|NpcTalk|Chapter|PacketGroupName\d+|ZombiePacketGroupName\d+)"\s*:\s*"((?:[^"\\]|\\.)*[\u4e00-\u9fff](?:[^"\\]|\\.)*)"', txt):
        try:
            val = json.loads('"' + m.group(2) + '"', strict=False)
        except Exception:
            val = m.group(2)
        add_extra(val, f"json:{m.group(1)}")

# 3b) Config TRES
for fp in glob.glob(os.path.join(ASSETS, "Asset", "Config", "**", "*.tres"), recursive=True):
    txt = open(fp, encoding="utf-8", errors="ignore").read()
    for m in re.finditer(r'(?:levelName|description|broadCastString|text)\s*=\s*"((?:[^"\\]|\\.)*)"', txt):
        try:
            val = json.loads('"' + m.group(1) + '"', strict=False)
        except Exception:
            val = m.group(1)
        add_extra(val, "tres:config")

# 3c) Core TSCN UI text properties (excluding addons/ and Asset/Anime/)
UI_PROP_RE = re.compile(r'^(?:text|tooltip_text|placeholder_text|title|dialog_text|popup/item_\d+/text)\s*=\s*"((?:[^"\\]|\\.)*)"\s*$', re.M)
for fp in glob.glob(os.path.join(ASSETS, "**", "*.tscn"), recursive=True):
    rel = os.path.relpath(fp, ASSETS)
    if rel.startswith(("addons\\", "Asset\\Anime\\")):
        continue
    txt = open(fp, encoding="utf-8", errors="ignore").read()
    for m in UI_PROP_RE.finditer(txt):
        try:
            val = json.loads('"' + m.group(1) + '"', strict=False)
        except Exception:
            val = m.group(1)
        add_extra(val, f"tscn:{os.path.basename(rel)}")

# 3d) Core C# UI string literals (excluding addons, StateMachine editor, DebugCommands, logger calls)
SKIP_CS = {"StateMachineDetailsPanel.cs", "StateMachineSimulationPanel.cs", "StateMachineGraphEditorSurface.cs",
           "StateMachineGraphNode.cs", "StateMachineTransitionChip.cs", "DebugCommands.cs", "BuiltinCommands.cs",
           "GameSaveManager.cs", "TowerDefenseBattleRegistry.cs", "TowerDefensePlantThreeCornpult.cs"}
CS_STR_RE = re.compile(r'(?<!\$)"((?:[^"\\]|\\.)*[\u4e00-\u9fff](?:[^"\\]|\\.)*)"')
CS_INTERP_RE = re.compile(r'\$"((?:[^"\\]|\\.)*[\u4e00-\u9fff](?:[^"\\]|\\.)*)"')
interp_templates = []
for fp in glob.glob(os.path.join(DECOMP, "*.cs")):
    fn = os.path.basename(fp)
    if fn in SKIP_CS:
        continue
    txt = open(fp, encoding="utf-8", errors="ignore").read()
    for line in txt.splitlines():
        ls = line.strip()
        if any(k in ls for k in ["GD.Print", "GD.Push", "ZLog", "AppendLiteral(", "GetNode<", "GetNodeOrNull<", "Logger", "Exception(", "throw "]):
            continue
        for m in CS_STR_RE.finditer(ls):
            try:
                val = json.loads('"' + m.group(1) + '"', strict=False)
            except Exception:
                val = m.group(1)
            add_extra(val, f"cs:{fn}")
        for m in CS_INTERP_RE.finditer(ls):
            interp_templates.append((fn, m.group(1)))

# Filter out strings already present verbatim in Translate.zh.translation (Wait: keep them too in extra if they are hardcoded in .tscn/.cs rather than tr()'d!)
extra_list = [{"zh": k, "sources": sorted(v)} for k, v in sorted(extra_strings.items())]
with open(os.path.join(OUT_DIR, "extra_cjk_strings.json"), "w", encoding="utf-8") as f:
    json.dump(extra_list, f, ensure_ascii=False, indent=2)
with open(os.path.join(OUT_DIR, "cs_interp_templates.json"), "w", encoding="utf-8") as f:
    json.dump(interp_templates, f, ensure_ascii=False, indent=2)

print(f"Extra unique hardcoded CJK strings: {len(extra_list)}")
print(f"C# interpolated CJK templates: {len(interp_templates)}")
print("Sample interp templates:", interp_templates[:15])
