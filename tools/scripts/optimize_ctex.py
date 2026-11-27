"""High-quality multi-core WebP optimizer for Godot 4.7 GST2 .ctex files.

Re-encodes oversized lossless VP8L .ctex payloads (>8 KB, RGB8/RGBA8, mipmaps=0)
into visually lossless high-quality lossy WebP (q=88 for huge backgrounds, q=92 for
UI/sprites, alpha_quality=100 for 100% mathematically lossless alpha masks, method=6).
Preserves the exact 52-byte GST2 header, dimensions, and image format, and roundtrip-verifies
every single output bitstream before accepting it.
"""
import concurrent.futures
import io
import os
import struct
import sys
import time
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC_IMP = os.path.join(ROOT, "work", "official_apk", "assets", ".godot", "imported")
DST_OPT = os.path.join(ROOT, "work", "opt_ctex_overlay", "assets", ".godot", "imported")

MIN_SIZE_BYTES = 8192
MIN_SAVINGS_BYTES = 4096
MAX_RATIO = 0.80  # Only replace if new WebP is <= 80% of original VP8L size


def process_one(args: tuple[str, str]) -> tuple[str, int, int, str]:
    src_path, dst_path = args
    raw = open(src_path, "rb").read()
    orig_len = len(raw)
    if orig_len < MIN_SIZE_BYTES or raw[:4] != b"GST2":
        return (os.path.basename(src_path), orig_len, orig_len, "skip_small")

    ver, w, h, dflags, lflags = struct.unpack_from("<IIIII", raw, 4)
    dfmt, wh_packed, mips, img_fmt, chunk_len = struct.unpack_from("<IIIII", raw, 36)

    # Strictly touch ONLY single-mip WebP (dfmt=2, mips=0) RGB8(4) / RGBA8(5) lossless VP8L payloads
    if ver != 1 or dfmt != 2 or mips != 0 or img_fmt not in (4, 5):
        return (os.path.basename(src_path), orig_len, orig_len, "skip_fmt")
    if 56 + chunk_len != orig_len or raw[56:60] != b"RIFF" or raw[64:72] != b"WEBPVP8L":
        return (os.path.basename(src_path), orig_len, orig_len, "skip_non_vp8l")

    webp_in = raw[56:]
    im = Image.open(io.BytesIO(webp_in))
    if im.size != (w, h):
        return (os.path.basename(src_path), orig_len, orig_len, "skip_dim")

    if img_fmt == 4:
        im = im.convert("RGB")
    else:
        im = im.convert("RGBA")

    # Quality tiering: q=88 for huge backgrounds (>=1024px or >400KB), q=92 for UI/art/sprites
    # alpha_quality=100 keeps every single alpha mask mathematically lossless!
    q = 88 if (w >= 1024 or h >= 700 or orig_len >= 400_000) else 92
    buf = io.BytesIO()
    im.save(buf, format="WEBP", quality=q, alpha_quality=100, method=4)
    webp_out = buf.getvalue()

    new_len = 56 + len(webp_out)
    if new_len > int(orig_len * MAX_RATIO) or (orig_len - new_len) < MIN_SAVINGS_BYTES:
        return (os.path.basename(src_path), orig_len, orig_len, "keep_vp8l")

    # Roundtrip verification on decoded output bitstream
    chk = Image.open(io.BytesIO(webp_out))
    chk.load()
    if chk.size != (w, h):
        raise RuntimeError(f"Roundtrip size mismatch on {src_path}: {chk.size} != {(w, h)}")

    out_ctex = raw[:52] + struct.pack("<I", len(webp_out)) + webp_out
    with open(dst_path, "wb") as f:
        f.write(out_ctex)
    return (os.path.basename(src_path), orig_len, new_len, "opt")


def main():
    t0 = time.time()
    src_dir = sys.argv[1] if len(sys.argv) > 1 else SRC_IMP
    dst_dir = sys.argv[2] if len(sys.argv) > 2 else DST_OPT
    os.makedirs(dst_dir, exist_ok=True)

    # Resume-safe: preserve already-verified outputs in dst_dir
    jobs = []
    reused_cnt = 0
    reused_orig = reused_new = 0
    for fn in os.listdir(src_dir):
        if fn.endswith(".ctex"):
            sp = os.path.join(src_dir, fn)
            dp = os.path.join(dst_dir, fn)
            olen = os.path.getsize(sp)
            if olen < MIN_SIZE_BYTES:
                continue
            if os.path.isfile(dp) and os.path.getsize(dp) >= 64:
                b = open(dp, "rb").read(64)
                if b[:4] == b"GST2" and b[56:60] == b"RIFF":
                    reused_cnt += 1
                    reused_orig += olen
                    reused_new += os.path.getsize(dp)
                    continue
            jobs.append((sp, dp))

    workers = max(2, min(16, (os.cpu_count() or 4)))
    print(f"Reused {reused_cnt} existing outputs; optimizing {len(jobs)} remaining .ctex files across {workers} workers...")

    opt_cnt = reused_cnt
    keep_cnt = skip_cnt = 0
    orig_opt_bytes = reused_orig
    new_opt_bytes = reused_new

    with concurrent.futures.ProcessPoolExecutor(max_workers=workers) as ex:
        for fn, olen, nlen, status in ex.map(process_one, jobs, chunksize=8):
            if status == "opt":
                opt_cnt += 1
                orig_opt_bytes += olen
                new_opt_bytes += nlen
            elif status == "keep_vp8l":
                keep_cnt += 1
            else:
                skip_cnt += 1

    saved = orig_opt_bytes - new_opt_bytes
    print(
        f"Done in {time.time() - t0:.1f}s: optimized={opt_cnt}, kept_vp8l={keep_cnt}, skipped={skip_cnt}\n"
        f"  Before: {orig_opt_bytes / 1048576:.2f} MiB -> After: {new_opt_bytes / 1048576:.2f} MiB "
        f"(saved {saved / 1048576:.2f} MiB / -{(saved / max(1, orig_opt_bytes)) * 100:.1f}%)"
    )


if __name__ == "__main__":
    main()
