"""自動回収機の新しい見た目の案（ゾンビ研究所の回収機）。見比べるための絵だけを作り、ゲームの絵は変えない。

使い方：python3 IconGen/collector_ideas.py [ゲーム画面のスクショ]
  IconGen/_preview_collector.png に書き出す。上から順に、拡大（瓶が空）、拡大（瓶に資源）、まばたき。
  スクショ（1920x1080）を渡すと、下にゲーム画面での大きさ（と 2 倍）も並べる。
  左から、今のロボット、A（フラスコ型）、B（双発型）、C（背負い瓶型）。1 ドット = 1/32 ユニット。
"""
import math
import os
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from skill_icons import Canvas, OUT, robot_body, robot_propeller  # noqa: E402

OLIVE = {"hi": (196, 200, 128, 255), "base": (150, 158, 90, 255), "shade": (110, 118, 70, 255), "deep": (80, 86, 56, 255)}
BRASS = {"hi": (246, 208, 112, 255), "base": (206, 154, 62, 255), "deep": (142, 98, 44, 255)}
METAL = {"hi": (190, 196, 200, 255), "base": (130, 138, 146, 255), "deep": (84, 90, 102, 255)}
LENS = {"dark": (40, 42, 40, 255), "rim": (92, 70, 40, 255), "iris": (240, 150, 50, 255), "core": (255, 220, 120, 255), "hi": (255, 255, 240, 255)}
GLASS = {"edge": (176, 216, 206, 255), "in": (84, 114, 112, 255), "hi": (236, 252, 246, 255)}
BLADE = (206, 214, 196, 255)
RED = {"hi": (255, 140, 100, 255), "base": (238, 58, 20, 255), "deep": (170, 34, 12, 255)}
BLUE = {"hi": (120, 190, 255, 255), "base": (24, 120, 240, 255), "deep": (14, 76, 180, 255)}
YEL = {"hi": (255, 240, 140, 255), "base": (244, 204, 20, 255), "deep": (196, 150, 10, 255)}


def rect(cv, x0, y0, x1, y1, pal, cut=0):
    """角を cut ドット落とした板。左と上が明るく、右と下が暗い。"""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if min(x - x0, x1 - x) + min(y - y0, y1 - y) < cut:
                continue
            c = pal["base"]
            if x >= x1 - 1 or y >= y1 - 1:
                c = pal.get("shade", pal["deep"])
            if x == x1 and y > y0 + 2 or y == y1:
                c = pal["deep"]
            if y == y0 or (x == x0 and y < y1 - 2):
                c = pal["hi"]
            cv.put(x, y, c)


def lens(cv, cx, cy, r, blink=False):
    """1 つ目のレンズ。鉄の枠、暗いガラス、琥珀色の瞳。まばたきは、上下のふたが閉じて真ん中だけ見える。"""
    for y in range(32):
        for x in range(32):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d > r + 1.0:
                continue
            if d > r:
                cv.put(x, y, OUT)
            elif d > r - 1.3:
                light = (-dx - dy) / r
                cv.put(x, y, METAL["hi"] if light > 0.5 else METAL["deep"] if light < -0.5 else METAL["base"])
            elif blink:
                cv.put(x, y, LENS["iris"] if abs(dy) < 0.6 else OLIVE["base"] if dy < 0 else OLIVE["shade"])
            elif max(abs(dx), abs(dy)) < 1.1 and r >= 5:
                cv.put(x, y, LENS["core"])
            elif d < r * 0.44:
                cv.put(x, y, LENS["iris"])
            else:
                cv.put(x, y, LENS["dark"])
    if not blink:
        hx, hy = int(cx - r * 0.42), int(cy - r * 0.42)
        cv.put(hx, hy, LENS["hi"])
        if r >= 4:
            cv.put(hx + 1, hy, LENS["hi"])
            cv.put(hx, hy + 1, LENS["hi"])


