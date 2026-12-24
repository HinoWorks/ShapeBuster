"""わすれもの（真相を匂わせる物）のカードと詳細の絵を書き出す。仮の絵。

python3 IconGen/forgotten_icons.py
→ Assets/Resources/Forgotten/forgotten_<id>.png（128 × 128。32 × 32 のドットを 4 倍）
→ IconGen/_preview_forgotten.png（一覧）

物の並びと意味は LevelDesign/TrueStory.md の 4 章。
"""
from pathlib import Path
from PIL import Image

N = 32
SCALE = 4
ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = ROOT / "Assets/Resources/Forgotten"

OUTLINE = (40, 34, 44, 255)
WHITE = (246, 244, 236, 255)
WHITE_SH = (204, 200, 192, 255)
PAPER = (240, 230, 200, 255)
PAPER_SH = (206, 192, 156, 255)
INK = (90, 90, 110, 255)
RED = (210, 70, 60, 255)
GREEN = (110, 220, 140, 255)
GREEN_DK = (50, 150, 90, 255)
BROWN = (150, 100, 64, 255)
BROWN_DK = (104, 68, 44, 255)
GRAY = (150, 156, 170, 255)
GRAY_DK = (90, 96, 112, 255)
SCREEN = (30, 50, 44, 255)
BLACK = (34, 30, 34, 255)
CHAR = (60, 52, 52, 255)
SKY = (120, 150, 200, 255)
PINK = (244, 180, 190, 255)
BALL = (225, 80, 80, 255)
BALL_HI = (255, 170, 160, 255)
GOLD = (255, 206, 72, 255)
PINK_DK = (206, 120, 142, 255)


class Canvas:
    def __init__(self):
        self.img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        self.px = self.img.load()

    def put(self, x, y, c):
        if 0 <= x < N and 0 <= y < N:
            self.px[x, y] = c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def outline(self):
        """色のあるドットのまわりの、透明なドットを縁の色にする。"""
        src = self.img.copy().load()
        for y in range(N):
            for x in range(N):
                if src[x, y][3] != 0:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < N and 0 <= ny < N and src[nx, ny][3] != 0 and src[nx, ny] != OUTLINE:
                        self.px[x, y] = OUTLINE
                        break


def item_1(cv):
    """小さな白衣：子どもの大きさの白衣。胸に、ほつれた名前の刺しゅう。"""
    for y in range(6, 29):
        half = 6 + (y - 6) // 5
        cv.rect(16 - half, y, 15 + half, y, WHITE)
    cv.rect(5, 9, 8, 22, WHITE)       # 左のそで
    cv.rect(23, 9, 26, 22, WHITE)     # 右のそで
    cv.rect(5, 21, 8, 22, WHITE_SH)
    cv.rect(23, 21, 26, 22, WHITE_SH)
    for y in range(6, 28):            # 前の合わせ
        cv.put(16, y, WHITE_SH)
    for i in range(5):                # えり
        cv.put(12 + i, 6 + i, WHITE_SH)
        cv.put(19 - i, 6 + i, WHITE_SH)
    cv.rect(18, 13, 22, 13, SKY)      # 名前の刺しゅう（ほつれて切れている）
    cv.put(20, 13, WHITE)
    cv.put(22, 14, SKY)
    for y in (17, 21, 25):            # ボタン
        cv.put(14, y, GRAY)


def item_2(cv):
    """ホワイトボードの写真：白い縁の写真。ボードの字と、赤いペンの丸。"""
    cv.rect(4, 5, 27, 27, WHITE)
    cv.rect(6, 7, 25, 22, (226, 232, 236, 255))
    for y, x1 in ((9, 20), (12, 16), (15, 22)):
        cv.hline(8, x1, y, INK)
    cv.hline(8, 12, 18, RED)
    for x, y in ((18, 17), (19, 16), (20, 16), (21, 17), (21, 19), (20, 20), (19, 20), (18, 19)):
        cv.put(x, y, RED)              # 赤ペンの丸
    cv.rect(4, 23, 27, 27, WHITE_SH)


def item_3(cv):
    """新聞の切り抜き：見出しと字。写真の顔のところだけ四角く切りぬかれている。"""
    cv.rect(4, 4, 27, 28, PAPER)
    cv.rect(6, 6, 25, 8, INK)          # 見出し
    for y in range(11, 27, 2):
        cv.hline(18, 25, y, PAPER_SH)
    cv.rect(6, 11, 16, 24, GRAY)       # 写真
    cv.rect(9, 13, 13, 17, (0, 0, 0, 0))   # 切りぬいた穴
    cv.hline(6, 16, 26, PAPER_SH)


