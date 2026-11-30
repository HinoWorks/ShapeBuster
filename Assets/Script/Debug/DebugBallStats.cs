#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// デバッグ用。スキルツリーの画面の左下に、全ボール共通の今の値（スキル・マイルストーン・図鑑をすべて含む）を出す。
/// エディタと開発ビルドだけで動く。デバッグメニューの「ボールの値を表示」で消せる。
/// 計算はゲーム本体と同じプロパティを読む。ボールごとの比率や、ヘビーの速さなどは含めない。
/// </summary>
public class DebugBallStats : MonoBehaviour
{
    const string PrefKey = "debug_ballStats";
    const float RefreshInterval = 0.2f;

    readonly List<(string label, string value)> rows = new();
    float refreshAt;
    GUIStyle nameStyle;
    GUIStyle valueStyle;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) != 0;
        set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject(nameof(DebugBallStats));
        DontDestroyOnLoad(go);
        go.AddComponent<DebugBallStats>();
    }

    static bool Shown => UI_OutGameManager.Inst != null && UI_OutGameManager.Inst.IsSkillTreeShown && Enabled;

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !Shown) return;

        if (Time.unscaledTime >= refreshAt)
        {
            refreshAt = Time.unscaledTime + RefreshInterval;
            Refresh();
        }

        // 1080p を基準に、画面の高さに合わせて大きさを変える。
        float scale = Screen.height / 1080f;
        nameStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
        valueStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, wordWrap = false };
        nameStyle.fontSize = valueStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(20f * scale));
        nameStyle.normal.textColor = valueStyle.normal.textColor = Color.white;

        // 日本語と英数字で行の高さが違い、まとめて描くと左右がずれるので、1 行ずつ同じ高さで描く。
        float pad = 12f * scale;
        float line = 28f * scale;
        float width = 380f * scale;
        float height = line * rows.Count + pad * 2f;
        var box = new Rect(16f * scale, Screen.height - height - 16f * scale, width, height);

        var color = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = color;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = new Rect(box.x + pad, box.y + pad + line * i, box.width - pad * 2f, line);
            GUI.Label(row, rows[i].label, nameStyle);
            GUI.Label(row, rows[i].value, valueStyle);
        }
    }

    void Refresh()
    {
        rows.Clear();
        Add("[DEBUG] ボール共通", "");
        Add("攻撃力", SkillTreeBonus.CommonPower.ToString("0.##"));
        Add("スピード", BlockSession.BallSpeed(BlockBallKind.Normal, SOLoader.BallData != null ? SOLoader.BallData.Find(BlockBallKind.Normal) : null).ToString("0.##")
            + "（×" + SkillTreeBonus.BallSpeedScale.ToString("0.##") + "）");
        Add("クリティカル率", Percent(SkillTreeBonus.CritRate));
        Add("クリティカル倍率", "×" + SkillTreeBonus.CritScale.ToString("0.##"));
        Add("ボスへの倍率", "×" + SkillTreeBonus.BossScale.ToString("0.##"));
        Add("連撃の上限", SkillTreeBonus.ChainHits ? "+" + Percent(SkillTreeBonus.ChainCap) : "なし");
        Add("無傷の敵へ", "+" + Percent(SkillTreeBonus.FirstAttackRate));
        Add("残りHP 25%以下へ", "+" + Percent(SkillTreeBonus.LastAttackRate));
        Add("全弾発射のとき", "+" + Percent(SkillTreeBonus.FullStackRate));
        Add("エリアから発射のとき", "+" + Percent(SkillTreeBonus.PowerAreaRate));
        Add("加速帯で加速中のとき", "+" + Percent(SkillTreeBonus.WallBoostDamageRate));
        Add("発射間隔", MilestoneBonus.ShotInterval.ToString("0.###") + " 秒");
        Add("ノーマルの数", SkillTreeBonus.NormalBallCount.ToString());
    }

    void Add(string label, string value)
    {
        rows.Add((label, value));
    }

    static string Percent(float rate)
    {
        return (rate * 100f).ToString("0.#") + "%";
    }
}
#endif
