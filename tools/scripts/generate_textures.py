"""Generate crisp English and Vietnamese localized UI textures (WebP) for PvZ Hybrid Remake v0.33.

Outputs to:
  <overlay_dir>/assets/Asset/Translate/textures/en/<rel_path>.webp
  <overlay_dir>/assets/Asset/Translate/textures/vi/<rel_path>.webp
Also generates a manifest JSON mapping original res://Asset/Texture/... paths -> localized webp paths,
plus visual verification contact sheets in work/tex_preview/.
"""
import io
import json
import math
import os
import re
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PREVIEW_SRC = os.path.join(ROOT, "work", "gui_preview")
OFFICIAL_ASSETS = os.path.join(ROOT, "work", "official_apk", "assets")
FONT_BOLD = os.environ.get("PVZ_FONT_BOLD", os.path.join(ROOT, "tools", "PvZ2_VH_Bold.ttf"))
TEX_PREVIEW = os.path.join(ROOT, "work", "tex_preview")
os.makedirs(TEX_PREVIEW, exist_ok=True)


def load_source_image(rel_path: str) -> Image.Image:
    """Load source texture from work/gui_preview, falling back to decoding .ctex from official_apk/assets."""
    src_p = os.path.join(PREVIEW_SRC, rel_path.replace("/", os.sep))
    if os.path.exists(src_p):
        return Image.open(src_p).convert("RGBA")
    imp_p = os.path.join(OFFICIAL_ASSETS, "Asset", "Texture", rel_path.replace("/", os.sep) + ".import")
    if os.path.exists(imp_p):
        imp_txt = open(imp_p, encoding="utf-8", errors="ignore").read()
        m = re.search(r'path="res://([^"]+\.ctex)"', imp_txt)
        if m:
            ctex_p = os.path.join(OFFICIAL_ASSETS, m.group(1).replace("/", os.sep))
            if os.path.exists(ctex_p):
                data = open(ctex_p, "rb").read()
                for sig, kind in ((b"RIFF", "webp"), (b"\x89PNG\r\n\x1a\n", "png"), (b"\xff\xd8\xff", "jpg")):
                    idx = data.find(sig)
                    if idx != -1 and idx < 256:
                        if kind == "webp" and data[idx + 8 : idx + 12] != b"WEBP":
                            continue
                        return Image.open(io.BytesIO(data[idx:])).convert("RGBA")
    raise FileNotFoundError(f"Missing source texture for {rel_path}")


