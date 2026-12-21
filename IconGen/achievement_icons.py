"""Steam の実績アイコン（64x64）を作る。32x32 のドット絵を 2 倍にして、暗い地に置く。
絵の部品と描き方のルールは skill_icons.py と同じ。今あるアイコン（スキル・マイルストーン・わすれもの）も流用する。

使い方：python3 IconGen/achievement_icons.py [API 名 ...]
  出力は StoreArt/Achievements/ に、実績ごとに 2 枚（Steamworks に上げる JPG）。
    <API 名>.jpg        … 解除後（色つき）
    <API 名>_locked.jpg … 解除前（灰色）
  確認用に、解除後と解除前を並べて 2 倍に拡大した一覧を IconGen/_preview_achievement.png に出す。
  実績の一覧と絵の意味は LevelDesign/Achievements.md。
"""
import math
import os
import random
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from skill_icons import (  # noqa: E402
    Canvas, W, H, OUT, HI, BALL, SPARK, GOLD, PLUS, PLUS_HI, 
    ball, sparkle, crown, stopwatch, up_arrow, cycle_arrows, drop,
)
from skill_icons import STONE, POLE, FLAG, PAGE, BOOK  # noqa: E402
from milestone_icons import flag, number, paste  # noqa: E402

OUT_DIR = "StoreArt/Achievements"
PREVIEW = "IconGen/_preview_achievement.png"
SIZE = 64
SCALE = SIZE // W

BG = (48, 46, 72)          # 地。輪郭（OUT）より少し明るくして、絵の縁が沈まないようにする
FRAME = (72, 68, 104)      # 地のふち（2 ドット）
LOCK_DIM = 0.55            # 解除前の明るさ

UP = {"hi": PLUS_HI, "base": PLUS}
RED_BALL = {"base": (225, 80, 80, 255), "shade": (180, 52, 62, 255), "deep": (130, 32, 46, 255)}
HEART = (255, 120, 150, 255)
HEART_HI = (255, 200, 215, 255)


