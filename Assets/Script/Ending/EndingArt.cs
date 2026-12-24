using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 復讐のツリー（バッドの道）の絵。Assets/Resources/Revenge/ から名前で読む（作り方は IconGen/revenge_icons.py）。
/// - icon_hate：にくしみ（段 14 の敵が落とす資源）
/// - icon_revenge_&lt;id&gt;：復讐のツリーのスキル（id は Revenge シートの id）
/// - boss_adult：段 14 のボス（人の顔）。リザルトの印に使う。Tools → ゾンビ図鑑 → アジトのボスの絵を書き出す で作る
/// 無いときは null を返す（呼ぶ側が代わりの絵を使う）。
/// </summary>
public static class EndingArt
{
    const string Folder = "Revenge/";

    static Sprite hate;
    static bool hateTried;
    static Sprite boss;
    static bool bossTried;
    static readonly Dictionary<int, Sprite> skills = new();

    public static Sprite Hate
    {
        get
        {
            if (!hateTried)
            {
                hateTried = true;
                hate = Resources.Load<Sprite>(Folder + "icon_hate");
            }
            return hate;
        }
    }

    public static Sprite Boss
    {
        get
        {
            if (!bossTried)
            {
                bossTried = true;
                boss = Resources.Load<Sprite>(Folder + "boss_adult");
            }
            return boss;
        }
    }

    public static Sprite Skill(int id)
    {
        if (skills.TryGetValue(id, out var sprite)) return sprite;
        sprite = Resources.Load<Sprite>(Folder + "icon_revenge_" + id);
        skills[id] = sprite;
        return sprite;
    }
}
