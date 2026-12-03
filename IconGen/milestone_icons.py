"""マイルストーンのアイコン（32x32、色つき・輪郭つきのドット絵）を作る。
絵は「何を数えるか」（シートの title）を表す。部品と描き方のルールは skill_icons.py と同じ。

使い方：python3 IconGen/milestone_icons.py [id ...]
  出力は Assets/Texture/icon/milestone/icon_milestone_<id>.png。id を省くと全部作る。
  確認用に 8 倍に拡大した一覧を IconGen/_preview_milestone.png に出す。
  シートの Milestone の icon 列には、出力先のパス（Assets/... から）を書く。読み込むと SO に入る。
"""
import os
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from skill_icons import (  # noqa: E402
    Canvas, W, H, OUT, HI, BALL, SPARK, GOLD, CRIT, FLAG, POLE, PLUS, PLUS_HI, STAR8, ZB_NORMAL,
    ball, trails, burst, jag_burst, sparkle, crown, zombie_block, stopwatch, up_arrow,
    bomb_ball, laser_ball, cross_ball, orbit_ball, poison_ball, heavy_ball, turret, emitter, row_beam,
    v_arrow_down, explosion, icon_5002,
)

OUT_DIR = "Assets/Texture/icon/milestone"
RES_DIR = "Assets/Texture/icon/resource"
UP = {"hi": PLUS_HI, "base": PLUS}            # 記録の更新を表す緑の上向き矢印
PLAY = {"hi": (170, 255, 200, 255), "base": (80, 210, 120, 255), "deep": (40, 150, 90, 255)}
DEADLINE = (240, 70, 70, 255)

# 3x5 の数字
DIGITS = {
    "0": ["###", "#.#", "#.#", "#.#", "###"],
    "1": [".#.", "##.", ".#.", ".#.", "###"],
    "2": ["###", "..#", "###", "#..", "###"],
    "3": ["###", "..#", ".##", "..#", "###"],
    "4": ["#.#", "#.#", "###", "..#", "..#"],
    "5": ["###", "#..", "###", "..#", "###"],
    "6": ["###", "#..", "###", "#.#", "###"],
    "7": ["###", "..#", ".#.", ".#.", ".#."],
    "8": ["###", "#.#", "###", "#.#", "###"],
    "9": ["###", "#.#", "###", "..#", "###"],
}


def number(cv, text, right, bottom, scale=2, color=HI):
    """右下をそろえて数字を書く。輪郭は最後の outline で付く。"""
    width = len(text) * 3 * scale + (len(text) - 1) * scale
    x0, y0 = right - width + 1, bottom - 5 * scale + 1
    for i, ch in enumerate(text):
        for row, line in enumerate(DIGITS[ch]):
            for col, c in enumerate(line):
                if c != "#":
                    continue
                for sy in range(scale):
                    for sx in range(scale):
                        cv.put(x0 + i * 4 * scale + col * scale + sx, y0 + row * scale + sy, color)


def flag(cv, x_pole, y_top, length=14, height=10):
    """ポールと、右へなびく旗。"""
    import math
    for y in range(y_top, y_top + height + 13):
        cv.put(x_pole, y, POLE["base"])
        cv.put(x_pole + 1, y, POLE["deep"])
    cv.put(x_pole, y_top - 1, GOLD["hi"])
    cv.put(x_pole + 1, y_top - 1, GOLD["base"])
    for k in range(length):
        x = x_pole + 2 + k
        wave = round(math.sin(k / length * math.pi * 1.2) * 1.5)
        top, bot = y_top + wave, y_top + height - (k * 4) // length + wave
        for y in range(top, bot + 1):
            c = FLAG["hi"] if y == top else FLAG["deep"] if y >= bot - 1 else FLAG["base"]
            cv.put(x, y, c)


def hit(cv):
    """右上の衝撃（与えたダメージ）。"""
    burst(cv, 24, 7, STAR8)


def paste(cv, img, ox, oy):
    """できあがった絵（輪郭つき）を重ねる。輪郭は付け直さない。"""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if px[x, y][3] > 0:
                cv.put(ox + x, oy + y, px[x, y], outline=False)


# ---- 共通（1〜11） ----
def m1(cv):
    """壊したブロックの合計：ひびの入ったゾンビブロックと衝撃。"""
    zombie_block(cv, 3, 9, 20, ZB_NORMAL)
    for x, y in ((15, 10), (14, 11), (14, 12), (13, 13), (12, 14), (12, 15), (11, 16), (10, 17), (16, 11), (17, 12)):
        cv.put(x, y, OUT)
    burst(cv, 25, 6, STAR8)