def png(path, shrink=1):
    """今あるアイコンを読む（shrink 分の 1 に縮める。わすれものは 128 → 32）。"""
    img = Image.open(path).convert("RGBA")
    if shrink != 1:
        img = img.resize((img.width // shrink, img.height // shrink), Image.NEAREST)
    return img


def pattern(cv, x0, y0, rows, colors):
    for y, line in enumerate(rows):
        for x, ch in enumerate(line):
            if ch in colors:
                cv.put(x0 + x, y0 + y, colors[ch])


def heart(cv, x0, y0):
    pattern(cv, x0, y0, [
        ".##.##.",
        "#o#####",
        "#######",
        ".#####.",
        "..###..",
        "...#...",
    ], {"#": HEART, "o": HEART_HI})


# ---- ゲーム中のゾンビ（BlockLevelFillPass.hlsl・BlockZombie.hlsl と mat_Block*.mat の色に合わせる） ----
def rgb(r, g, b):
    """マテリアルの色（リニア）を、画面に出る色（sRGB）にする。プロジェクトはリニアの色空間なので、そのままだと暗くなる。"""
    return tuple(round(max(0.0, min(1.0, v)) ** (1 / 2.2) * 255) for v in (r, g, b)) + (255,)


ZOMBIE_WOUND = rgb(0.42, 0.04, 0.06)        # _WoundColor
ZOMBIE_MOUTH = rgb(0.08, 0.02, 0.03)        # _MouthColor
# 地と腐敗は、ゲーム画面のスクショから測った色（光と色の変換を通ったあとの見た目）。
SCREEN_BODY = (195, 220, 181)
SCREEN_ROT = (116, 152, 88)
ICON_ROT = 1.4                              # アイコンでは腐敗のまだらを少し増やす（小さいと見えにくいため）
GAME_ZB = {
    "normal": {"outline": (121, 240, 130, 255), "eye": (250, 245, 120, 255), "rot": 0.25},  # 縁と目はスクショから測った色
    "regen": {"outline": rgb(0.08, 0.42, 0.89), "eye": (250, 245, 120, 255), "rot": 0.15,
              "pod": rgb(0.55, 0.88, 1.0), "pod_dim": rgb(0.10, 0.40, 0.95)},
    "armor": {"outline": rgb(0.46, 0.28, 0.02), "eye": rgb(1.0, 0.45, 0.35), "rot": 0.25},
}


def _noise(seed):
    """BlockZombie の ValueNoise の代わり。粗い格子の乱数をなめらかにつなぐ。"""
    rnd = random.Random(seed)
    grid = {}

    def at(ix, iy):
        if (ix, iy) not in grid:
            grid[(ix, iy)] = rnd.random()
        return grid[(ix, iy)]

    def value(x, y):
        ix, iy = math.floor(x), math.floor(y)
        fx, fy = x - ix, y - iy
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        a, b = at(ix, iy), at(ix + 1, iy)
        c, d = at(ix, iy + 1), at(ix + 1, iy + 1)
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy
    return value


def game_zombie(cv, x0, y0, n, kind="normal", seed=1, smile=False):
    """ゲーム中のゾンビブロック（n×n）。
    地：体の色に、ドットごとに 0.82〜1.0 の明るさのばらつき（DotShade）。
    腐敗：ノイズの高いところを _RotColor で掛けて、黄緑に寄ったまだらにする。そのうち 1 割ほどは赤い傷のドット。
    縁：種類ごとの色（_OutlineColor）。目は 2 つ、口は 1 本の線（smile なら両はしを上げ、ほおを赤くする）。"""
    st = GAME_ZB[kind]
    rnd = random.Random(seed * 7919)
    noise = _noise(seed)
    # アイコンは小さいので、口のまわりには腐敗と傷を置かない（顔が読めるように）。
    my = n - 3 - (1 if n >= 12 else 0)
    face = {(x, y) for y in range(my - 2, my + 2) for x in range(n // 2 - n // 5 - 1, n // 2 + n // 5 + 2)}
    for y in range(n):
        for x in range(n):
            if x == 0 or y == 0 or x == n - 1 or y == n - 1:
                cv.put(x0 + x, y0 + y, st["outline"])
                continue
            rot = noise(x * 0.2, y * 0.2) > 1.0 - st["rot"] * ICON_ROT and (x, y) not in face
            c = SCREEN_ROT if rot else SCREEN_BODY
            shade = 0.93 + 0.07 * rnd.random()
            col = tuple(round(v * shade) for v in c) + (255,)
            if rot and rnd.random() < 0.05:
                col = ZOMBIE_WOUND
            cv.put(x0 + x, y0 + y, col)
    e = max(1, n // 8)
    ey = y0 + n // 2 - 1
    for ox in range(e):
        for oy in range(e):
            cv.put(x0 + 2 + ox, ey + oy, st["eye"])
            cv.put(x0 + n - 2 - e + ox, ey + oy, st["eye"])
        # 目の下の影（BlockZombie の shadow。地を 0.55 倍）
        for ex in (x0 + 2 + ox, x0 + n - 2 - e + ox):
            r, g, b, _ = cv.px[ex, ey + e]
            lin = [(v / 255) ** 2.2 * 0.55 for v in (r, g, b)]
            cv.put(ex, ey + e, rgb(*lin))
    if kind == "regen":                                  # 再生：額の青い種
        cx = x0 + n // 2
        for x, y in ((cx - 1, y0 + 3), (cx, y0 + 3), (cx - 1, y0 + 4), (cx, y0 + 4)):
            cv.put(x, y, st["pod"])
        cv.put(cx - 1, y0 + 3, rgb(0.85, 0.97, 1.0))
        cv.put(cx, y0 + 4, st["pod_dim"])
    my = y0 + n - 3 - (1 if n >= 12 else 0)
    mx0, mx1 = x0 + n // 2 - n // 5, x0 + n // 2 + n // 5
    for x in range(mx0, mx1 + 1):
        up = smile and x in (mx0, mx1)
        cv.put(x, my - 1 if up else my, ZOMBIE_MOUTH)
    if smile:
        for x in (x0 + 2, x0 + 2 + e - 1, x0 + n - 2 - e, x0 + n - 3):
            cv.put(x, ey + e + 1, rgb(0.85, 0.32, 0.32))


# ---- 進み具合 ----
def world(cv, whole=False):
    """丸い世界。whole=False は左半分だけ色つき（右は色が抜けている）。
    whole=True は全部色つきで、真ん中に縫い目のような点線のつなぎ目（半分ずつだったものを後からつないだ跡）を残す。"""
    cx, cy, r = 16.0, 16.0, 12.5
    lands = ((11, 10, 4.5), (20, 20, 5.0), (8, 21, 3.0), (22, 9, 3.0), (15, 15, 2.0))
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d > r:
                continue
            land = any(math.hypot(x + 0.5 - lx, y + 0.5 - ly) <= lr for lx, ly, lr in lands)
            rim = d > r - 1.6 and dx + dy > 0
            if x < 16 or whole:
                c = (110, 200, 120, 255) if land else (90, 160, 230, 255)
                if rim:
                    c = (70, 150, 96, 255) if land else (60, 110, 190, 255)
                if whole and x == 16 and y % 2 == 0:   # つなぎ目：縫い目のような点線
                    c = tuple(round(v * 0.5) for v in c[:3]) + (255,)
            else:
                c = (150, 150, 140, 255) if land else (104, 106, 124, 255)
                if rim:
                    c = (112, 112, 106, 255) if land else (80, 82, 100, 255)
            cv.put(x, y, c)
    for x, y in ((9, 7), (10, 7), (8, 8)):
        cv.put(x, y, HI)


def first_run(cv):
    """はんぶんの世界：丸い世界の左半分は青い海と緑の陸、右半分は色が抜けている。"""
    world(cv)


def first_clear(cv):
    """道があいた：旗。"""
    flag(cv, 8, 5, length=15, height=10)
    sparkle(cv, 24, 24, SPARK)


def stage_5(cv):
    """だいぶ慣れてきた：旗と 5（ステージの番号は 0 から）。"""
    flag(cv, 4, 5, length=12, height=8)
    number(cv, "5", 27, 27, scale=2)


def stage_all(cv):
    """町内ひとまわり：旗と、金色の 12（最後のステージ）。"""
    flag(cv, 4, 5, length=12, height=8)
    number(cv, "12", 27, 27, scale=2, color=GOLD["base"])


def defeat_1000(cv):
    """千回のこんにちは：ゾンビと 1000。"""
    game_zombie(cv, 4, 4, 18, seed=3)
    number(cv, "1000", 27, 27, scale=1)


def defeat_10000(cv):
    """もう数えていない：重なったゾンビと 10000。"""
    game_zombie(cv, 14, 4, 13, kind="regen", seed=5)
    game_zombie(cv, 4, 8, 15, seed=8)
    number(cv, "10000", 27, 27, scale=1)


def skill_first(cv):
    """ひとつおぼえた：大きな緑の上向き矢印ときらめき。"""
    for y in range(5, 27):
        if y < 14:                                # 矢じり
            half = y - 5
            xs = range(16 - half, 16 + half)
        else:                                     # 軸
            xs = range(12, 20)
        for x in xs:
            hi = x < 16 and (y < 14 and x == 16 - (y - 5) or y >= 14 and x == 12)
            cv.put(x, y, PLUS_HI if hi else PLUS)
    sparkle(cv, 6, 22, SPARK)
    sparkle(cv, 25, 24, SPARK, small=True)


def milestone_first(cv):
    """きょうはいい日：スキル「マイルストーン」の道しるべ（石の道しるべに立てた旗）を、余白に収まるよう低くしたもの。"""
    for y in range(22, 27):                       # 土台の石
        for x in range(7, 25):
            dx = x + 0.5 - 16
            if abs(dx) <= 9 - max(0, 24 - y) * 1.2:
                c = STONE["hi"] if y <= 23 or dx < -6 else STONE["deep"] if dx > 5 or y >= 25 else STONE["base"]
                cv.put(x, y, c)
    for y in range(5, 23):                        # ポール
        cv.put(11, y, POLE["base"])
        cv.put(12, y, POLE["deep"])
    cv.put(11, 4, GOLD["hi"]); cv.put(12, 4, GOLD["base"])
    for x in range(13, 26):                       # 旗（右へなびく）
        k = x - 13
        wave = round(math.sin(k / 12 * math.pi * 1.2) * 1.5)
        top, bot = 6 + wave, 15 - (k * 4) // 12 + wave
        for y in range(top, bot + 1):
            cv.put(x, y, FLAG["hi"] if y == top else FLAG["deep"] if y >= bot - 1 else FLAG["base"])
    sparkle(cv, 25, 20, SPARK, small=True)


# ---- ゾンビ図鑑 ----
def bestiary_all(cv):
    """ご近所さん全員：ふつう・装甲・再生のゾンビが並ぶ。"""
    game_zombie(cv, 10, 4, 12, seed=11)
    game_zombie(cv, 4, 16, 12, kind="armor", seed=12)
    game_zombie(cv, 16, 16, 12, kind="regen", seed=13)


def journal(cv, top=6, bottom=26):
    """スキル「ゾンビ図鑑」の観察ノート（表紙にゾンビの顔）を、余白に収まるよう小さくしたもの。"""
    for y in range(top + 1, bottom + 1):          # 小口（ページの束）
        for x in range(21, 24):
            cv.put(x, y + 1, PAGE["deep"] if (y + x) % 2 else PAGE["base"])
    for y in range(top, bottom + 1):              # 表紙
        for x in range(6, 22):
            c = BOOK["hi"] if y == top or x == 9 else BOOK["deep"] if y == bottom or x == 21 else BOOK["base"]
            if x <= 8:
                c = BOOK["deep"] if x == 6 else BOOK["base"]
            cv.put(x, y, c)
    for y in (top + 3, bottom - 3):               # 背の帯
        for x in range(6, 9):
            cv.put(x, y, GOLD["base"])
    game_zombie(cv, 11, top + 4, 9, seed=31)      # 表紙のゾンビ
    for x in range(11, 20):                       # 題名の線
        cv.put(x, bottom - 3, PAGE["base"])


def research_first(cv):
    """観察はじめ：観察ノートときらめき。"""
    journal(cv)
    sparkle(cv, 25, 6, SPARK, small=True)


def research_max(cv):
    """ちょっとくわしい：観察ノートと緑の上向き矢印。"""
    journal(cv)
    up_arrow(cv, 25, 5, UP)


def research_all(cv):
    """ゾンビ博士：観察ノートと金の王冠。"""
    journal(cv, top=9, bottom=26)
    crown(cv, 15, 5, w=13, h=7)


# ---- ワクチン ----
def vaccine_lab(cv):
    """おじゃまします：少し開いたドア。すき間から緑の光がもれる。"""
    frame = (120, 112, 140, 255)
    for y in range(5, 28):
        for x in range(8, 25):
            cv.put(x, y, frame)
    for y in range(7, 28):                       # 中は暗く、奥がほんのり緑
        for x in range(10, 23):
            cv.put(x, y, (40, 70, 60, 255) if x < 19 else (90, 200, 130, 255))
    door, door_sh = (176, 120, 72, 255), (136, 88, 52, 255)
    for y in range(7, 28):                       # 内側に開いた扉（左にずれて細く見える）
        for x in range(10, 18):
            cv.put(x, y, door_sh if x == 17 else door)
    for y in (10, 19):
        for x in range(11, 16):
            cv.put(x, y, door_sh)
    cv.put(15, 17, GOLD["base"])
    cv.put(15, 16, GOLD["hi"])


def vaccine_pour(cv):
    """ひとしずく目：緑のしずく。"""
    drop(cv, 16.0, 19.0, 8.0)


def vaccine_full(cv):
    """できあがり：緑の液が満タンのフラスコ（ワクチンの印と同じ色）。"""
    glass, glass_hi = (216, 242, 230, 255), (250, 255, 252, 255)
    liquid, liquid_hi, liquid_deep = (90, 242, 140, 255), (170, 255, 200, 255), (50, 190, 100, 255)
    for y in range(5, 8):                         # 口
        for x in range(12, 20):
            cv.put(x, y, glass_hi if y == 5 else glass)
    for y in range(8, 14):                        # 首
        for x in range(13, 19):
            cv.put(x, y, glass if x in (13, 18) else liquid_hi if y == 8 else liquid)
    for y in range(14, 27):                       # 胴（下へ広がる）
        half = 3 + (y - 14) * 0.5
        for x in range(round(16 - half), round(16 + half)):
            edge = x == round(16 - half) or x == round(16 + half) - 1 or y == 26
            c = glass if edge else liquid_deep if x >= 16 + half - 3 else liquid
            cv.put(x, y, c)
    for x, y in ((12, 21), (12, 22), (13, 19)):   # 光
        cv.put(x, y, glass_hi)
    sparkle(cv, 25, 6, SPARK, small=True)


def vaccine_clear(cv):
    """Dead Friendly：笑ったゾンビとハート。口の両はしを上げ、目の下にほおの赤み。"""
    game_zombie(cv, 4, 10, 18, seed=21, smile=True)
    heart(cv, 21, 4)


# ---- エンドレス ----
def endless_first(cv):
    """まだ終わらない：ぐるりと回る 2 本の矢印。"""
    cycle_arrows(cv, 16.0, 16.0, 10.0, 4.0, pal={"base": SPARK["base"], "hi": SPARK["hi"], "deep": (230, 140, 40, 255)})


def endless_time(cv):
    """おかわり自由：ストップウォッチと 120。"""
    stopwatch(cv, 15.0, 16.5, 9.0)
    number(cv, "120", 27, 27, scale=1)


# ---- わすれもの（隠し） ----
def forgotten_first(cv):
    """だれかのわすれもの：わすれものの 1 つ目（小さな白衣）。"""
    paste(cv, png("Assets/Resources/Forgotten/forgotten_1.png", shrink=4), 0, 0)


def forgotten_all(cv):
    """わすれものなし：学校の「わすれものはありませんか」の確かめる紙。3 つの欄に、全部緑のチェックが付いている。"""
    for y in range(5, 27):                        # 紙（右と下に影）
        for x in range(7, 25):
            c = PAGE["deep"] if x == 24 or y == 26 else PAGE["base"]
            cv.put(x, y, c)
    for x in range(12, 20):                       # 上の留め具
        for y in range(4, 7):
            cv.put(x, y, POLE["deep"] if y == 6 else POLE["base"])
    line = (150, 140, 120, 255)
    for i in range(3):
        y = 9 + i * 6
        for x in range(9, 13):                    # 欄の四角
            for yy in range(y, y + 4):
                if x in (9, 12) or yy in (y, y + 3):
                    cv.put(x, yy, line)
        check = ((9, y + 1), (10, y + 2), (11, y + 3), (12, y + 2), (13, y + 1), (14, y), (15, y - 1))
        for x, yy in check:                       # 太い緑のチェック（欄からはみ出す）
            cv.put(x, yy, PLUS_HI if x <= 10 else PLUS)
            cv.put(x, yy + 1, PLUS)
        for x in range(17, 23):                   # 書いてある行
            cv.put(x, y + 2, line)


def true_end(cv):
    """おねがいどおり：色のそろった丸い世界（はんぶんの世界と対）。真ん中に点線のつなぎ目が残る。"""
    world(cv, whole=True)


# ---- 段 14 の「大人たち」（BlockPiece の AdultBlack・AdultBlackOutline・AdultSmile、BlockZombie.hlsl の BuildAdult） ----
ADULT_BODY = (38, 33, 41)
ADULT_FRAME = (133, 23, 31, 255)
ADULT_SMILE = (222, 209, 184, 255)
CRACK = (245, 242, 236, 255)


def bad_end(cv):
    """あの大人たちと同じ：段 14 の大人たちの顔（黒い体、暗い赤の枠、閉じた笑い目と、両はしの上がった大きな口）。
    バッドエンドに入るときのひび割れが、顔をななめに割る。"""
    x0, y0, n = 5, 5, 22
    rnd = random.Random(1409)
    for y in range(n):
        for x in range(n):
            if x <= 1 or y <= 1 or x >= n - 2 or y >= n - 2:
                cv.put(x0 + x, y0 + y, ADULT_FRAME)
                continue
            shade = 0.9 + 0.2 * rnd.random()
            cv.put(x0 + x, y0 + y, tuple(min(255, round(v * shade)) for v in ADULT_BODY) + (255,))
    for ex in (x0 + 3, x0 + 13):                  # 閉じた笑い目（^ の形）
        pattern(cv, ex, y0 + 7, [
            "..##..",
            ".####.",
            "##..##",
        ], {"#": ADULT_SMILE})
    pattern(cv, x0 + 4, y0 + 13, [                # 両はしの上がった大きな口
        "##............##",
        "###..........###",
        ".###........###.",
        "..############..",
        "...##########...",
    ], {"#": ADULT_SMILE})
    # ひび：上のふちから下のふちへ、ぎざぎざに割る。
    pts = [(17, 5), (16, 8), (17, 11), (15, 14), (17, 17), (13, 21), (14, 23), (12, 26)]
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        steps = max(abs(bx - ax), abs(by - ay))
        for s in range(steps + 1):
            x = round(ax + (bx - ax) * s / steps)
            y = round(ay + (by - ay) * s / steps)
            cv.put(x, y, CRACK)


ICONS = {
    "ACH_FIRST_RUN": first_run,
    "ACH_FIRST_CLEAR": first_clear,
    "ACH_STAGE_5": stage_5,
    "ACH_STAGE_ALL": stage_all,
    "ACH_DEFEAT_1000": defeat_1000,
    "ACH_DEFEAT_10000": defeat_10000,
    "ACH_SKILL_FIRST": skill_first,
    "ACH_MILESTONE_FIRST": milestone_first,
    "ACH_BESTIARY_ALL": bestiary_all,
    "ACH_RESEARCH_FIRST": research_first,
    "ACH_RESEARCH_MAX": research_max,
    "ACH_RESEARCH_ALL": research_all,
    "ACH_VACCINE_LAB": vaccine_lab,
    "ACH_VACCINE_POUR": vaccine_pour,
    "ACH_VACCINE_FULL": vaccine_full,
    "ACH_VACCINE_CLEAR": vaccine_clear,
    "ACH_ENDLESS_FIRST": endless_first,
    "ACH_ENDLESS_TIME": endless_time,
    "ACH_FORGOTTEN_FIRST": forgotten_first,
    "ACH_FORGOTTEN_ALL": forgotten_all,
    "ACH_TRUE_END": true_end,
    "ACH_BAD_END": bad_end,
}


MARGIN = 2                 # 地のふち（1 ドット）の内側に空ける余白（ドット）
AREA = W - 2 * (1 + MARGIN)  # 絵を置ける広さ（26 ドット）


def render(name):
    cv = Canvas()
    ICONS[name](cv)
    cv.outline()
    # 絵（輪郭まで）を切り出し、ふちから MARGIN ドット空けた枠の真ん中に置く。はみ出す絵は描き方を直す。
    box = cv.img.getbbox()
    art32 = cv.img.crop(box)
    if art32.width > AREA or art32.height > AREA:
        print(f"  ! {name} の絵が {art32.width}x{art32.height} で、{AREA}x{AREA} に収まりません")
    placed = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    placed.alpha_composite(art32, ((W - art32.width) // 2, (H - art32.height) // 2))
    art = placed.resize((SIZE, SIZE), Image.NEAREST)
    img = Image.new("RGBA", (SIZE, SIZE), FRAME + (255,))
    inner = Image.new("RGBA", (SIZE - 4, SIZE - 4), BG + (255,))
    img.alpha_composite(inner, (2, 2))
    img.alpha_composite(art)
    return img.convert("RGB")


def locked(img):
    gray = img.convert("L").point(lambda v: round(v * LOCK_DIM))
    return gray.convert("RGB")


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    os.chdir(os.path.dirname(here))
    os.makedirs(OUT_DIR, exist_ok=True)
    targets = sys.argv[1:] or list(ICONS)
    pairs = []
    for name in targets:
        img = render(name)
        lock = locked(img)
        img.save(f"{OUT_DIR}/{name}.jpg", quality=95, subsampling=0)
        lock.save(f"{OUT_DIR}/{name}_locked.jpg", quality=95, subsampling=0)
        pairs.append((img, lock))

    cols = 5
    cell = SIZE * 2 + 8
    rows = math.ceil(len(pairs) / cols)
    sheet = Image.new("RGB", (cols * cell * 2 + 8, rows * (SIZE * 2 + 8) + 8), (24, 22, 34))
    for i, (img, lock) in enumerate(pairs):
        x = (i % cols) * cell * 2 + 8
        y = (i // cols) * (SIZE * 2 + 8) + 8
        sheet.paste(img.resize((SIZE * 2, SIZE * 2), Image.NEAREST), (x, y))
        sheet.paste(lock.resize((SIZE * 2, SIZE * 2), Image.NEAREST), (x + cell, y))
    sheet.save(PREVIEW)
    print(f"{len(pairs)} 個 → {OUT_DIR}（一覧 {PREVIEW}）")


if __name__ == "__main__":
    main()