def jar(cv, inside, fill, hilight):
    """inside(x, y) が真のところをガラスにする。縁は明るく、中は暗い。fill なら、下のほうに資源の粒がたまる（ほとんど赤で、ときどき青と黄色）。"""
    pts = [(x, y) for y in range(32) for x in range(32) if inside(x, y)]
    top, bottom = min(y for _, y in pts), max(y for _, y in pts)
    level = bottom - (bottom - top) * 0.42
    for x, y in pts:
        edge = not all(inside(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if edge:
            cv.put(x, y, GLASS["edge"])
        elif fill and y >= level + (0, 1, 2, 1, 0, 0, 1)[(x // 2) % 7]:
            # 3x3 の粒を 1 段ごとにずらして積む。粒の左上が明るく、右と下のすきまは暗い。
            gy = (bottom - 1 - y) // 3
            sx = x + gy * 2
            cx, cy = sx % 3, (bottom - 1 - y) % 3
            pal = BLUE if (sx // 3 * 5 + gy * 3) % 11 == 4 else YEL if (sx // 3 * 5 + gy * 3) % 11 == 8 else RED
            cv.put(x, y, pal["deep"] if cx == 2 or cy == 0 else pal["hi"] if cx == 0 and cy == 2 else pal["base"])
        else:
            cv.put(x, y, GLASS["in"])
    for x, y in hilight:
        cv.put(x, y, GLASS["hi"])


def blades(cv, cx, y, half):
    """プロペラ。cx の左右へ half ドットずつ。"""
    for x in range(cx - half, cx + half):
        cv.put(x, y, BLADE if abs(x + 0.5 - cx) > 1 else METAL["base"])


def idea_a(cv, fill=False, blink=False):
    """A フラスコ型：丸いフラスコが体で、その口に機械の頭がはまっている。"""
    blades(cv, 16, 2, 8)
    rect(cv, 15, 3, 16, 5, METAL)
    jar(cv, lambda x, y: math.hypot(x + 0.5 - 16, y + 0.5 - 23) <= 7.4 or (13 <= x <= 18 and 15 <= y <= 18), fill,
        [(11, 20), (11, 21), (12, 19), (10, 22)])
    rect(cv, 11, 16, 20, 17, BRASS, 1)
    rect(cv, 7, 5, 24, 15, OLIVE, 3)
    lens(cv, 16.0, 10.0, 4.5, blink)
    for x in (9, 22):
        cv.put(x, 10, BRASS["hi"])
        cv.put(x, 11, BRASS["deep"])


def idea_b(cv, fill=False, blink=False):
    """B 双発型：左右の腕の先に小さなプロペラ。大きなレンズの下に、瓶を 2 本の爪でつかんでいる。"""
    for cx in (5, 27):
        blades(cv, cx, 5, 4)
        rect(cv, cx - 1, 6, cx, 10, METAL)
    rect(cv, 4, 10, 27, 11, METAL)
    jar(cv, lambda x, y: 12 <= x <= 19 and 20 <= y <= 29 and not (x in (12, 19) and y == 29), fill,
        [(13, 23), (13, 24), (13, 25)])
    rect(cv, 12, 19, 19, 20, BRASS)
    for x, d in ((10, 1), (21, -1)):
        for y in range(18, 26):
            cv.put(x, y, METAL["base"])
        cv.put(x + d, 25, METAL["base"])
    rect(cv, 7, 4, 24, 18, OLIVE, 4)
    lens(cv, 16.0, 11.0, 5.5, blink)


def idea_c(cv, fill=False, blink=False):
    """C 背負い瓶型：横向き。前にレンズ、背中に背の高い瓶、下に吸い込みのラッパ。飛ぶ向きに合わせて左右を反転する。"""
    blades(cv, 12, 4, 8)
    rect(cv, 11, 5, 12, 9, METAL)
    jar(cv, lambda x, y: 21 <= x <= 28 and 8 <= y <= 23 and not (x in (21, 28) and y in (8, 23)), fill,
        [(23, 11), (23, 12), (23, 13), (23, 14)])
    rect(cv, 22, 6, 27, 8, BRASS)
    for y in (12, 19):
        for x in range(20, 29):
            cv.put(x, y, BRASS["base"] if x < 27 else BRASS["deep"])
    for x, y in ((14, 21), (15, 21), (14, 22), (15, 22), (13, 23), (14, 23)):
        cv.put(x, y, METAL["base"])
    for i, (x0, x1) in enumerate(((12, 15), (11, 15), (9, 16), (8, 17))):
        for x in range(x0, x1 + 1):
            cv.put(x, 24 + i, BRASS["hi"] if x == x0 else BRASS["deep"] if x == x1 or i == 3 else BRASS["base"])
    rect(cv, 5, 9, 20, 20, OLIVE, 3)
    lens(cv, 9.0, 15.0, 5.0, blink)
    for y in (13, 15, 17):
        for x in (16, 17, 18):
            cv.put(x, y, OLIVE["deep"])


def current(cv, fill=False, blink=False):
    robot_propeller(cv, 7, 9)
    robot_body(cv, 7, 9, blink)


IDEAS = [current, idea_a, idea_b, idea_c]


def render(fn, **kw):
    cv = Canvas()
    fn(cv, **kw)
    if fn is not current:      # 今のロボットは輪郭まで描いてある
        cv.outline()
    return cv.img


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    cell, scale = 400, 11
    shot = Image.open(sys.argv[1]).convert("RGBA") if len(sys.argv) > 1 else None
    rows = [dict(), dict(fill=True), dict(blink=True, fill=True)]
    heights = [380, 380, 220] + ([300] if shot else [])
    sheet = Image.new("RGBA", (cell * 4, sum(heights)), (122, 122, 122, 255))
    y = 0
    for row, kw in enumerate(rows):
        s = scale if row < 2 else 6
        for i, fn in enumerate(IDEAS):
            img = render(fn, **kw)
            big = img.resize((32 * s, 32 * s), Image.NEAREST)
            sheet.alpha_composite(big, (i * cell + (cell - big.width) // 2, y + (heights[row] - big.height) // 2))
        y += heights[row]
    if shot:
        # ゲームの大きさ：1 ユニット 108px、1 ドット 1/32 ユニット → 32 ドットで 108px。
        for i, fn in enumerate(IDEAS):
            for k, (zoom, left, width) in enumerate(((1, 0, 180), (2, 180, 220))):
                w, h = width // zoom, 300 // zoom
                back = shot.crop((880 - w // 2, 800 - h // 2, 880 - w // 2 + w, 800 - h // 2 + h))
                back.alpha_composite(render(fn, fill=True).resize((108, 108), Image.NEAREST), ((w - 108) // 2, (h - 108) // 2))
                sheet.alpha_composite(back.resize((width, 300), Image.NEAREST), (i * cell + left, y))
    for i in range(1, 4):
        sheet.paste((70, 70, 80, 255), (i * cell - 1, 0, i * cell + 1, sheet.height))
    sheet.convert("RGB").save(os.path.join(here, "_preview_collector.png"))


if __name__ == "__main__":
    main()