def m2(cv):
    """与えたダメージの合計：大きな黄色の衝撃に、ボールが飛びこむ。"""
    jag_burst(cv, 19.5, 12.5, 11.5, 6.5, 10, pal={"base": SPARK["base"], "deep": (230, 140, 40, 255)}, bang=False)
    jag_burst(cv, 19.5, 12.5, 5.5, 3.5, 8, pal={"base": SPARK["hi"], "deep": SPARK["base"]}, bang=False)
    ball(cv, 9.5, 22.5, 6.5)
    trails(cv, [(0, 31, 3), (2, 31, 2)])


def m3(cv):
    """クリアした時間の合計：ストップウォッチ。"""
    stopwatch(cv, 16.0, 18.0, 11.5, hand_deg=120, sweep=120)


def m4(cv):
    """クリアした回数：旗。"""
    flag(cv, 7, 4, length=18, height=12)
    sparkle(cv, 26, 24, SPARK)


def m5(cv):
    """遊んだ回数：緑の再生ボタン。"""
    import math
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - 16, y + 0.5 - 16
            d = math.hypot(dx, dy)
            if d <= 13:
                light = (-dx - dy) / max(d, 0.01)
                c = PLAY["deep"] if d > 11.5 and light < 0 else PLAY["hi"] if d > 11.5 else PLAY["base"]
                cv.put(x, y, c)
    for y in range(9, 24):
        half = 7.5 - abs(y + 0.5 - 16.5)
        for x in range(12, 12 + int(half * 1.6) + 1):
            cv.put(x, y, HI)


def m6(cv):
    """クリティカルの回数：赤い「！」の衝撃が 2 つ。"""
    jag_burst(cv, 9.5, 22.5, 7.5, 4.0, 8)
    jag_burst(cv, 21.5, 10.5, 9.5, 5.0, 8)


def m7(cv):
    """ボールを放った回数：ボールが上へ飛び出す。"""
    ball(cv, 16.0, 11.0, 7.5)
    for x0, n in ((10, 6), (16, 9), (22, 6)):
        for i in range(n):
            cv.put(x0, 20 + i, (120, 190, 255, 255), outline=False)
    for x in range(4, 28):
        cv.put(x, 29, (150, 160, 190, 255))


def m8(cv):
    """ボールが戻った回数：下向きの矢印と、デッドラインの上のボール。"""
    v_arrow_down(cv, 2, 13)
    ball(cv, 16.0, 21.0, 6.5)
    for x in range(3, 29):
        cv.put(x, 29, DEADLINE)


def m9(cv):
    """最高ダメージの更新：衝撃と、緑の上向き矢印。"""
    jag_burst(cv, 12.5, 17.5, 11.0, 6.0, 10, pal={"base": SPARK["base"], "deep": (230, 140, 40, 255)}, bang=False)
    jag_burst(cv, 12.5, 17.5, 5.0, 3.0, 8, pal={"base": SPARK["hi"], "deep": SPARK["base"]}, bang=False)
    up_arrow(cv, 25, 3, UP)


def m10(cv):
    """最短クリアの更新：ストップウォッチと、緑の上向き矢印。"""
    stopwatch(cv, 13.0, 19.0, 10.5)
    up_arrow(cv, 26, 3, UP)


def m12(cv):
    """ステージクリア（クリアした最後のステージで段階が上がる）：旗と、緑の上向き矢印。"""
    flag(cv, 3, 6, length=17, height=11)
    up_arrow(cv, 26, 3, UP)


def m13(cv):
    """連続ヒット（1 個のボールが当てた最多の回数）：ボールと、通り道に 3 つの火花。"""
    jag_burst(cv, 6.0, 25.0, 4.6, 2.2, 6, pal=GOLD, bang=False)
    jag_burst(cv, 11.0, 7.0, 4.0, 2.0, 6, pal=GOLD, bang=False)
    jag_burst(cv, 27.0, 25.0, 4.6, 2.2, 6, pal=GOLD, bang=False)
    ball(cv, 20.0, 13.0, 6.5)


