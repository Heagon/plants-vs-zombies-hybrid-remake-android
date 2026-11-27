"""Patch Godot 4.7 project.binary (ECFG) for maximum Android runtime performance:
- application/run/flush_stdout_on_print = False (avoid sync stdout flush on every log line)
- debug/file_logging/enable_file_logging = False (avoid constant flash writes to user://logs/godot.log;
  Android logcat remains 100% active via __android_log_print!)
"""
import os
import struct
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC_BIN = os.path.join(ROOT, "work", "official_apk", "assets", "project.binary")
DST_BIN = os.path.join(ROOT, "work", "overlay", "assets", "project.binary")

BOOL_OVERRIDES = {
    "application/run/flush_stdout_on_print": False,
    "debug/file_logging/enable_file_logging": False,
}


def parse_ecfg(data: bytes) -> list[tuple[str, bytes]]:
    magic, count = struct.unpack_from("<4sI", data, 0)
    assert magic == b"ECFG", f"Invalid magic: {magic!r}"
    pos = 8
    entries = []
    for _ in range(count):
        klen = struct.unpack_from("<I", data, pos)[0]
        pos += 4
        key = data[pos : pos + klen].decode("utf-8")
        pos += klen
        vlen = struct.unpack_from("<I", data, pos)[0]
        pos += 4
        vraw = data[pos : pos + vlen]
        pos += vlen
        entries.append((key, vraw))
    assert pos == len(data), f"Trailing bytes: {pos} != {len(data)}"
    return entries


def build_ecfg(entries: list[tuple[str, bytes]]) -> bytes:
    out = bytearray(b"ECFG")
    out.extend(struct.pack("<I", len(entries)))
    for key, vraw in entries:
        kb = key.encode("utf-8")
        out.extend(struct.pack("<I", len(kb)))
        out.extend(kb)
        out.extend(struct.pack("<I", len(vraw)))
        out.extend(vraw)
    return bytes(out)


def main():
    src = sys.argv[1] if len(sys.argv) > 1 else SRC_BIN
    dst = sys.argv[2] if len(sys.argv) > 2 else DST_BIN
    orig = open(src, "rb").read()
    entries = parse_ecfg(orig)

    patched = []
    changed = 0
    for key, vraw in entries:
        if key in BOOL_OVERRIDES:
            vtype, old_val = struct.unpack_from("<II", vraw, 0)
            assert vtype == 1 and len(vraw) == 8, f"Unexpected bool encoding for {key}"
            new_val = 1 if BOOL_OVERRIDES[key] else 0
            vraw = struct.pack("<II", 1, new_val)
            print(f"Patched {key}: {bool(old_val)} -> {bool(new_val)}")
            changed += 1
        patched.append((key, vraw))

    assert changed == len(BOOL_OVERRIDES), f"Expected {len(BOOL_OVERRIDES)} overrides, applied {changed}"
    out = build_ecfg(patched)
    # Roundtrip check
    chk = parse_ecfg(out)
    assert len(chk) == len(entries)
    for (k1, v1), (k2, v2) in zip(entries, chk):
        assert k1 == k2
        if k1 not in BOOL_OVERRIDES:
            assert v1 == v2, f"Unexpected diff on {k1}"

    os.makedirs(os.path.dirname(os.path.abspath(dst)), exist_ok=True)
    with open(dst, "wb") as f:
        f.write(out)
    print(f"Wrote optimized project.binary -> {dst} ({len(out):,} bytes, roundtrip OK)")


if __name__ == "__main__":
    main()
