"""自動回収機（pf_Collector）のドット絵。体の絵の部品は skill_icons.py にあり、スキルのアイコンと同じ。

使い方：python3 IconGen/collector.py
  Assets/Prefab/Field に 24x24 の PNG を 4 枚書き出す（体 2 枚：目を開けた絵とまばたき、プロペラ 2 枚）。
  4 枚とも同じ位置に重ねる。1 ドット = 1/32 ユニット（タレットと同じ細かさ）。
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from skill_icons import Canvas, robot_body, robot_propeller  # noqa: E402

S = 24
OX, OY = 3, 5      # 体の左上


def save(name, draw):
    cv = Canvas()
    draw(cv)
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    cv.img.crop((0, 0, S, S)).save(os.path.join(root, "Assets/Prefab/Field", name))


def main():
    save("sp_Collector_body.png", lambda cv: robot_body(cv, OX, OY))
    save("sp_Collector_blink.png", lambda cv: robot_body(cv, OX, OY, blink=True))
    save("sp_Collector_prop0.png", lambda cv: robot_propeller(cv, OX, OY, 0))
    save("sp_Collector_prop1.png", lambda cv: robot_propeller(cv, OX, OY, 1))


if __name__ == "__main__":
    main()