def load_font(size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(FONT_BOLD, max(8, int(size)))


def fit_font(draw: ImageDraw.ImageDraw, text: str, max_w: int, max_h: int, max_size: int = 120, min_size: int = 10, stroke: int = 2):
    lines = text.split("\n")
    for sz in range(int(max_size), min_size - 1, -1):
        f = load_font(sz)
        widths, heights = [], []
        for ln in lines:
            bb = draw.textbbox((0, 0), ln, font=f, stroke_width=stroke)
            widths.append(bb[2] - bb[0])
            heights.append(bb[3] - bb[1])
        total_h = sum(heights) + max(0, len(lines) - 1) * int(sz * 0.16)
        if max(widths, default=0) <= max_w and total_h <= max_h:
            return f
    return load_font(min_size)


def draw_styled_text(
    img: Image.Image,
    box: tuple[int, int, int, int],
    text: str,
    fill=(255, 255, 255, 255),
    stroke_fill=(20, 20, 20, 255),
    stroke_w: int = 3,
    shadow=(0, 0, 0, 160),
    shadow_off=(2, 3),
    glow=None,
    glow_radius: int = 6,
    angle: float = 0.0,
    max_size: int = 90,
    align: str = "center",
):
    """Draw multi-line stylized text centered in `box` with optional rotation, shadow, outline, and glow."""
    x0, y0, x1, y1 = box
    bw, bh = max(8, x1 - x0), max(8, y1 - y0)
    # Render onto oversized transparent canvas so rotation never clips
    pad = int(max(bw, bh) * 0.4) + 20
    cw, ch = bw + pad * 2, bh + pad * 2
    layer = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    font = fit_font(d, text, int(bw * 0.96), int(bh * 0.94), max_size=max_size, stroke=stroke_w)

    lines = text.split("\n")
    line_boxes = [d.textbbox((0, 0), ln, font=font, stroke_width=stroke_w) for ln in lines]
    line_heights = [bb[3] - bb[1] for bb in line_boxes]
    spacing = int(font.size * 0.14)
    total_h = sum(line_heights) + max(0, len(lines) - 1) * spacing

    def render_pass(target_draw, color, sw, sfill, ox=0, oy=0):
        cy = (ch - total_h) // 2 + oy
        for ln, bb, lh in zip(lines, line_boxes, line_heights):
            lw = bb[2] - bb[0]
            if align == "left":
                cx = pad + ox
            elif align == "right":
                cx = cw - pad - lw + ox
            else:
                cx = (cw - lw) // 2 + ox
            target_draw.text((cx - bb[0], cy - bb[1]), ln, font=font, fill=color, stroke_width=sw, stroke_fill=sfill)
            cy += lh + spacing

    if glow is not None:
        gl = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        gd = ImageDraw.Draw(gl)
        render_pass(gd, glow, stroke_w + 3, glow)
        gl = gl.filter(ImageFilter.GaussianBlur(radius=glow_radius))
        layer = Image.alpha_composite(layer, gl)
        d = ImageDraw.Draw(layer)

    if shadow is not None:
        render_pass(d, shadow, stroke_w, shadow, shadow_off[0], shadow_off[1])

    render_pass(d, fill, stroke_w, stroke_fill)

    if abs(angle) > 0.1:
        layer = layer.rotate(angle, resample=Image.Resampling.BICUBIC, expand=False)

    # Paste centered over box
    px = x0 - pad
    py = y0 - pad
    img.alpha_composite(layer, (px, py))


def patch_region_from_border(img: Image.Image, box: tuple[int, int, int, int], mode: str = "vertical", blur: int = 2):
    """Smoothly erase baked Chinese glyphs inside `box` by interpolating clean texture pixels from borders."""
    w, h = img.size
    x0, y0, x1, y1 = max(0, box[0]), max(0, box[1]), min(w, box[2]), min(h, box[3])
    if x1 <= x0 or y1 <= y0:
        return
    px = img.load()
    patch = Image.new("RGBA", (x1 - x0, y1 - y0))
    ppx = patch.load()

    if mode == "vertical":
        top_y = max(0, y0 - 2)
        bot_y = min(h - 1, y1 + 1)
        for y in range(y1 - y0):
            t = y / max(1, (y1 - y0 - 1))
            for x in range(x1 - x0):
                r1, g1, b1, a1 = px[x0 + x, top_y]
                r2, g2, b2, a2 = px[x0 + x, bot_y]
                # If one side is transparent, use the opaque side
                if a1 < 40 and a2 >= 40:
                    r, g, b, a = r2, g2, b2, a2
                elif a2 < 40 and a1 >= 40:
                    r, g, b, a = r1, g1, b1, a1
                else:
                    r = int(r1 * (1 - t) + r2 * t)
                    g = int(g1 * (1 - t) + g2 * t)
                    b = int(b1 * (1 - t) + b2 * t)
                    a = int(a1 * (1 - t) + a2 * t)
                ppx[x, y] = (r, g, b, a)
    elif mode == "horizontal":
        lx = max(0, x0 - 2)
        rx = min(w - 1, x1 + 1)
        for y in range(y1 - y0):
            r1, g1, b1, a1 = px[lx, y0 + y]
            r2, g2, b2, a2 = px[rx, y0 + y]
            for x in range(x1 - x0):
                t = x / max(1, (x1 - x0 - 1))
                if a1 < 40 and a2 >= 40:
                    r, g, b, a = r2, g2, b2, a2
                elif a2 < 40 and a1 >= 40:
                    r, g, b, a = r1, g1, b1, a1
                else:
                    r = int(r1 * (1 - t) + r2 * t)
                    g = int(g1 * (1 - t) + g2 * t)
                    b = int(b1 * (1 - t) + b2 * t)
                    a = int(a1 * (1 - t) + a2 * t)
                ppx[x, y] = (r, g, b, a)
    elif mode == "clear":
        patch = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    else:
        # Solid average of opaque border ring
        samples = []
        for x in range(x0, x1):
            for yy in (max(0, y0 - 2), min(h - 1, y1 + 1)):
                if px[x, yy][3] > 180:
                    samples.append(px[x, yy])
        for y in range(y0, y1):
            for xx in (max(0, x0 - 2), min(w - 1, x1 + 1)):
                if px[xx, y][3] > 180:
                    samples.append(px[xx, y])
        if samples:
            avg = tuple(sum(c[i] for c in samples) // len(samples) for i in range(4))
        else:
            avg = (120, 120, 120, 255)
        patch = Image.new("RGBA", (x1 - x0, y1 - y0), avg)

    if mode != "clear" and blur > 0:
        patch = patch.filter(ImageFilter.GaussianBlur(radius=blur))
        # Preserve original alpha mask so rounded edges/silhouettes remain crisp!
        orig_crop = img.crop((x0, y0, x1, y1))
        _, _, _, orig_a = orig_crop.split()
        pr, pg, pb, _ = patch.split()
        patch = Image.merge("RGBA", (pr, pg, pb, orig_a))

    img.paste(patch, (x0, y0))


def build_logo(orig_size: tuple[int, int], lang: str) -> Image.Image:
    w, h = orig_size
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    # Top title: PLANTS vs. ZOMBIES
    draw_styled_text(
        im, (int(w * 0.04), int(h * 0.02), int(w * 0.50), int(h * 0.66)),
        "PLANTS",
        fill=(132, 240, 48, 255), stroke_fill=(18, 56, 12, 255), stroke_w=8,
        shadow=(0, 0, 0, 210), shadow_off=(4, 6), glow=(160, 255, 80, 110), glow_radius=5, max_size=140,
    )
    draw_styled_text(
        im, (int(w * 0.45), int(h * 0.14), int(w * 0.57), int(h * 0.60)),
        "vs.",
        fill=(245, 245, 245, 255), stroke_fill=(35, 35, 35, 255), stroke_w=6,
        shadow=(0, 0, 0, 200), shadow_off=(3, 5), max_size=76,
    )
    draw_styled_text(
        im, (int(w * 0.55), int(h * 0.02), int(w * 0.96), int(h * 0.66)),
        "ZOMBIES",
        fill=(198, 212, 218, 255), stroke_fill=(38, 22, 22, 255), stroke_w=8,
        shadow=(0, 0, 0, 210), shadow_off=(4, 6), max_size=140,
    )
    sub = "HYBRID REMAKE  v0.33" if lang == "en" else "BẢN LAI TẠO REMAKE  v0.33"
    draw_styled_text(
        im, (int(w * 0.12), int(h * 0.58), int(w * 0.88), int(h * 0.98)),
        sub,
        fill=(255, 214, 56, 255), stroke_fill=(130, 22, 10, 255), stroke_w=6,
        shadow=(0, 0, 0, 220), shadow_off=(3, 4), glow=(255, 110, 20, 140), glow_radius=6, max_size=68,
    )
    return im


def build_help_mobile(orig_img: Image.Image, lang: str) -> Image.Image:
    im = orig_img.copy().convert("RGBA")
    w, h = im.size
    # Clean the interior parchment area where Chinese text sits
    patch_region_from_border(im, (int(w * 0.14), int(h * 0.14), int(w * 0.88), int(h * 0.86)), mode="avg", blur=8)
    if lang == "en":
        title = "GAME & MOBILE TOUCH GUIDE"
        body = (
            "DECK PRESETS:\n"
            "• Tap the Save icon on Seed Select to save your deck.\n"
            "• Tap a group to equip all cards; double-tap to rename.\n\n"
            "MOBILE TOUCH ASSIST:\n"
            "• AUTO-COLLECT SUN: Sun resting on the ground >2s is\n"
            "  auto-collected (toggle AutoSun in [PAD] battle bar).\n"
            "• HERO MOVE HANDLE: Appears above movable Heroes\n"
            "  only in Hero/Shooting stages — drag to snap onto any\n"
            "  grid cell (supports multiple Heroes; hides while planting).\n"
            "• CANCEL (×): Right-Click — cancels Cob Cannon aim,\n"
            "  held Seed Packets, Shovel, Glove, or Zen Garden tools.\n"
            "• [PAD] BAR: AutoSun, Plant/Zombie HP, Zoom +/-, VI/EN."
        )
    else:
        title = "HƯỚNG DẪN CHƠI & CẢM ỨNG MOBILE"
        body = (
            "LƯU BỘ THẺ (PRESET):\n"
            "• Chạm biểu tượng Lưu ở màn chọn thẻ để lưu đội hình.\n"
            "• Chạm 1 lần để chọn nhanh cả nhóm; chạm 2 lần để đổi tên.\n\n"
            "HỖ TRỢ CẢM ỨNG MOBILE:\n"
            "• TỰ NHẶT MẶT TRỜI: Mặt trời rơi xuống đất quá 2 giây\n"
            "  sẽ tự động nhặt (bật/tắt Nhặt MT trong thanh [ĐK]).\n"
            "• NÚT KÉO HERO: Chỉ hiện trên đầu Hero ở màn di chuyển\n"
            "  được — giữ kéo sang ô bất kỳ sẽ tự khớp đúng ô lưới\n"
            "  (kéo được nhiều Hero; tự ẩn khi cầm thẻ trồng cây).\n"
            "• NÚT HỦY (×): Thay chuột phải — hủy ngắm Đại Bác Ngô,\n"
            "  hủy cầm thẻ, Xẻng, Găng Tay hoặc dụng cụ Vườn Thiền.\n"
            "• THANH [ĐK]: Nhặt MT, máu Cây/Zombie, Zoom +/-, VI/EN."
        )
    draw_styled_text(im, (int(w * 0.14), int(h * 0.13), int(w * 0.86), int(h * 0.25)), title,
                     fill=(36, 22, 12, 255), stroke_fill=(245, 232, 185, 255), stroke_w=2, shadow=None, max_size=48, angle=1.5)
    draw_styled_text(im, (int(w * 0.14), int(h * 0.26), int(w * 0.88), int(h * 0.86)), body,
                     fill=(32, 24, 16, 255), stroke_fill=(248, 238, 198, 180), stroke_w=1, shadow=None, max_size=26, align="left", angle=1.0)
    return im


def build_gameplay_manual(orig_img: Image.Image, lang: str) -> Image.Image:
    im = orig_img.copy().convert("RGBA")
    w, h = im.size
    # Clean central paper body keeping cute doodle frame borders intact
    patch_region_from_border(im, (int(w * 0.15), int(h * 0.10), int(w * 0.85), int(h * 0.89)), mode="avg", blur=5)
    if lang == "en":
        title = "ARENA PLAY GUIDE"
        body = (
            "Welcome to the Arena!\n\n"
            "Each round picks a random custom\n"
            "level as your next challenge.\n\n"
            "Your run ends upon reaching\n"
            "12 Wins or 3 Losses!\n\n"
            "More wins = bigger rewards!"
        )
    else:
        title = "SỔ HƯỚNG DẪN ĐẤU TRƯỜNG"
        body = (
            "Chào mừng đến Đấu Trường!\n\n"
            "Mỗi lượt sẽ rút ngẫu nhiên một màn\n"
            "tự tạo làm thử thách tiếp theo.\n\n"
            "Chuỗi đấu kết thúc khi bạn đạt\n"
            "12 trận Thắng hoặc 3 trận Thua!\n\n"
            "Thắng càng nhiều, quà càng khủng!"
        )
    draw_styled_text(im, (int(w * 0.16), int(h * 0.11), int(w * 0.84), int(h * 0.25)), title,
                     fill=(28, 32, 46, 255), stroke_fill=(248, 248, 252, 255), stroke_w=2, shadow=None, max_size=40)
    draw_styled_text(im, (int(w * 0.16), int(h * 0.26), int(w * 0.84), int(h * 0.86)), body,
                     fill=(26, 30, 42, 255), stroke_fill=(245, 248, 252, 200), stroke_w=1, shadow=None, max_size=28, align="center")
    return im


def build_online_read_paper(orig_img: Image.Image, lang: str) -> Image.Image:
    im = orig_img.copy().convert("RGBA")
    w, h = im.size
    patch_region_from_border(im, (int(w * 0.12), int(h * 0.08), int(w * 0.86), int(h * 0.88)), mode="avg", blur=6)
    if lang == "en":
        title = "CRYSTAL EXCHANGE RULES"
        body = "• Clear online levels to earn Crystals!\n• Each regular online level grants 1 Crystal.\n• Collect Crystals to redeem Plants & Skins!\n• Have fun playing!"
    else:
        title = "QUY TẮC ĐỔI PHA LÊ"
        body = "• Vượt màn trực tuyến để nhận Pha Lê!\n• Mỗi màn thường trực tuyến thưởng 1 Pha Lê.\n• Tích Pha Lê để đổi Cây & Trang Phục!\n• Chúc bạn chơi vui vẻ!"
    draw_styled_text(im, (int(w * 0.14), int(h * 0.08), int(w * 0.84), int(h * 0.24)), title,
                     fill=(25, 25, 30, 255), stroke_fill=(245, 245, 245, 160), stroke_w=1, shadow=None, max_size=36)
    draw_styled_text(im, (int(w * 0.14), int(h * 0.26), int(w * 0.84), int(h * 0.84)), body,
                     fill=(30, 32, 42, 255), stroke_fill=(245, 245, 245, 140), stroke_w=1, shadow=None, max_size=24, align="left")
    return im


# Declarative spec of localized textures:
# res_path (relative to Asset/Texture/) -> (spec_dict)
SPECS = {
    # === BATTLE WORDS (text-only transparent) ===
    "GUI/General/BattleWord/BattleStartReady.png": dict(mode="blank", en="READY...", vi="CHUẨN BỊ...", fill=(242, 34, 24, 255), stroke=(15, 10, 10, 255), sw=6, max_size=90),
    "GUI/General/BattleWord/BattleStartSet.png": dict(mode="blank", en="SET...", vi="SẴN SÀNG...", fill=(242, 34, 24, 255), stroke=(15, 10, 10, 255), sw=6, max_size=90),
    "GUI/General/BattleWord/BattleStartPlant.png": dict(mode="blank", en="PLANT!", vi="TRỒNG!", fill=(250, 42, 24, 255), stroke=(15, 10, 10, 255), sw=7, max_size=110),
    "GUI/General/BattleWord/BattleApproching.png": dict(mode="blank", en="A HUGE WAVE OF ZOMBIES IS APPROACHING!", vi="MỘT ĐỢT ZOMBIE LỚN ĐANG TỚI!", fill=(242, 32, 24, 255), stroke=(15, 10, 10, 255), sw=5, max_size=64),
    "GUI/General/BattleWord/BattleFinalWave.png": dict(mode="blank", en="FINAL WAVE!", vi="ĐỢT CUỐI CÙNG!", fill=(250, 38, 24, 255), stroke=(15, 10, 10, 255), sw=6, max_size=86),

    # === MAIN MENU TOMBSTONES & BUTTONS ===
    "GUI/MainMenu/AdventureMode0.png": dict(mode="patch", box=(0.04, 0.12, 0.95, 0.88), pmode="avg", en="ADVENTURE", vi="PHIÊU LƯU", fill=(36, 40, 48, 255), stroke=(188, 194, 206, 210), sw=2, angle=-6.5, max_size=62),
    "GUI/MainMenu/AdventureMode1.png": dict(mode="patch", box=(0.04, 0.12, 0.95, 0.88), pmode="avg", en="ADVENTURE", vi="PHIÊU LƯU", fill=(22, 26, 36, 255), stroke=(235, 242, 255, 230), sw=3, glow=(180, 240, 255, 110), angle=-6.5, max_size=62),
    "GUI/MainMenu/ChallengeMode0.png": dict(mode="patch", box=(0.04, 0.12, 0.95, 0.88), pmode="avg", en="CHALLENGES", vi="THỬ THÁCH", fill=(36, 40, 48, 255), stroke=(188, 194, 206, 210), sw=2, angle=-6.5, max_size=56),
    "GUI/MainMenu/ChallengeMode1.png": dict(mode="patch", box=(0.04, 0.12, 0.95, 0.88), pmode="avg", en="CHALLENGES", vi="THỬ THÁCH", fill=(22, 26, 36, 255), stroke=(235, 242, 255, 230), sw=3, glow=(180, 240, 255, 110), angle=-6.5, max_size=56),
    "GUI/MainMenu/SurvivalMode0.png": dict(mode="patch", box=(0.04, 0.12, 0.95, 0.88), pmode="avg", en="SURVIVAL", vi="SINH TỒN", fill=(36, 40, 48, 255), stroke=(188, 194, 206, 210), sw=2, angle=-8.5, max_size=56),
    "GUI/MainMenu/SurvivalMode1.png": dict(mode="patch", box=(0.04, 0.12, 0.95, 0.88), pmode="avg", en="SURVIVAL", vi="SINH TỒN", fill=(22, 26, 36, 255), stroke=(235, 242, 255, 230), sw=3, glow=(180, 240, 255, 110), angle=-8.5, max_size=56),

    "GUI/MainMenu/BattleGame.png": dict(mode="blank", en="ONLINE\nCO-OP", vi="ĐẤU\nMẠNG", fill=(235, 240, 248, 255), stroke=(18, 18, 22, 255), sw=5, max_size=56),
    "GUI/MainMenu/BattleGameLight.png": dict(mode="patch", box=(0.08, 0.22, 0.92, 0.86), pmode="avg", en="ONLINE\nCO-OP", vi="ĐẤU\nMẠNG", fill=(255, 245, 255, 255), stroke=(195, 35, 145, 255), sw=5, glow=(255, 90, 210, 170), max_size=52),
    "GUI/MainMenu/MiniGame.png": dict(mode="blank", en="MINI\nGAMES", vi="MINI\nGAME", fill=(235, 240, 248, 255), stroke=(18, 18, 22, 255), sw=4, max_size=50),
    "GUI/MainMenu/MiniGame_light.png": dict(mode="patch", box=(0.20, 0.18, 0.80, 0.82), pmode="avg", en="MINI\nGAMES", vi="MINI\nGAME", fill=(255, 245, 255, 255), stroke=(195, 35, 145, 255), sw=4, glow=(255, 90, 210, 170), max_size=44),
    "GUI/MainMenu/PuzzleGame.png": dict(mode="blank", en="PUZZLE", vi="GIẢI ĐỐ", fill=(235, 240, 248, 255), stroke=(18, 18, 22, 255), sw=5, max_size=54),
    "GUI/MainMenu/PuzzleGameLight.png": dict(mode="patch", box=(0.20, 0.12, 0.80, 0.58), pmode="avg", en="PUZZLE", vi="GIẢI ĐỐ", fill=(255, 245, 255, 255), stroke=(195, 35, 145, 255), sw=5, glow=(255, 90, 210, 170), max_size=48),
    "GUI/MainMenu/MoreGames.png": dict(mode="patch", box=(0.24, 0.18, 0.76, 0.82), pmode="avg", en="MORE\nMODES", vi="THÊM\nCHẾ ĐỘ", fill=(32, 36, 44, 255), stroke=(190, 200, 212, 190), sw=2, angle=6.0, max_size=34),
    "GUI/MainMenu/MoreGamesLight.png": dict(mode="patch", box=(0.24, 0.18, 0.76, 0.82), pmode="avg", en="MORE\nMODES", vi="THÊM\nCHẾ ĐỘ", fill=(20, 26, 34, 255), stroke=(230, 250, 255, 230), sw=2, glow=(160, 240, 255, 130), angle=6.0, max_size=34),

    "GUI/MainMenu/HybridPark.png": dict(mode="patch", box=(0.20, 0.56, 0.80, 0.90), pmode="avg", en="HYBRID PARK", vi="CÔNG VIÊN", fill=(255, 248, 210, 255), stroke=(70, 38, 10, 255), sw=4, max_size=34),
    "GUI/MainMenu/HybridParkLight.png": dict(mode="patch", box=(0.20, 0.56, 0.80, 0.90), pmode="avg", en="HYBRID PARK", vi="CÔNG VIÊN", fill=(255, 255, 220, 255), stroke=(120, 62, 10, 255), sw=4, glow=(255, 230, 80, 140), max_size=34),
    "GUI/MainMenu/IZM2Game.png": dict(mode="izm2", en="I, ZOMBIE:\nADVENTURE", vi="TÔI LÀ\nZOMBIE", fill=(250, 230, 255, 255), stroke=(65, 18, 88, 255), sw=4, max_size=34),
    "GUI/MainMenu/IZM2GameLight.png": dict(mode="izm2", en="I, ZOMBIE:\nADVENTURE", vi="TÔI LÀ\nZOMBIE", fill=(255, 245, 255, 255), stroke=(150, 25, 145, 255), sw=4, glow=(255, 110, 240, 160), max_size=34),

    "GUI/MainMenu/SelectorScreenAlmanac.png": dict(mode="patch", box=(0.20, 0.14, 0.74, 0.72), pmode="avg", en="ALMANAC", vi="SỔ TAY", fill=(86, 46, 16, 255), stroke=(238, 212, 154, 200), sw=2, angle=-10.0, max_size=34),
    "GUI/MainMenu/SelectorScreenAlmanacHighlight.png": dict(mode="patch", box=(0.20, 0.14, 0.74, 0.72), pmode="avg", en="ALMANAC", vi="SỔ TAY", fill=(96, 52, 18, 255), stroke=(255, 238, 175, 230), sw=2, glow=(255, 230, 120, 120), angle=-10.0, max_size=34),
    "GUI/MainMenu/SelectorScreenDiyButton.png": dict(mode="diy_arrow", en="", vi="", fill=(235, 248, 255, 255), stroke=(32, 52, 130, 255), sw=4, angle=-11.5, max_size=36),
    "GUI/MainMenu/SelectorScreenDiyButtonPress.png": dict(mode="diy_arrow", en="", vi="", fill=(255, 255, 255, 255), stroke=(28, 60, 175, 255), sw=4, angle=-11.5, max_size=36),
    "GUI/MainMenu/SelectorScreenDiyButtonText.png": dict(mode="blank", box=(0.14, 0.22, 0.86, 0.72), en="CUSTOM", vi="TỰ TẠO", fill=(255, 255, 255, 255), stroke=(35, 65, 185, 255), sw=4, glow=(120, 190, 255, 160), angle=-11.5, max_size=36),

    "GUI/MainMenu/SelectorScreenHelp1.png": dict(mode="blank", en="HELP", vi="TRỢ GIÚP", fill=(110, 118, 128, 255), stroke=(26, 30, 36, 255), sw=3, max_size=36),
    "GUI/MainMenu/SelectorScreenHelp2.png": dict(mode="blank", en="HELP", vi="TRỢ GIÚP", fill=(72, 245, 72, 255), stroke=(16, 62, 16, 255), sw=3, glow=(60, 255, 60, 150), max_size=36),
    "GUI/MainMenu/SelectorScreenOptions1.png": dict(mode="blank", en="OPTIONS", vi="CÀI ĐẶT", fill=(110, 118, 128, 255), stroke=(26, 30, 36, 255), sw=3, max_size=34),
    "GUI/MainMenu/SelectorScreenOptions2.png": dict(mode="blank", en="OPTIONS", vi="CÀI ĐẶT", fill=(72, 245, 72, 255), stroke=(16, 62, 16, 255), sw=3, glow=(60, 255, 60, 150), max_size=34),
    "GUI/MainMenu/SelectorScreenQuit1.png": dict(mode="blank", en="QUIT", vi="THOÁT", fill=(110, 118, 128, 255), stroke=(26, 30, 36, 255), sw=3, max_size=36),
    "GUI/MainMenu/SelectorScreenQuit2.png": dict(mode="blank", en="QUIT", vi="THOÁT", fill=(72, 245, 72, 255), stroke=(16, 62, 16, 255), sw=3, glow=(60, 255, 60, 150), max_size=36),

    "GUI/MainMenu/SelectorScreenStore.png": dict(mode="patch", box=(0.45, 0.12, 0.90, 0.56), pmode="avg", en="SHOP", vi="TIỆM", fill=(45, 36, 24, 255), stroke=(255, 250, 232, 180), sw=1, angle=-6.0, max_size=32),
    "GUI/MainMenu/SelectorScreenStoreHighlight.png": dict(mode="patch", box=(0.45, 0.12, 0.90, 0.56), pmode="avg", en="SHOP", vi="TIỆM", fill=(32, 120, 32, 255), stroke=(255, 255, 220, 220), sw=2, glow=(120, 255, 100, 140), angle=-6.0, max_size=32),

    "GUI/MainMenu/SelectorScreenWoodSign1.png": dict(mode="patch", box=(0.10, 0.45, 0.90, 0.63), pmode="avg", en="WELCOME BACK!", vi="CHÀO MỪNG TRỞ LẠI!", fill=(120, 232, 72, 255), stroke=(32, 52, 16, 255), sw=2, max_size=21),
    "GUI/MainMenu/SelectorScreenWoodSign2.png": dict(mode="patch", box=(0.03, 0.14, 0.97, 0.78), pmode="avg", en="NOT YOU? TAP TO SWITCH PROFILE!", vi="KHÔNG PHẢI BẠN? CHẠM ĐỔI HỒ SƠ!", fill=(238, 212, 168, 255), stroke=(58, 34, 14, 255), sw=2, max_size=22),
    "GUI/MainMenu/SelectorScreenWoodSign2Press.png": dict(mode="patch", box=(0.03, 0.14, 0.97, 0.78), pmode="avg", en="NOT YOU? TAP TO SWITCH PROFILE!", vi="KHÔNG PHẢI BẠN? CHẠM ĐỔI HỒ SƠ!", fill=(110, 248, 92, 255), stroke=(28, 62, 14, 255), sw=2, glow=(80, 255, 60, 120), max_size=22),
    "GUI/MainMenu/SelectorScreenWoodSign3.png": dict(mode="patch", box=(0.05, 0.04, 0.95, 0.88), pmode="avg", en="CREDITS:\nSubmarine Weiwei Team\nEN/VI Mobile: Heagon", vi="TÁC GIẢ:\nNhóm Submarine Weiwei\nViệt/Anh Mobile: Heagon", fill=(255, 224, 92, 255), stroke=(54, 30, 10, 255), sw=2, angle=-6.0, max_size=20),
    "GUI/MainMenu/SelectorScreenWoodSign5.png": dict(mode="patch", box=(0.20, 0.18, 0.88, 0.74), pmode="avg", en="DAILY", vi="HÀNG NGÀY", fill=(255, 240, 212, 255), stroke=(62, 34, 12, 255), sw=3, angle=3.0, max_size=34),
    "GUI/MainMenu/SelectorScreenWoodSign5Press.png": dict(mode="patch", box=(0.20, 0.18, 0.88, 0.74), pmode="avg", en="DAILY", vi="HÀNG NGÀY", fill=(118, 252, 92, 255), stroke=(26, 58, 14, 255), sw=3, glow=(90, 255, 70, 120), angle=3.0, max_size=34),

    "GUI/MainMenu/StarsExchangeButton.png": dict(mode="patch", box=(0.20, 0.08, 0.98, 0.92), pmode="clear", en="STAR SHOP", vi="ĐỔI SAO", fill=(242, 246, 252, 255), stroke=(20, 22, 28, 255), sw=4, angle=5.0, max_size=40),
    "GUI/MainMenu/StarsExchangeButtonLight.png": dict(mode="patch", box=(0.20, 0.08, 0.98, 0.92), pmode="clear", en="STAR SHOP", vi="ĐỔI SAO", fill=(255, 245, 130, 255), stroke=(78, 48, 8, 255), sw=4, glow=(255, 230, 60, 170), angle=5.0, max_size=40),

    # === ZEN GARDEN WATERING CAN, OPTIONS HEADER, FLAG METER ===
    "GUI/ZenGarden/MenuGarden.png": dict(mode="patch", box=(0.27, 0.43, 0.65, 0.76), pmode="horizontal", en="ZEN\nGARDEN", vi="VƯỜN\nTHIỀN", fill=(255, 248, 195, 255), stroke=(12, 52, 36, 255), sw=3, max_size=22),
    "GUI/ZenGarden/MenuGardenHover.png": dict(mode="patch", box=(0.27, 0.43, 0.65, 0.76), pmode="horizontal", en="ZEN\nGARDEN", vi="VƯỜN\nTHIỀN", fill=(255, 255, 160, 255), stroke=(10, 68, 36, 255), sw=3, glow=(140, 255, 160, 150), max_size=22),
    "GUI/General/DialogBox/DialogMenu.png": dict(mode="patch", box=(0.15, 0.11, 0.85, 0.21), pmode="avg", en="GAME MENU", vi="MENU GAME", fill=(78, 80, 96, 255), stroke=(188, 190, 206, 210), sw=2, shadow=(38, 38, 48, 200), max_size=34),
    "GUI/General/FlagMeter/FlagMeterLevelProgress.png": dict(mode="blank", box=(0.02, 0.00, 0.98, 1.00), en="PROGRESS", vi="TIẾN ĐỘ", fill=(255, 245, 210, 255), stroke=(20, 16, 12, 255), sw=1, max_size=11),

    # === SHOP UI ===
    "GUI/Shop/Newbottom_bag.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="MY BAG", vi="TÚI ĐỒ", fill=(248, 248, 248, 255), stroke=(24, 24, 28, 255), sw=4, max_size=34),
    "GUI/Shop/Newbottom_bag_press.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="MY BAG", vi="TÚI ĐỒ", fill=(130, 255, 95, 255), stroke=(18, 46, 14, 255), sw=4, max_size=34),
    "GUI/Shop/Newbottom_plants.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="TRIALS", vi="THỬ CÂY", fill=(248, 248, 248, 255), stroke=(24, 24, 28, 255), sw=4, max_size=34),
    "GUI/Shop/Newbottom_plants_press.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="TRIALS", vi="THỬ CÂY", fill=(130, 255, 95, 255), stroke=(18, 46, 14, 255), sw=4, max_size=34),
    "GUI/Shop/Newbottom_shop.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="SHOP", vi="CỬA HÀNG", fill=(248, 248, 248, 255), stroke=(24, 24, 28, 255), sw=4, max_size=34),
    "GUI/Shop/Newbottom_shop_press.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="SHOP", vi="CỬA HÀNG", fill=(130, 255, 95, 255), stroke=(18, 46, 14, 255), sw=4, max_size=34),
    "GUI/Shop/Newbottom_star.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="STAR SHOP", vi="ĐỔI SAO", fill=(248, 248, 248, 255), stroke=(24, 24, 28, 255), sw=4, max_size=32),
    "GUI/Shop/Newbottom_star_press.png": dict(mode="patch", box=(0.44, 0.34, 0.98, 0.86), pmode="vertical", en="STAR SHOP", vi="ĐỔI SAO", fill=(130, 255, 95, 255), stroke=(18, 46, 14, 255), sw=4, max_size=32),

    "GUI/Shop/Shop_Sort0.png": dict(mode="patch", box=(0.14, 0.24, 0.86, 0.76), pmode="vertical", en="FILTER", vi="BỘ LỌC", fill=(252, 232, 180, 255), stroke=(66, 38, 14, 255), sw=3, max_size=38),
    "GUI/Shop/Shop_Sort0_select.png": dict(mode="patch", box=(0.14, 0.24, 0.86, 0.76), pmode="vertical", en="FILTER", vi="BỘ LỌC", fill=(255, 248, 160, 255), stroke=(78, 42, 12, 255), sw=3, glow=(255, 220, 80, 120), max_size=38),
    "GUI/Shop/Shop_Sort1.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="ALL", vi="TẤT CẢ", fill=(252, 232, 180, 255), stroke=(66, 38, 14, 255), sw=3, max_size=30),
    "GUI/Shop/Shop_Sort1_select.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="ALL", vi="TẤT CẢ", fill=(255, 252, 160, 255), stroke=(78, 42, 12, 255), sw=3, glow=(255, 230, 90, 130), max_size=30),
    "GUI/Shop/Shop_Sort2.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="ITEMS", vi="VẬT PHẨM", fill=(252, 232, 180, 255), stroke=(66, 38, 14, 255), sw=3, max_size=28),
    "GUI/Shop/Shop_Sort2_select.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="ITEMS", vi="VẬT PHẨM", fill=(255, 252, 160, 255), stroke=(78, 42, 12, 255), sw=3, glow=(255, 230, 90, 130), max_size=28),
    "GUI/Shop/Shop_Sort3.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="PLANTS", vi="CÂY", fill=(252, 232, 180, 255), stroke=(66, 38, 14, 255), sw=3, max_size=28),
    "GUI/Shop/Shop_Sort3_select.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="PLANTS", vi="CÂY", fill=(255, 252, 160, 255), stroke=(78, 42, 12, 255), sw=3, glow=(255, 230, 90, 130), max_size=28),
    "GUI/Shop/Shop_Sort4.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="SKINS", vi="TRANG PHỤC", fill=(252, 232, 180, 255), stroke=(66, 38, 14, 255), sw=3, max_size=26),
    "GUI/Shop/Shop_Sort4_select.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="SKINS", vi="TRANG PHỤC", fill=(255, 252, 160, 255), stroke=(78, 42, 12, 255), sw=3, glow=(255, 230, 90, 130), max_size=26),
    "GUI/Shop/Shop_Sort5.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="GARDEN", vi="VƯỜN", fill=(252, 232, 180, 255), stroke=(66, 38, 14, 255), sw=3, max_size=28),
    "GUI/Shop/Shop_Sort5_select.png": dict(mode="patch", box=(0.44, 0.30, 0.84, 0.72), pmode="vertical", en="GARDEN", vi="VƯỜN", fill=(255, 252, 160, 255), stroke=(78, 42, 12, 255), sw=3, glow=(255, 230, 90, 130), max_size=28),

    "GUI/Shop/StoreNextButton.png": dict(mode="patch", box=(0.24, 0.14, 0.76, 0.44), pmode="avg", en="NEXT", vi="TIẾP", fill=(255, 240, 240, 255), stroke=(92, 12, 12, 255), sw=2, max_size=24),
    "GUI/Shop/StoreNextButtonHighlight.png": dict(mode="patch", box=(0.24, 0.14, 0.76, 0.44), pmode="avg", en="NEXT", vi="TIẾP", fill=(255, 255, 210, 255), stroke=(120, 16, 16, 255), sw=2, glow=(255, 210, 150, 130), max_size=24),
    "GUI/Shop/StorePrevButton.png": dict(mode="patch", box=(0.24, 0.14, 0.76, 0.44), pmode="avg", en="PREV", vi="TRƯỚC", fill=(255, 240, 240, 255), stroke=(92, 12, 12, 255), sw=2, max_size=24),
    "GUI/Shop/StorePrevButtonHighlight.png": dict(mode="patch", box=(0.24, 0.14, 0.76, 0.44), pmode="avg", en="PREV", vi="TRƯỚC", fill=(255, 255, 210, 255), stroke=(120, 16, 16, 255), sw=2, glow=(255, 210, 150, 130), max_size=24),
    "GUI/Shop/StoreSign.png": dict(mode="patch", box=(0.14, 0.14, 0.86, 0.84), pmode="avg", en="CRAZY HYBRID\nTWIDDYDINKIES", vi="TIỆM TẠP HÓA\nLAI TẠO", fill=(255, 240, 175, 255), stroke=(64, 34, 12, 255), sw=3, max_size=30),

    # === TRY LEVEL ===
    "GUI/TryLevel/ShopLevel_Almanac.png": dict(mode="patch", box=(0.26, 0.24, 0.68, 0.68), pmode="avg", en="ALMANAC", vi="SỔ TAY", fill=(86, 46, 16, 255), stroke=(238, 212, 154, 200), sw=2, angle=-10.0, max_size=32),
    "GUI/TryLevel/ShopLevel_Almanac_press.png": dict(mode="patch", box=(0.26, 0.24, 0.68, 0.68), pmode="avg", en="ALMANAC", vi="SỔ TAY", fill=(96, 52, 18, 255), stroke=(255, 238, 175, 230), sw=2, glow=(255, 230, 120, 120), angle=-10.0, max_size=32),
    "GUI/TryLevel/TryLevelTagTitlePlantstry.png": dict(mode="patch", box=(0.20, 0.14, 0.80, 0.84), pmode="vertical", en="PLANT TRIALS", vi="THỬ NGHIỆM CÂY", fill=(255, 252, 235, 255), stroke=(96, 48, 8, 255), sw=4, max_size=46),
    "GUI/TryLevel/TryLevelTagPurple.png": dict(mode="patch", box=(0.12, 0.42, 0.88, 0.88), pmode="horizontal", en="P\nU\nR", vi="T\nÍ\nM", fill=(255, 245, 255, 255), stroke=(72, 18, 96, 255), sw=3, max_size=26),
    "GUI/TryLevel/TryLevelTagPurpleUnselected.png": dict(mode="patch", box=(0.12, 0.42, 0.88, 0.88), pmode="horizontal", en="P\nU\nR", vi="T\nÍ\nM", fill=(235, 235, 235, 255), stroke=(42, 42, 46, 255), sw=3, max_size=26),
    "GUI/TryLevel/TryLevelTagRainbow.png": dict(mode="patch", box=(0.12, 0.42, 0.88, 0.88), pmode="horizontal", en="R\nG\nB", vi="S\nẮ\nC", fill=(255, 255, 240, 255), stroke=(45, 24, 88, 255), sw=3, max_size=26),
    "GUI/TryLevel/TryLevelTagRainbowUnselected.png": dict(mode="patch", box=(0.12, 0.42, 0.88, 0.88), pmode="horizontal", en="R\nG\nB", vi="S\nẮ\nC", fill=(235, 235, 235, 255), stroke=(42, 42, 46, 255), sw=3, max_size=26),
    "GUI/TryLevel/TryLevelTagStar.png": dict(mode="patch", box=(0.12, 0.42, 0.88, 0.88), pmode="horizontal", en="S\nT\nR", vi="S\nA\nO", fill=(255, 250, 215, 255), stroke=(96, 56, 8, 255), sw=3, max_size=26),
    "GUI/TryLevel/TryLevelTagStarUnselected.png": dict(mode="patch", box=(0.12, 0.42, 0.88, 0.88), pmode="horizontal", en="S\nT\nR", vi="S\nA\nO", fill=(235, 235, 235, 255), stroke=(42, 42, 46, 255), sw=3, max_size=26),

    # === ONLINE LEVEL EXCHANGE & STAR EXCHANGE ===
    "GUI/OnlineLevelExchange/OnlineLevelExchangeButtonExchange.png": dict(mode="patch", box=(0.36, 0.20, 0.90, 0.80), pmode="vertical", en="CLAIM", vi="ĐỔI QUÀ", fill=(38, 24, 12, 255), stroke=(255, 224, 152, 180), sw=2, max_size=36),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeCrystalExchangeDisable.png": dict(mode="patch", box=(0.14, 0.20, 0.86, 0.80), pmode="vertical", en="CLAIMED", vi="ĐÃ ĐỔI", fill=(42, 44, 48, 255), stroke=(210, 212, 218, 160), sw=2, max_size=36),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeEnter.png": dict(mode="patch", box=(0.34, 0.22, 0.98, 0.82), pmode="clear", en="REWARDS", vi="ĐỔI QUÀ", fill=(255, 255, 255, 255), stroke=(18, 24, 30, 255), sw=5, max_size=44),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeEnterHover.png": dict(mode="patch", box=(0.34, 0.22, 0.98, 0.82), pmode="clear", en="REWARDS", vi="ĐỔI QUÀ", fill=(110, 255, 110, 255), stroke=(14, 62, 18, 255), sw=5, glow=(80, 255, 80, 150), max_size=44),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeRead.png": dict(mode="patch", box=(0.24, 0.14, 0.76, 0.66), pmode="clear", en="INFO", vi="MÔ TẢ", fill=(255, 255, 255, 255), stroke=(18, 22, 28, 255), sw=5, max_size=44),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeReadHover.png": dict(mode="patch", box=(0.24, 0.14, 0.76, 0.66), pmode="clear", en="INFO", vi="MÔ TẢ", fill=(110, 255, 110, 255), stroke=(14, 62, 18, 255), sw=5, glow=(80, 255, 80, 150), max_size=44),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeSelectCustom.png": dict(mode="patch", box=(0.40, 0.12, 0.98, 0.88), pmode="clear", en="SKINS", vi="TRANG\nPHỤC", fill=(255, 255, 255, 255), stroke=(18, 24, 34, 255), sw=5, max_size=40),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeSelectPlant.png": dict(mode="patch", box=(0.40, 0.12, 0.98, 0.88), pmode="clear", en="PLANTS", vi="CÂY\nTRỒNG", fill=(255, 255, 255, 255), stroke=(18, 24, 34, 255), sw=5, max_size=40),
    "GUI/OnlineLevelExchange/OnlineLevelExchangeTitle.png": dict(mode="patch", box=(0.18, 0.14, 0.82, 0.84), pmode="vertical", en="CRYSTAL SHOP", vi="ĐỔI PHA LÊ", fill=(255, 252, 235, 255), stroke=(96, 48, 8, 255), sw=4, max_size=46),
    "GUI/StarExchange/StarExchangeTitle.png": dict(mode="patch", box=(0.18, 0.14, 0.82, 0.84), pmode="vertical", en="STAR EXCHANGE", vi="ĐỔI SAO THƯỞNG", fill=(255, 252, 235, 255), stroke=(96, 48, 8, 255), sw=4, max_size=46),

    # === CUSTOM LEVELS / LEVEL EDITOR / ARENA / SANDBOX / MOD LEVELS ===
    "GUI/LevelEditor/DiySelect_1.png": dict(mode="diy_plaque", plaque="wood", en="MY LEVELS", vi="MÀN CỦA TÔI", fill=(108, 250, 96, 255), stroke=(14, 38, 10, 255), sw=3, max_size=30),
    "GUI/LevelEditor/DiySelect_1_highlight.png": dict(mode="diy_plaque", plaque="wood_hi", en="MY LEVELS", vi="MÀN CỦA TÔI", fill=(175, 255, 138, 255), stroke=(16, 52, 12, 255), sw=3, glow=(120, 255, 95, 140), max_size=30),
    "GUI/LevelEditor/DiySelect_2.png": dict(mode="diy_plaque", plaque="wood", en="ONLINE LEVELS", vi="MÀN TRỰC TUYẾN", fill=(108, 250, 96, 255), stroke=(14, 38, 10, 255), sw=3, max_size=26),
    "GUI/LevelEditor/DiySelect_2_highlight.png": dict(mode="diy_plaque", plaque="wood_hi", en="ONLINE LEVELS", vi="MÀN TRỰC TUYẾN", fill=(175, 255, 138, 255), stroke=(16, 52, 12, 255), sw=3, glow=(120, 255, 95, 140), max_size=26),
    "GUI/LevelEditor/DiySelect_3.png": dict(mode="diy_plaque", plaque="wood", en="CREATE LEVEL", vi="TẠO MÀN MỚI", fill=(108, 250, 96, 255), stroke=(14, 38, 10, 255), sw=3, max_size=28),
    "GUI/LevelEditor/DiySelect_3_highlight.png": dict(mode="diy_plaque", plaque="wood_hi", en="CREATE LEVEL", vi="TẠO MÀN MỚI", fill=(175, 255, 138, 255), stroke=(16, 52, 12, 255), sw=3, glow=(120, 255, 95, 140), max_size=28),
    "GUI/LevelEditor/DiySelect_4.png": dict(mode="diy_plaque", plaque="wood", en="LOAD LEVEL", vi="MỞ MÀN CHƠI", fill=(108, 250, 96, 255), stroke=(14, 38, 10, 255), sw=3, max_size=28),
    "GUI/LevelEditor/DiySelect_4_highlight.png": dict(mode="diy_plaque", plaque="wood_hi", en="LOAD LEVEL", vi="MỞ MÀN CHƠI", fill=(175, 255, 138, 255), stroke=(16, 52, 12, 255), sw=3, glow=(120, 255, 95, 140), max_size=28),
    "GUI/LevelEditor/DiySelect_5.png": dict(mode="diy_plaque", plaque="stone", en="ARENA", vi="ĐẤU TRƯỜNG", fill=(108, 250, 96, 255), stroke=(14, 38, 10, 255), sw=4, max_size=40),
    "GUI/LevelEditor/DiySelect_5_highlight.png": dict(mode="diy_plaque", plaque="stone_hi", en="ARENA", vi="ĐẤU TRƯỜNG", fill=(175, 255, 138, 255), stroke=(16, 52, 12, 255), sw=4, glow=(120, 255, 95, 140), max_size=40),
    "GUI/LevelEditor/DiySelect_6.png": dict(mode="diy_plaque", plaque="stone", en="WIN QUIZ", vi="DỰ ĐOÁN THẮNG", fill=(118, 228, 255, 255), stroke=(12, 32, 58, 255), sw=4, max_size=34),
    "GUI/LevelEditor/DiySelect_6_highlight.png": dict(mode="diy_plaque", plaque="stone_cyan_hi", en="WIN QUIZ", vi="DỰ ĐOÁN THẮNG", fill=(182, 244, 255, 255), stroke=(16, 44, 78, 255), sw=4, glow=(110, 215, 255, 150), max_size=34),
    "GUI/LevelEditor/DiySelect_GameplayManual.png": dict(mode="manual_icon", hi=False, en="PLAY GUIDE", vi="HƯỚNG DẪN", fill=(32, 38, 52, 255), stroke=(242, 244, 248, 230), sw=2, angle=-6.5, max_size=24),
    "GUI/LevelEditor/DiySelect_GameplayManual_highlight.png": dict(mode="manual_icon", hi=True, en="PLAY GUIDE", vi="HƯỚNG DẪN", fill=(20, 72, 148, 255), stroke=(255, 255, 235, 240), sw=2, glow=(120, 200, 255, 130), angle=-6.5, max_size=24),
    "GUI/LevelEditor/ModLevelsEntry.png": dict(mode="diy_plaque", plaque="stone", en="MOD LEVELS", vi="MÀN CHƠI MOD", fill=(108, 250, 96, 255), stroke=(14, 38, 10, 255), sw=5, max_size=54),
    "GUI/LevelEditor/ModLevelsEntry_highlight.png": dict(mode="diy_plaque", plaque="stone_hi", en="MOD LEVELS", vi="MÀN CHƠI MOD", fill=(175, 255, 138, 255), stroke=(16, 52, 12, 255), sw=5, glow=(120, 255, 95, 140), max_size=54),
    "GUI/LevelEditor/SandboxEntry.png": dict(mode="diy_plaque", plaque="stone", en="SANDBOX", vi="ĐẤU SANDBOX", fill=(134, 248, 214, 255), stroke=(12, 40, 32, 255), sw=4, max_size=36),
    "GUI/LevelEditor/SandboxEntry_highlight.png": dict(mode="diy_plaque", plaque="stone_hi", en="SANDBOX", vi="ĐẤU SANDBOX", fill=(188, 255, 238, 255), stroke=(16, 54, 42, 255), sw=4, glow=(110, 255, 210, 140), max_size=36),
    "GUI/LevelEditor/SurvivalIcon.png": dict(mode="blank", box=(0.04, 0.08, 0.96, 0.92), en="SURVIVAL", vi="SINH TỒN", fill=(128, 245, 68, 255), stroke=(18, 52, 12, 255), sw=4, max_size=46),
    "GUI/LevelEditor/SurvivalEndlessIcon.png": dict(mode="blank", box=(0.04, 0.08, 0.96, 0.92), en="ENDLESS", vi="VÔ TẬN", fill=(255, 58, 42, 255), stroke=(78, 10, 8, 255), sw=4, max_size=48),
    "GUI/LevelEditor/Award/ArenaReward005.png": dict(mode="grand_badge", en="GRAND\nPRIZE", vi="GIẢI\nĐẶC BIỆT", fill=(255, 242, 155, 255), stroke=(92, 12, 6, 255), sw=4, glow=(255, 180, 40, 130), angle=-8.0, max_size=34),

    # === ALL 23 CHAPTER COVERS + 11 LOCKED VARIANTS (LevelChoose + StarExchange!) ===
    # Adventure (10 chapters + 9 locked)
    "GUI/TowerDefense/Level/Chapter1/Chapter1.png": dict(mode="chapter_banner", bg=(18, 48, 22, 236), rim=(132, 238, 72, 255), en="FRONT YARD", vi="SÂN TRƯỚC KHẨN CẤP", fill=(224, 255, 175, 255), stroke=(14, 42, 12, 255)),
    "GUI/TowerDefense/Level/Chapter2/Chapter2.png": dict(mode="chapter_banner", bg=(24, 22, 52, 238), rim=(245, 206, 92, 255), en="NIGHTFALL", vi="MÀN ĐÊM BUÔNG XUỐNG", fill=(255, 238, 165, 255), stroke=(26, 18, 48, 255)),
    "GUI/TowerDefense/Level/Chapter2/Chapter2Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="NIGHTFALL", vi="MÀN ĐÊM BUÔNG XUỐNG", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter3/Chapter3.png": dict(mode="chapter_banner", bg=(12, 52, 74, 236), rim=(98, 232, 255, 255), en="POOL DEFENSE", vi="PHÒNG THỦ HỒ BƠI", fill=(220, 252, 255, 255), stroke=(10, 42, 66, 255)),
    "GUI/TowerDefense/Level/Chapter3/Chapter3Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="POOL DEFENSE", vi="PHÒNG THỦ HỒ BƠI", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter4/Chapter4.png": dict(mode="chapter_banner", bg=(20, 32, 62, 238), rim=(142, 186, 255, 255), en="THROUGH THE FOG", vi="XUYÊN QUA MÀN SƯƠNG", fill=(224, 238, 255, 255), stroke=(14, 24, 52, 255)),
    "GUI/TowerDefense/Level/Chapter4/Chapter4Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="THROUGH THE FOG", vi="XUYÊN QUA MÀN SƯƠNG", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter5/Chapter5.png": dict(mode="chapter_banner", bg=(68, 26, 16, 238), rim=(255, 194, 78, 255), en="ROOF BATTLE", vi="ĐẠI CHIẾN MÁI NHÀ", fill=(255, 242, 185, 255), stroke=(58, 18, 10, 255)),
    "GUI/TowerDefense/Level/Chapter5/Chapter5Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="ROOF BATTLE", vi="ĐẠI CHIẾN MÁI NHÀ", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter6/Chapter6.png": dict(mode="chapter_banner", bg=(22, 26, 56, 238), rim=(235, 212, 128, 255), en="MOONLIT SHOWDOWN", vi="QUYẾT CHIẾN ĐÊM TRĂNG", fill=(255, 245, 200, 255), stroke=(18, 22, 52, 255)),
    "GUI/TowerDefense/Level/Chapter6/Chapter6Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="MOONLIT SHOWDOWN", vi="QUYẾT CHIẾN ĐÊM TRĂNG", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter7/Chapter7.png": dict(mode="chapter_banner", bg=(52, 34, 14, 238), rim=(255, 216, 84, 255), en="GOLD & SILVER PORT", vi="CẢNG VÀNG BẠC", fill=(255, 238, 150, 255), stroke=(48, 26, 8, 255)),
    "GUI/TowerDefense/Level/Chapter7/Chapter7Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="GOLD & SILVER PORT", vi="CẢNG VÀNG BẠC", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter8/Chapter8.png": dict(mode="chapter_banner", bg=(38, 20, 56, 238), rim=(196, 134, 255, 255), en="GHOST VILLAGE", vi="LÀNG MA ÁM", fill=(240, 216, 255, 255), stroke=(32, 12, 48, 255)),
    "GUI/TowerDefense/Level/Chapter8/Chapter8Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="GHOST VILLAGE", vi="LÀNG MA ÁM", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter9/Chapter9.png": dict(mode="chapter_banner", bg=(14, 36, 40, 238), rim=(96, 246, 174, 255), en="SECRET LAB", vi="CĂN CỨ THÍ NGHIỆM", fill=(196, 255, 226, 255), stroke=(10, 34, 32, 255)),
    "GUI/TowerDefense/Level/Chapter9/Chapter9Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="SECRET LAB", vi="CĂN CỨ THÍ NGHIỆM", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/Chapter10/Chapter10.png": dict(mode="chapter_banner", bg=(48, 18, 62, 238), rim=(246, 146, 255, 255), en="MAGIC GARDEN", vi="KHU VƯỜN PHÉP THUẬT", fill=(255, 224, 255, 255), stroke=(42, 12, 54, 255)),
    "GUI/TowerDefense/Level/Chapter10/Chapter10Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="MAGIC GARDEN", vi="KHU VƯỜN PHÉP THUẬT", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    # Challenge (2)
    "GUI/TowerDefense/Level/Challenge/Gold/ChapterGold.png": dict(mode="chapter_banner", bg=(64, 42, 10, 240), rim=(255, 218, 72, 255), en="SUPREME GOLD", vi="THẺ VÀNG TỐI THƯỢNG", fill=(255, 244, 156, 255), stroke=(62, 34, 6, 255)),
    "GUI/TowerDefense/Level/Challenge/Diamond/ChapterDiamond.png": dict(mode="chapter_banner", bg=(14, 36, 68, 240), rim=(112, 236, 255, 255), en="DIAMOND CARDS", vi="THẺ KIM CƯƠNG", fill=(216, 250, 255, 255), stroke=(12, 32, 64, 255)),
    # Survival (2)
    "GUI/TowerDefense/Level/Survival/Classic/SurvivalClassic.png": dict(mode="chapter_banner", bg=(22, 46, 28, 238), rim=(134, 245, 92, 255), en="CLASSIC SURVIVAL", vi="SINH TỒN CỔ ĐIỂN", fill=(235, 255, 190, 255), stroke=(14, 42, 18, 255)),
    "GUI/TowerDefense/Level/Survival/Entertainment/SurvivalEntertainment.png": dict(mode="chapter_banner", bg=(18, 42, 66, 238), rim=(128, 226, 255, 255), en="FUN SURVIVAL", vi="SINH TỒN GIẢI TRÍ", fill=(228, 252, 255, 255), stroke=(14, 32, 58, 255)),
    # Puzzle & MiniGames (4 — 3 of these also power StarExchange!)
    "GUI/TowerDefense/Level/Vase/ChapterVase.png": dict(mode="chapter_banner", box=(0.24, 0.03, 0.91, 0.285), bg=(62, 24, 14, 252), rim=(255, 186, 86, 255), en="VASEBREAKER", vi="ĐẬP BÌNH", fill=(255, 236, 178, 255), stroke=(52, 16, 8, 255)),
    "GUI/TowerDefense/Level/IZM/ChapterIZM.png": dict(mode="chapter_banner", box=(0.34, 0.54, 0.91, 0.82), bg=(46, 22, 56, 252), rim=(230, 152, 255, 255), en="I, ZOMBIE", vi="TÔI LÀ ZOMBIE", fill=(252, 232, 255, 255), stroke=(38, 12, 48, 255)),
    "GUI/TowerDefense/Level/MiniGames/ChapterMiniGames.png": dict(mode="chapter_banner", bg=(16, 48, 36, 242), rim=(118, 246, 182, 255), en="CLASSIC MINIGAMES", vi="MINI GAME CỔ ĐIỂN", fill=(226, 255, 236, 255), stroke=(10, 40, 28, 255)),
    "GUI/TowerDefense/Level/Shooting/ChapterShooting.png": dict(mode="chapter_banner", bg=(14, 48, 18, 240), rim=(142, 255, 86, 255), en="SHOOTING MODE", vi="CHẾ ĐỘ BẮN SÚNG", fill=(226, 255, 182, 255), stroke=(12, 42, 12, 255)),
    # IZM2 (4 + 3 locked)
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter1.png": dict(mode="chapter_banner", bg=(56, 30, 18, 238), rim=(255, 206, 112, 255), en="FRONT YARD TRIAL", vi="THỬ THÁCH SÂN TRƯỚC", fill=(255, 240, 188, 255), stroke=(48, 22, 12, 255)),
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter2.png": dict(mode="chapter_banner", bg=(30, 26, 52, 238), rim=(188, 176, 255, 255), en="ZOMBIE GRAVEYARD", vi="NGHĨA ĐỊA ZOMBIE", fill=(236, 232, 255, 255), stroke=(22, 18, 44, 255)),
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter2Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="ZOMBIE GRAVEYARD", vi="NGHĨA ĐỊA ZOMBIE", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter3.png": dict(mode="chapter_banner", bg=(14, 48, 72, 238), rim=(112, 228, 255, 255), en="POOL BREAKOUT", vi="ĐỘT PHÁ HỒ BƠI", fill=(224, 250, 255, 255), stroke=(12, 38, 60, 255)),
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter3Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="POOL BREAKOUT", vi="ĐỘT PHÁ HỒ BƠI", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter4.png": dict(mode="chapter_banner", bg=(18, 26, 62, 238), rim=(142, 184, 255, 255), en="NIGHT POOL RAID", vi="TẬP KÍCH HỒ ĐÊM", fill=(228, 240, 255, 255), stroke=(14, 20, 52, 255)),
    "GUI/TowerDefense/Level/IZM2/IZM2Chapter4Lock.png": dict(mode="chapter_banner", bg=(22, 24, 34, 240), rim=(140, 150, 168, 255), en="NIGHT POOL RAID", vi="TẬP KÍCH HỒ ĐÊM", fill=(210, 218, 228, 255), stroke=(18, 20, 28, 255)),
    # HybridPark (1)
    "GUI/TowerDefense/Level/HybridPark/HybridParkChapter1.png": dict(mode="chapter_banner", bg=(48, 38, 16, 238), rim=(245, 214, 96, 255), en="CLASSIC HYBRID", vi="LAI TẠO CỔ ĐIỂN", fill=(255, 244, 178, 255), stroke=(46, 32, 10, 255)),
}


def render_one(rel_path: str, spec: dict, lang: str) -> Image.Image:
    orig = load_source_image(rel_path)
    w, h = orig.size
    text = spec[lang]
    if spec["mode"] == "blank":
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        bx = spec.get("box", (0.04, 0.06, 0.96, 0.94))
        box = (int(w * bx[0]), int(h * bx[1]), int(w * bx[2]), int(h * bx[3]))
    elif spec["mode"] == "diy_arrow":
        # Clean polygon fill inside the neon arrow interior so red/blue frame & bulbs stay 100% untouched!
        im = orig.copy()
        d = ImageDraw.Draw(im)
        poly = [
            (int(w * 0.12), int(h * 0.28)),
            (int(w * 0.31), int(h * 0.15)),
            (int(w * 0.31), int(h * 0.21)),
            (int(w * 0.84), int(h * 0.29)),
            (int(w * 0.78), int(h * 0.62)),
            (int(w * 0.28), int(h * 0.49)),
            (int(w * 0.28), int(h * 0.56)),
        ]
        d.polygon(poly, fill=(196, 200, 210, 255))
        box = (int(w * 0.19), int(h * 0.24), int(w * 0.82), int(h * 0.56))
    elif spec["mode"] == "izm2":
        # Erase text above the zombie hand while preserving the round glowing purple crystal orb!
        im = orig.copy()
        px = im.load()
        cx, cy, r = w * 0.54, h * 0.35, w * 0.35
        for yy in range(0, int(h * 0.36)):
            for xx in range(w):
                dist = math.hypot(xx - cx, yy - cy)
                if dist > r:
                    px[xx, yy] = (0, 0, 0, 0)
                elif yy < int(h * 0.33):
                    # Blend clean glowing purple crystal orb fill where white/black Chinese strokes sat
                    t = min(1.0, dist / max(1.0, r))
                    rr = int(205 * (1 - t) + 108 * t)
                    gg = int(125 * (1 - t) + 52 * t)
                    bb = int(225 * (1 - t) + 152 * t)
                    px[xx, yy] = (rr, gg, bb, 255)
        box = (int(w * 0.04), int(h * 0.01), int(w * 0.96), int(h * 0.34))
    elif spec["mode"] == "diy_plaque":
        # Clean rounded nameplate covering the baked green Chinese label band with zero streaks
        im = orig.copy()
        plaque = spec.get("plaque", "stone")
        if plaque.startswith("wood"):
            px0, py0, px1, py1 = int(w * 0.015), int(h * 0.74), int(w * 0.985), int(h * 0.992)
            bg_col = (44, 24, 12, 246)
            rim_col = (196, 224, 92, 255) if plaque.endswith("_hi") else (164, 96, 36, 255)
            rad = max(8, h // 24)
            bw = max(2, w // 75)
            # Clear stray green-text pixels below/at edges first
            patch_region_from_border(im, (0, int(h * 0.76), w, h), mode="clear", blur=0)
            box = (int(w * 0.04), int(h * 0.755), int(w * 0.96), int(h * 0.975))
        else:
            px0, py0, px1, py1 = int(w * 0.06), int(h * 0.64), int(w * 0.95), int(h * 0.92)
            bg_col = (24, 28, 40, 246)
            if plaque == "stone_cyan_hi":
                rim_col = (120, 224, 255, 255)
            elif plaque.endswith("_hi"):
                rim_col = (138, 242, 120, 255)
            else:
                rim_col = (118, 130, 152, 255)
            rad = max(10, h // 22)
            bw = max(3, w // 90)
            # Erase any Chinese text overhang at bottom outside the plaque
            patch_region_from_border(im, (int(w * 0.16), int(h * 0.65), int(w * 0.96), int(h * 0.92)), mode="clear", blur=0)
            box = (int(w * 0.09), int(h * 0.66), int(w * 0.92), int(h * 0.90))
        d = ImageDraw.Draw(im)
        d.rounded_rectangle([px0, py0, px1, py1], radius=rad, fill=bg_col, outline=rim_col, width=bw)
    elif spec["mode"] == "manual_icon":
        # Cleanly erase the small Chinese header '玩法手册' at top of skewed notebook sheet while preserving alpha silhouette
        im = orig.copy()
        px = im.load()
        paper_col = (246, 246, 240) if spec.get("hi") else (234, 236, 232)
        for yy in range(0, int(h * 0.34)):
            for xx in range(int(w * 0.25), int(w * 0.84)):
                r, g, b, a = px[xx, yy]
                # Replace dark Chinese ink strokes inside the top paper area (keep paper edge & sky untouched)
                if a > 120 and (r < 195 or g < 195 or b < 195):
                    px[xx, yy] = (paper_col[0], paper_col[1], paper_col[2], a)
        box = (int(w * 0.20), int(h * 0.14), int(w * 0.82), int(h * 0.60))
    elif spec["mode"] == "grand_badge":
        # Erase original top-left Chinese red badge cleanly & stamp a gold-trimmed crimson medallion badge
        im = orig.copy()
        patch_region_from_border(im, (0, 0, int(w * 0.51), int(h * 0.57)), mode="clear", blur=0)
        d = ImageDraw.Draw(im)
        bx0, by0, bx1, by1 = int(w * 0.02), int(h * 0.04), int(w * 0.53), int(h * 0.56)
        d.rounded_rectangle([bx0 - 2, by0 - 2, bx1 + 2, by1 + 2], radius=22, fill=(38, 10, 6, 235))
        d.rounded_rectangle([bx0, by0, bx1, by1], radius=20, fill=(182, 22, 16, 250), outline=(255, 218, 72, 255), width=4)
        box = (int(w * 0.04), int(h * 0.07), int(w * 0.51), int(h * 0.53))
    elif spec["mode"] == "chapter_banner":
        # Sleek color-themed rounded PvZ chapter ribbon cleanly covering baked Chinese title strip
        im = orig.copy()
        bx = spec.get("box", (0.24, 0.03, 0.905, 0.27))
        px0, py0, px1, py1 = int(w * bx[0]), int(h * bx[1]), int(w * bx[2]), int(h * bx[3])
        rad = max(12, int(h * 0.045))
        bw = max(3, int(w * 0.0075))
        bg_c = spec["bg"]
        bg_solid = (bg_c[0], bg_c[1], bg_c[2], max(252, bg_c[3]))
        ov_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        od = ImageDraw.Draw(ov_layer)
        # Soft drop shadow under ribbon
        od.rounded_rectangle([px0 + 3, py0 + 4, px1 + 3, py1 + 4], radius=rad, fill=(0, 0, 0, 165))
        od.rounded_rectangle([px0, py0, px1, py1], radius=rad, fill=bg_solid, outline=spec["rim"], width=bw)
        im = Image.alpha_composite(im, ov_layer)
        pad_x = max(10, int((px1 - px0) * 0.05))
        pad_y = max(6, int((py1 - py0) * 0.12))
        box = (px0 + pad_x, py0 + pad_y, px1 - pad_x, py1 - pad_y)
    else:
        im = orig.copy()
        bx = spec["box"]
        box = (int(w * bx[0]), int(h * bx[1]), int(w * bx[2]), int(h * bx[3]))
        patch_region_from_border(im, box, mode=spec.get("pmode", "vertical"), blur=2)

    if text:
        draw_styled_text(
            im, box, text,
            fill=spec.get("fill", (255, 255, 255, 255)),
            stroke_fill=spec.get("stroke", (20, 20, 20, 255)),
            stroke_w=spec.get("sw", 3),
            glow=spec.get("glow"),
            angle=spec.get("angle", 0.0),
            max_size=spec.get("max_size", 64),
        )
    return im


def main(out_overlay_dir: str):
    manifest = {}  # "res://Asset/Texture/..." -> "GUI/..." (relative webp key without lang prefix)
    out_base = os.path.join(out_overlay_dir, "assets", "Asset", "Translate", "textures")
    os.makedirs(os.path.join(out_base, "en"), exist_ok=True)
    os.makedirs(os.path.join(out_base, "vi"), exist_ok=True)

    # Special handcrafted textures
    logo_orig = Image.open(os.path.join(PREVIEW_SRC, "Loading", "Logo.png"))
    help_orig = Image.open(os.path.join(PREVIEW_SRC, "GUI", "Help", "HelpMobile.png"))
    paper_orig = Image.open(os.path.join(PREVIEW_SRC, "GUI", "OnlineLevelExchange", "OnlineLevelExchangeReadPaper.png"))
    manual_orig = Image.open(os.path.join(PREVIEW_SRC, "GUI", "LevelEditor", "GameplayManual.png"))

    rendered_samples = {"en": [], "vi": []}

    for lang in ("en", "vi"):
        # 1) Logo
        rel = "Loading/Logo.png"
        webp_rel = "Loading/Logo.webp"
        p = os.path.join(out_base, lang, webp_rel)
        os.makedirs(os.path.dirname(p), exist_ok=True)
        logo_im = build_logo(logo_orig.size, lang)
        logo_im.save(p, "WEBP", quality=92, method=4)
        manifest["res://Asset/Texture/" + rel] = webp_rel
        rendered_samples[lang].append(("Logo", logo_im))

        # 2) HelpMobile (also map HelpPC to same clean guide!)
        for hname in ("HelpMobile.png", "HelpPC.png"):
            rel = f"GUI/Help/{hname}"
            webp_rel = f"GUI/Help/{hname[:-4]}.webp"
            p = os.path.join(out_base, lang, webp_rel)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            him = build_help_mobile(help_orig, lang)
            him.save(p, "WEBP", quality=90, method=4)
            manifest["res://Asset/Texture/" + rel] = webp_rel
            if hname == "HelpMobile.png":
                rendered_samples[lang].append(("HelpMobile", him))

        # 3) OnlineLevelExchangeReadPaper & Arena GameplayManual
        rel = "GUI/OnlineLevelExchange/OnlineLevelExchangeReadPaper.png"
        webp_rel = "GUI/OnlineLevelExchange/OnlineLevelExchangeReadPaper.webp"
        p = os.path.join(out_base, lang, webp_rel)
        os.makedirs(os.path.dirname(p), exist_ok=True)
        pim = build_online_read_paper(paper_orig, lang)
        pim.save(p, "WEBP", quality=90, method=4)
        manifest["res://Asset/Texture/" + rel] = webp_rel

        rel = "GUI/LevelEditor/GameplayManual.png"
        webp_rel = "GUI/LevelEditor/GameplayManual.webp"
        p = os.path.join(out_base, lang, webp_rel)
        os.makedirs(os.path.dirname(p), exist_ok=True)
        mim = build_gameplay_manual(manual_orig, lang)
        mim.save(p, "WEBP", quality=90, method=4)
        manifest["res://Asset/Texture/" + rel] = webp_rel
        rendered_samples[lang].append(("GameplayManual", mim))

        # 4) All declarative SPECS
        chapter_samples = []
        for rel, spec in SPECS.items():
            try:
                im = render_one(rel, spec, lang)
            except FileNotFoundError:
                print("WARNING missing source texture:", rel)
                continue
            webp_rel = os.path.splitext(rel)[0] + ".webp"
            p = os.path.join(out_base, lang, webp_rel)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            q = 86 if spec["mode"] == "chapter_banner" else 92
            im.save(p, "WEBP", quality=q, method=4)
            manifest["res://Asset/Texture/" + rel] = webp_rel
            if spec["mode"] == "chapter_banner":
                chapter_samples.append((os.path.basename(rel), im))
            elif any(k in rel for k in ("LevelEditor/", "BattleWord/", "StoreSign", "TryLevelTagTitle", "BattleGame")):
                rendered_samples[lang].append((os.path.basename(rel), im))

        # Save chapter verification contact sheet for each language
        if chapter_samples:
            cols, tw, th = 4, 280, 190
            rows = (len(chapter_samples) + cols - 1) // cols
            csheet = Image.new("RGBA", (cols * tw, rows * (th + 20)), (24, 28, 36, 255))
            cd = ImageDraw.Draw(csheet)
            for idx_c, (cnm, cim) in enumerate(chapter_samples):
                ct = cim.copy()
                ct.thumbnail((tw - 8, th - 6))
                r, c = divmod(idx_c, cols)
                cx, cy = c * tw, r * (th + 20)
                csheet.paste(ct, (cx + (tw - ct.width) // 2, cy + (th - ct.height) // 2), ct)
                cd.text((cx + 4, cy + th + 2), cnm[:30], fill=(240, 240, 240, 255))
            csp = os.path.join(TEX_PREVIEW, f"verify_chapters_{lang}.png")
            csheet.save(csp)
            print(f"Saved chapter preview sheet: {csp} ({len(chapter_samples)} covers)")

    mf_path = os.path.join(out_overlay_dir, "assets", "Asset", "Translate", "heagon_textures.json")
    with open(mf_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
    print(f"Generated {len(manifest)} localized textures x 2 languages ({len(manifest)*2} WebP files)! Manifest -> {mf_path}")

    # Build verification contact sheets for EN and VI
    for lang in ("en", "vi"):
        items = rendered_samples[lang]
        cols, tw, th = 5, 240, 110
        rows = (len(items) + cols - 1) // cols
        sheet = Image.new("RGBA", (cols * tw, rows * (th + 20)), (28, 32, 40, 255))
        d = ImageDraw.Draw(sheet)
        for i, (nm, im) in enumerate(items):
            t = im.copy()
            t.thumbnail((tw - 8, th - 6))
            r, c = divmod(i, cols)
            x, y = c * tw, r * (th + 20)
            sheet.paste(t, (x + (tw - t.width) // 2, y + (th - t.height) // 2), t)
            d.text((x + 4, y + th + 2), nm[:28], fill=(240, 240, 240, 255))
        sp = os.path.join(TEX_PREVIEW, f"verify_textures_{lang}.png")
        sheet.save(sp)
        print(f"Saved preview sheet: {sp}")


if __name__ == "__main__":
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "work", "overlay")
    main(out_dir)
