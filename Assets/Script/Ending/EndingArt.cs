using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 復讐のツリー（バッドの道）の絵。Assets/Resources/Revenge/ から名前で読む（作り方は IconGen/revenge_icons.py）。
/// - icon_hate：にくしみ（段 14 の敵が落とす資源）
/// - icon_revenge_&lt;id&gt;：復讐のツリーのスキル（id は Revenge シートの id）
/// 無いときは null を返す（呼ぶ側が代わりの絵を使う）。
/// </summary>
public static class EndingArt
{
    const string Folder = "Revenge/";

    static Sprite hate;
    static bool hateTried;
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

    public static Sprite Skill(int id)
    {
        if (skills.TryGetValue(id, out var sprite)) return sprite;
        sprite = Resources.Load<Sprite>(Folder + "icon_revenge_" + id);
        skills[id] = sprite;
        return sprite;
    }
}
