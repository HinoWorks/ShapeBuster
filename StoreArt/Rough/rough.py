"""案 A のキービジュアルのラフを合成する。python3 -I rough.py <KeyVisual のフォルダ> <フォントのパス> <出力フォルダ> [背景の画像]"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

SRC, FONT, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
# 4 つ目の引数に背景の画像（ステージ背景など）を渡すと、それを敷く。無ければ夕暮れのグラデーション。
BG = sys.argv[4] if len(sys.argv) > 4 else None
BG_SHADE = 0.22
os.makedirs(OUT, exist_ok=True)

TITLE = "DEAD FRIENDLY"

# 夕暮れのような、温かくて怖くない色。上は深い青緑、下は桃色。段をつけてドット絵らしくする。
SKY = [(38, 58, 74), (50, 72, 86), (66, 88, 98), (88, 104, 108), (118, 120, 114),
       (152, 136, 120), (186, 150, 126), (214, 166, 134)]
BALL_GLOW = (255, 240, 190)
TRAIL = (255, 246, 214)
LOGO = (250, 244, 226)
LOGO_EDGE = (40, 44, 52)


def load(name):
    return Image.open(os.path.join(SRC, name)).convert("RGBA")


def shrink(img, factor):
    """整数分の 1 に縮める（ドットの幅をそろえるため NEAREST）。"""
    return img.resize((img.width // factor, img.height // factor), Image.NEAREST)


def fit(img, size):
    return img.resize((size, size), Image.NEAREST)


def background(w, h):
    """背景の写真（BG）を、縦横比を保ったまま画面いっぱいに広げて中央で切る。ロゴと絵が浮くように少し暗くする。"""
    if BG is None:
        img = Image.new("RGBA", (w, h))
        d = ImageDraw.Draw(img)
        for i, c in enumerate(SKY):
            d.rectangle([0, h * i // len(SKY), w, h * (i + 1) // len(SKY)], fill=c + (255,))
        return img
    src = Image.open(BG).convert("RGBA")
    scale = max(w / src.width, h / src.height)
    size = (math.ceil(src.width * scale), math.ceil(src.height * scale))
    img = src.resize(size, Image.LANCZOS)
    left, top = (size[0] - w) // 2, (size[1] - h) // 2
    img = img.crop((left, top, left + w, top + h))
    shade = Image.new("RGBA", (w, h), (24, 28, 36, int(255 * BG_SHADE)))
    img.alpha_composite(shade)
    return img


def glow(canvas, center, radius, color, strength):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    cx, cy = center
    d.ellipse([cx - radius, cy - radius, cx + radius, cy + radius], fill=color + (int(255 * strength),))
    layer = layer.filter(ImageFilter.GaussianBlur(radius * 0.45))
    canvas.alpha_composite(layer)


def dotted(d, a, b, dot, gap, color):
    ax, ay = a
    bx, by = b
    length = math.hypot(bx - ax, by - ay)
    steps = int(length // (dot + gap))
    for i in range(steps + 1):
        t = i * (dot + gap) / max(length, 1)
        x, y = ax + (bx - ax) * t, ay + (by - ay) * t
        edge = max(2, dot // 3)
        d.rectangle([x - dot / 2 - edge, y - dot / 2 - edge, x + dot / 2 + edge, y + dot / 2 + edge], fill=(40, 44, 52, 200))
        d.rectangle([x - dot / 2, y - dot / 2, x + dot / 2, y + dot / 2], fill=color + (255,))


def spark(d, center, size, color):
    cx, cy = center
    for dx, dy in [(-2, 0), (2, 0), (0, -2), (0, 2), (-1.4, -1.4), (1.4, -1.4)]:
        x, y = cx + dx * size, cy + dy * size
        d.rectangle([x - size / 2, y - size / 2, x + size / 2, y + size / 2], fill=color + (255,))


def logo(canvas, text, center, height):
    font = ImageFont.truetype(FONT, height)
    d = ImageDraw.Draw(canvas)
    stroke = max(2, height // 12)
    box = d.textbbox((0, 0), text, font=font, stroke_width=stroke)
    tw, th = box[2] - box[0], box[3] - box[1]
    x, y = center[0] - tw // 2 - box[0], center[1] - th // 2 - box[1]
    shadow = max(3, height // 10)
    d.text((x + shadow, y + shadow), text, font=font, fill=LOGO_EDGE + (200,), stroke_width=stroke, stroke_fill=LOGO_EDGE + (200,))
    d.text((x, y), text, font=font, fill=LOGO + (255,), stroke_width=stroke, stroke_fill=LOGO_EDGE + (255,))
    return tw


ZOMBIES = ["zombies/zombie_normal_02.png", "zombies/zombie_regen_01.png", "zombies/zombie_normal_03.png",
           "zombies/zombie_bloat_02.png", "zombies/zombie_normal_08.png"]


def compose(w, h, cell_factor, count, row_top, row_drop, ball_size, logo_center, logo_h, hit_index, ball_pos, launch, center_x=None):
    """launch は、撃った所から当たる前までに通る点の列（壁で跳ね返る点を含む）。center_x はゾンビの列の真ん中（フィールドの真ん中）。"""
    canvas = background(w, h)
    d = ImageDraw.Draw(canvas)
    zs = [shrink(load(z), cell_factor) for z in ZOMBIES[:count]]
    zw = zs[0].width
    gap = zw // 10
    total = zw * count + gap * (count - 1)
    x0 = (w if center_x is None else center_x * 2) // 2 - total // 2
    rects = []
    for i, z in enumerate(zs):
        # 列を少しずつ段違いにして、下りてくる感じを出す。
        y = row_top + (row_drop if i % 2 else 0)
        canvas.alpha_composite(z, (x0 + i * (zw + gap), y))
        rects.append((x0 + i * (zw + gap), y, zw, z.height))

    hx, hy, hw, hh = rects[hit_index]
    hit = (hx + hw // 2, hy + hh - hh // 14)  # 当たったところ（ゾンビの下の辺）
    dot = max(4, ball_size // 10)
    points = list(launch) + [hit]
    for a, b in zip(points, points[1:]):
        dotted(d, a, b, dot, dot, TRAIL)
    dotted(d, hit, ball_pos, dot, dot, TRAIL)
    spark(d, hit, max(4, ball_size // 9), BALL_GLOW)

    glow(canvas, ball_pos, int(ball_size * 1.3), BALL_GLOW, 0.55)
    ball = fit(load("balls/ball_normal.png"), ball_size)
    canvas.alpha_composite(ball, (ball_pos[0] - ball_size // 2, ball_pos[1] - ball_size // 2))

    logo(canvas, TITLE, logo_center, logo_h)
    return canvas.convert("RGB")


def save(img, name):
    path = os.path.join(OUT, name)
    img.save(path)
    print(path, img.size)


# フィールド（床）の範囲は、住宅地の背景（3840×2160）を各サイズに広げたときの白い縁の位置。
# メイン（1232×706）：フィールドは x 321〜908
main = compose(1232, 706, cell_factor=3, count=4, row_top=40, row_drop=30, ball_size=96,
               logo_center=(616, 600), logo_h=120, hit_index=1, center_x=614,
               ball_pos=(790, 390), launch=[(560, 706), (330, 430)])
save(main, "capsule_main_1232x706.png")

# ヘッダー（920×430）：フィールドは x 220〜674
header = compose(920, 430, cell_factor=4, count=4, row_top=22, row_drop=22, ball_size=64,
                 logo_center=(460, 362), logo_h=82, hit_index=1, center_x=447,
                 ball_pos=(580, 240), launch=[(400, 430), (228, 270)])
save(header, "capsule_header_920x430.png")

# 小（462×174）：フィールドは x 122〜338。ロゴを大きく、ゾンビは 3 体。
small = compose(462, 174, cell_factor=7, count=3, row_top=6, row_drop=6, ball_size=28,
                logo_center=(231, 140), logo_h=44, hit_index=1, center_x=230,
                ball_pos=(300, 92), launch=[(200, 174), (126, 112)])
save(small, "capsule_small_462x174.png")

# 一覧で実際に出る大きさ（231×87）でも見られるように縮めたもの。
preview = small.resize((231, 87), Image.LANCZOS)
save(preview, "_check_small_231x87.png")
