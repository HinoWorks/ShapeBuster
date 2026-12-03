"""横ビームの発射体（pf_RowEmitter）のドット絵の案。左の壁の外で上下に動き、右へ黄色い横ビームを撃つ。

使い方：python3 IconGen/row_emitter.py [出力フォルダ]
       python3 IconGen/row_emitter.py --game   … 採用した A 案を Assets/Prefab/Field に書き出す
  案ごとに 20x20 の PNG と、12 倍に拡大した見比べ用の _row_emitter_preview.png を出す。
  1 ドット = 1/32 ユニット（ブロックと同じ細かさ）。右向きに描く（回転しない）。
  右はしがフィールドの壁に沿い、本体は壁の外（左）へはみ出す。
"""
import math
import os
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from skill_icons import Canvas, HI  # noqa: E402
from turret import DOME, GUN, LENS, STEEL  # noqa: E402

S = 20
BEAM = {"hi": (255, 250, 190, 255), "base": (255, 229, 0, 255), "deep": (220, 170, 0, 255)}   # mat_RowBeam の黄色
HAZARD = (40, 40, 52, 255)
# A 案のドーム。タレットのオレンジと分けて、青緑にする（仮の発射体の色 (0.28, 0.42, 0.48) の系統）
TEAL = {"hi": (160, 240, 232, 255), "base": (62, 184, 186, 255), "shade": (40, 142, 156, 255), "deep": (26, 96, 116, 255)}
BODY = {"hi": (120, 150, 170, 255), "base": (80, 104, 124, 255), "deep": (50, 66, 84, 255)}


def rect(cv, x0, y0, x1, y1, pal):
    """四角。上と左が明るく、下と右が暗い。"""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            c = pal["hi"] if y == y0 or x == x0 else pal["deep"] if y == y1 or x == x1 else pal["base"]
            cv.put(x, y, c)


def rail(cv):
    """壁に付いたたてのレール（右はし。フィールドの壁の外側に沿う）。"""
    for y in range(1, 19):
        cv.put(16, y, STEEL["base"] if y % 4 else STEEL["deep"])
        cv.put(17, y, STEEL["hi"])


def slit(cv, y0, y1):
    """レールにあいたビームの出口（右はし、フィールドの側）。"""
    for y in range(y0, y1 + 1):
        cv.put(18, y, BEAM["hi"] if y in (y0 + 1, y1 - 1) or y1 - y0 < 3 else BEAM["base"])


def design_a(cv):
    """A 壁の見張り番：タレットと同じ形のドーム（色は青緑）を半分にして、壁の外へふくらませる。
    平らな側（右）にレンズの目があり、壁ごしにフィールドをのぞく。"""
    cx, cy, r = 16.0, 10.0, 8.0
    for y in range(S):
        for x in range(0, 16):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            if dx * dx + dy * dy <= r * r:
                light = (-dx * 0.4 - dy) / r
                c = TEAL["hi"] if light > 0.75 else TEAL["deep"] if light < -0.45 else TEAL["shade"] if light < 0.0 else TEAL["base"]
                cv.put(x, y, c)
    for y in range(S):                      # レンズの目（右寄り）
        for x in range(S):
            if math.hypot(x + 0.5 - 13.0, y + 0.5 - 10.0) <= 2.6 and x < 16:
                cv.put(x, y, LENS)
    for x, y in ((13, 9), (14, 9), (13, 10), (14, 10)):
        cv.put(x, y, BEAM["hi"] if (x, y) == (14, 9) else BEAM["base"])
    cv.put(11, 4, HI)
    rail(cv)
    slit(cv, 8, 11)


def design_b(cv):
    """B レールの照射機：外側に箱の本体。黄と黒の注意の帯。口は右へ細くなり、壁のレールで光る。"""
    rect(cv, 1, 4, 10, 15, BODY)
    for y in range(5, 15):                  # 注意の帯（ななめのしま）
        for x in (4, 5, 6):
            cv.put(x, y, BEAM["base"] if (x + y) % 4 < 2 else HAZARD)
    for i, (y0, y1) in enumerate(((5, 14), (6, 13), (7, 12), (7, 12), (7, 12))):
        x = 11 + i
        for y in range(y0, y1 + 1):
            cv.put(x, y, BODY["hi"] if y == y0 else BODY["deep"] if y == y1 else BODY["base"])
    cv.put(2, 5, HI)
    rail(cv)
    slit(cv, 7, 12)


def design_c(cv):
    """C 大きな懐中電灯：外側から壁のレールに差しこまれた懐中電灯。ビームはその明かり。"""
    rect(cv, 0, 7, 7, 12, BODY)             # 持ち手
    for y in range(7, 13):                  # 持ち手のすべり止め
        cv.put(2, y, BODY["deep"])
        cv.put(4, y, BODY["deep"])
    cv.put(6, 6, DOME["base"]); cv.put(5, 6, DOME["hi"])   # スイッチ
    for x in range(8, 15):                  # 頭（右へひろがる）
        k = x - 8
        y0, y1 = 6 - k // 2, 13 + k // 2
        for y in range(y0, y1 + 1):
            c = STEEL["hi"] if y == y0 else STEEL["deep"] if y == y1 else STEEL["base"]
            cv.put(x, y, c)
    for y in range(4, 16):                  # ガラス
        cv.put(15, y, BEAM["hi"] if 6 <= y <= 9 else BEAM["base"])
    rail(cv)
    slit(cv, 6, 13)


DESIGNS = {"A": design_a, "B": design_b, "C": design_c}


def render(fn):
    cv = Canvas()
    fn(cv)
    cv.outline()
    return cv.img.crop((0, 0, S, S))


# ゲームに入れる絵（採用した A 案）
GAME_FILE = "Assets/Prefab/Field/sp_RowEmitter.png"


def main():
    if len(sys.argv) > 1 and sys.argv[1] == "--game":
        root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
        render(design_a).save(os.path.join(root, GAME_FILE))
        return
    here = os.path.dirname(os.path.abspath(__file__))
    out_dir = sys.argv[1] if len(sys.argv) > 1 else here
    tiles = []
    for name, fn in DESIGNS.items():
        img = render(fn)
        img.save(os.path.join(out_dir, f"row_emitter_{name}.png"))
        tiles.append(img)
    scale, pad = 12, 12
    sheet = Image.new("RGBA", (len(tiles) * (S * scale + pad) + pad, S * scale + pad * 2), (40, 44, 60, 255))
    for i, img in enumerate(tiles):
        sheet.alpha_composite(img.resize((S * scale, S * scale), Image.NEAREST), (pad + i * (S * scale + pad), pad))
    sheet.save(os.path.join(out_dir, "_row_emitter_preview.png"))


if __name__ == "__main__":
    main()
