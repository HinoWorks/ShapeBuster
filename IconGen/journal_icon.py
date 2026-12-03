"""図鑑の「にっき」のカードの絵（子供のノート）を書き出す。

python3 IconGen/journal_icon.py
→ Assets/Resources/Bestiary/bestiary_journal.png（128 × 128。32 × 32 のドットを 4 倍）
"""
from pathlib import Path
from PIL import Image

N = 32
SCALE = 4
OUT = Path(__file__).resolve().parent.parent / "Assets/Resources/Bestiary/bestiary_journal.png"

COVER = (236, 170, 74, 255)       # 表紙（クレヨンのオレンジ）
COVER_DARK = (190, 120, 50, 255)
OUTLINE = (70, 45, 30, 255)
PAGE = (250, 244, 228, 255)
LABEL = (255, 252, 240, 255)
LINE = (170, 160, 140, 255)
RING = (150, 150, 160, 255)
BALL = (225, 80, 80, 255)
BALL_HI = (255, 170, 160, 255)
LEAF = (110, 190, 110, 255)


def main():
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    px = img.load()

    def rect(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                px[x, y] = c

    # 少し傾けずに置いた、リングのノート。右にページの厚み。
    rect(7, 4, 26, 28, OUTLINE)
    rect(8, 5, 25, 27, PAGE)              # ページの厚み
    rect(6, 3, 24, 27, OUTLINE)
    rect(7, 4, 23, 26, COVER)
    rect(7, 24, 23, 26, COVER_DARK)       # 下の影
    # 名前を書くラベル
    rect(10, 8, 21, 14, OUTLINE)
    rect(11, 9, 20, 13, LABEL)
    for x in range(12, 20):
        px[x, 11] = LINE                  # 書きかけの線
    # リング
    for y in (6, 10, 14, 18, 22):
        px[5, y] = RING
        px[6, y] = RING
        px[7, y] = OUTLINE
    # 表紙のボールの落書き
    for (x, y) in [(15, 18), (16, 18), (17, 18), (14, 19), (15, 19), (16, 19), (17, 19), (18, 19),
                   (14, 20), (15, 20), (16, 20), (17, 20), (18, 20), (15, 21), (16, 21), (17, 21)]:
        px[x, y] = BALL
    px[15, 19] = BALL_HI
    # 小さな葉っぱ（そのあとの緑）
    px[20, 21] = LEAF
    px[21, 20] = LEAF
    px[21, 21] = LEAF

    img = img.resize((N * SCALE, N * SCALE), Image.NEAREST)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    img.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