def item_4(cv):
    """所長の日誌：茶色の表紙のノート。しおりのひも。"""
    cv.rect(6, 4, 25, 28, BROWN)
    cv.rect(6, 4, 8, 28, BROWN_DK)     # 背
    cv.rect(12, 9, 22, 13, PAPER)      # ラベル
    cv.hline(14, 20, 11, INK)
    cv.rect(21, 28, 21, 30, RED)       # しおりのひも
    cv.put(22, 30, RED)


def item_5(cv):
    """あの日の音声データ：小さな録音機。画面に時こくと、声の波。"""
    cv.rect(7, 4, 24, 28, GRAY)
    cv.rect(9, 6, 22, 15, SCREEN)
    for x, h in zip(range(10, 22), (1, 2, 4, 2, 5, 3, 1, 4, 2, 3, 1, 1)):
        for y in range(11 - h // 2, 11 + (h + 1) // 2):
            cv.put(x, y, GREEN)
    cv.hline(10, 14, 7, GREEN_DK)      # 時こく
    cv.rect(11, 19, 14, 22, GRAY_DK)   # ボタン
    cv.rect(17, 19, 20, 22, RED)
    for y in range(25, 28):
        cv.hline(10, 21, y, GRAY_DK if y % 2 else GRAY)


def item_6(cv):
    """タイムカード：一番上の「出」だけ押してあり、あとはからっぽ。"""
    cv.rect(8, 2, 23, 29, PAPER)
    cv.rect(8, 2, 23, 5, PAPER_SH)
    cv.hline(10, 18, 3, INK)           # 名前
    for y in range(8, 29, 3):
        cv.hline(8, 23, y, PAPER_SH)
    for y in range(6, 29):
        cv.put(16, y, PAPER_SH)
    cv.hline(10, 14, 6, (90, 110, 170, 255))   # あの日の「出」


def item_7(cv):
    """出せなかった手紙：切手の無い封筒。花の絵のシール。"""
    cv.rect(3, 8, 28, 25, PAPER)
    for i in range(13):
        cv.put(3 + i, 8 + i // 2 + i // 3, PAPER_SH)
        cv.put(28 - i, 8 + i // 2 + i // 3, PAPER_SH)
    cv.rect(14, 15, 17, 18, PINK)      # 花のシール
    cv.put(15, 16, GOLD)
    cv.put(16, 17, GOLD)
    cv.rect(22, 10, 26, 14, PAPER_SH)  # 切手を貼る場所（からっぽ）


def item_note(cv):
    """だれかのノート：子どもの学習ノート（クレヨンの黄色の表紙）。開いたページに、何度も消したあと。"""
    cv.rect(3, 7, 28, 27, PAPER)
    for y in range(7, 28):
        cv.put(15, y, PAPER_SH)        # 綴じ目
        cv.put(16, y, PAPER_SH)
    for y in range(10, 26, 3):
        cv.hline(5, 13, y, (200, 196, 214, 255))
        cv.hline(18, 26, y, (200, 196, 214, 255))
    cv.hline(5, 11, 10, INK)           # 左のページの字
    cv.hline(5, 12, 13, INK)
    cv.hline(5, 9, 16, INK)
    cv.rect(18, 12, 25, 17, (226, 214, 184, 255))   # 右のページ：消しゴムでこすったあと
    cv.hline(19, 23, 19, INK)
    cv.hline(19, 25, 22, INK)
    cv.rect(3, 27, 28, 28, (236, 196, 74, 255))    # 下に見える表紙


def item_8(cv):
    """試作のラベル：緑の液が少し残ったびんと、「13」のラベル。"""
    cv.rect(13, 3, 18, 8, WHITE_SH)    # 首
    cv.rect(12, 2, 19, 3, GRAY)        # ふた
    cv.rect(9, 9, 22, 29, (190, 210, 220, 255))
    cv.rect(10, 21, 21, 28, GREEN)
    cv.hline(10, 21, 21, (170, 250, 190, 255))
    cv.rect(10, 12, 21, 19, WHITE)     # ラベル
    cv.rect(12, 14, 12, 17, INK)       # 「1」
    cv.rect(14, 14, 16, 14, INK)       # 「3」
    cv.rect(16, 15, 16, 17, INK)
    cv.rect(14, 16, 15, 16, INK)
    cv.rect(14, 17, 15, 17, INK)
    cv.hline(18, 20, 15, GRAY)
    cv.hline(18, 20, 17, GRAY)


def item_9(cv):
    """黒こげの部屋：真っ黒な部屋。まん中から四方に緑のしぶき。ガラスの無い窓。"""
    cv.rect(3, 3, 28, 28, BLACK)
    cv.rect(18, 6, 25, 13, SKY)        # 窓（ガラスは無い）
    cv.rect(21, 6, 21, 13, CHAR)
    cv.rect(18, 9, 25, 9, CHAR)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
        for r in (3, 5, 7, 9):
            if (r == 9) and dx and dy:
                continue
            cv.put(15 + dx * r, 18 + dy * r, GREEN if r < 7 else GREEN_DK)
    cv.rect(14, 18, 16, 20, (190, 210, 220, 255))   # われたびん
    cv.put(16, 17, (190, 210, 220, 255))
    cv.rect(5, 23, 7, 25, CHAR)        # 小さな手のあと（左手）
    cv.put(4, 22, CHAR)
    cv.put(5, 21, CHAR)
    cv.put(7, 21, CHAR)


def item_10(cv):
    """ボールの箱：ふたが横にずれて、中はからっぽ。前の面にボールの絵（中のボールはポケットにある）。
    リボンはほどいて、箱の手前にきれいにたたんである（2026-12-24）。金色だとコインに見えるのでピンク。"""
    cv.rect(5, 9, 24, 23, (120, 170, 220, 255))
    cv.rect(6, 9, 23, 11, (60, 80, 110, 255))      # からっぽの中（暗い）
    # 横にずらしたふた
    cv.rect(2, 3, 20, 6, (150, 196, 236, 255))
    # 前の面にかいてあるボールの絵
    for y in range(14, 20):
        for x in range(8, 14):
            if (x in (8, 13)) and (y in (14, 19)):
                continue
            cv.put(x, y, BALL_HI if (x, y) == (9, 15) else BALL)
    # たたんだリボン（折り返した輪が両はしに見え、まん中を結んである）
    cv.rect(15, 22, 30, 29, OUTLINE)
    cv.rect(16, 23, 29, 28, PINK)
    cv.hline(17, 28, 25, PINK_DK)      # 折り重なりの線
    cv.hline(17, 28, 27, PINK_DK)
    cv.rect(22, 22, 23, 29, PINK_DK)   # まん中の結び
    cv.rect(22, 23, 23, 24, PINK)
    for x, y in ((15, 22), (30, 22), (15, 29), (30, 29)):
        cv.put(x, y, (120, 170, 220, 255) if (x, y) == (15, 22) else (0, 0, 0, 0))
    for x, y in ((16, 23), (29, 23), (16, 28), (29, 28)):
        cv.put(x, y, OUTLINE)


def item_footprints(cv):
    """小さな足あと：黒こげの部屋の戸口から、すすの足あとが右へ左へふらふらと下へつづく。"""
    floor = (196, 188, 170, 255)
    cv.rect(3, 3, 28, 28, floor)
    cv.rect(3, 3, 28, 7, BLACK)        # 黒こげの部屋の戸口
    cv.rect(9, 3, 22, 7, CHAR)
    steps = [(14, 9), (18, 12), (12, 15), (17, 17), (21, 20), (15, 23), (19, 26)]
    for i, (x, y) in enumerate(steps):
        c = CHAR if i < 3 else (GRAY_DK if i < 5 else GRAY)   # 遠くなるほど、すすがうすくなる
        cv.rect(x, y, x + 1, y + 1, c)
        cv.put(x, y - 1, c)
        cv.put(x + 1, y + 2, c)


# id と絵。id は SO_ForgottenData の並び順（2026-12-03 に、だれかのノートを 8 番目に入れた。
# 2026-12-07 に、ボールの箱を 5 番目へ動かし、最後に小さな足あとを足した。2026-12-08 に、ボールの箱と所長の日誌を入れ替えた。関数名は古い番号のまま）。
ITEMS = {1: item_1, 2: item_2, 3: item_3, 4: item_10, 5: item_4,
         6: item_5, 7: item_6, 8: item_7, 9: item_note, 10: item_8, 11: item_9, 12: item_footprints}


def render(fn):
    cv = Canvas()
    fn(cv)
    cv.outline()
    return cv.img.resize((N * SCALE, N * SCALE), Image.NEAREST)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    tiles = []
    for index, fn in ITEMS.items():
        img = render(fn)
        img.save(OUT_DIR / f"forgotten_{index}.png")
        tiles.append(img)
    pad = 8
    size = N * SCALE
    sheet = Image.new("RGBA", (6 * (size + pad) + pad, 2 * (size + pad) + pad), (40, 44, 60, 255))
    for i, img in enumerate(tiles):
        sheet.alpha_composite(img, (pad + (i % 6) * (size + pad), pad + (i // 6) * (size + pad)))
    sheet.save(Path(__file__).resolve().parent / "_preview_forgotten.png")


if __name__ == "__main__":
    main()