def m14(cv):
    """スキルの強化（買ったスキルの Lv の合計）：重なった 3 本の緑の上向き矢印。"""
    up_arrow(cv, 7, 12, UP)
    up_arrow(cv, 16, 4, UP)
    up_arrow(cv, 25, 12, UP)
    sparkle(cv, 16, 25, SPARK)


def m15(cv):
    """図鑑の研究（研究 Lv の合計）：スキル「ゾンビ図鑑」と同じ観察ノート。"""
    icon_5002(cv)
    sparkle(cv, 27, 5, SPARK, small=True)


def m11(cv):
    """ボスを倒した回数：ひびの入ったボスの王冠と衝撃。"""
    crown(cv, 3, 12, w=21, h=15, crack=True)
    burst(cv, 25, 6, STAR8)


# ---- ボールごとの与ダメージ（20000＋BlockBallKind） ----
def ball_damage(draw):
    def fn(cv):
        hit(cv)
        draw(cv)
    return fn


BALL_DAMAGE = {
    20000: lambda cv: ball(cv, 12.5, 19.5, 9.5),
    20001: lambda cv: bomb_ball(cv, 12.5, 19.5, 10.0),
    20002: lambda cv: laser_ball(cv, 12.5, 19.5, 9.5),
    20003: lambda cv: laser_ball(cv, 12.5, 19.5, 9.5, horizontal=True),
    20004: lambda cv: heavy_ball(cv, 12.5, 19.5, 9.5),
    20005: lambda cv: orbit_ball(cv, 12.5, 19.5, 10.0),
    20006: lambda cv: cross_ball(cv, 12.5, 19.5, 9.5),
    20007: lambda cv: poison_ball(cv, 12.5, 19.5, 9.5),
    20010: lambda cv: turret(cv, 12.0, 21.0, 9.0, barrel=7),
    20011: lambda cv: (row_beam(cv, 10, 31, 20.0, 3.0), emitter(cv, 9.0, 20.0, 8.5)),
}


# ---- ステージごとのクリア回数（30000＋ステージ index）：旗と段の番号（ステージ選択と同じく 0 から） ----
def stage(index):
    def fn(cv):
        flag(cv, 3, 3, length=13, height=9)
        number(cv, str(index), 30, 29, scale=2)
    return fn


# ---- リソースの獲得数（40000＋リソース番号）：リソースの絵を 2 つ重ねる ----
RESOURCES = ["AA_cell", "BB_seed", "CC_shell", "DD_extract", "EE", "FF_core"]


def resource(index):
    from resource_icons import render_shape
    name = RESOURCES[index]

    def fn(cv):
        paste(cv, render_shape(name, 18, dim=0.25), 13, 1)
        paste(cv, render_shape(name, 22), 1, 9)
    return fn


# 3・4・8・9・10・11（総クリア時間・総クリア・回収回数・最高ダメージ更新・最短クリア更新・ボス撃破）は 2026-12-03〜04 に項目ごと外した。
# 16（最高ダメージ。1 回の攻撃の最大）は、外した 9（最高ダメージ更新）の絵をそのまま使う。
ICONS = {1: m1, 2: m2, 5: m5, 6: m6, 7: m7, 12: m12, 13: m13, 14: m14, 15: m15, 16: m9}
for k, v in BALL_DAMAGE.items():
    ICONS[k] = ball_damage(v)
# ステージごとのクリア回数（30000〜）と資源の獲得数（40000〜）は、2026-12-03 に項目ごと外した。


def render(mid):
    cv = Canvas()
    ICONS[mid](cv)
    cv.outline()
    return cv.img


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    os.chdir(root)
    os.makedirs(OUT_DIR, exist_ok=True)
    targets = [int(a) for a in sys.argv[1:]] or list(ICONS)
    tiles = []
    for mid in targets:
        img = render(mid)
        img.save(os.path.join(OUT_DIR, f"icon_milestone_{mid}.png"))
        tiles.append(img)

    scale, pad, cols = 6, 6, 11
    rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * (W * scale + pad) + pad, rows * (H * scale + pad) + pad), (40, 44, 60, 255))
    for i, img in enumerate(tiles):
        sheet.alpha_composite(img.resize((W * scale, H * scale), Image.NEAREST),
                              (pad + (i % cols) * (W * scale + pad), pad + (i // cols) * (H * scale + pad)))
    sheet.save(os.path.join(here, "_preview_milestone.png"))
    print(len(tiles), "icons")


if __name__ == "__main__":
    main()
