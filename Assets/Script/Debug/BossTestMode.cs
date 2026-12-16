using UnityEngine;

/// <summary>
/// ボスの確認用（Assets/Scenes/BossTest.unity）の設定。BossTestBoot が入れて、BlockSession などが読む。
/// Active でないときは、どれも本編に影響しない。
/// </summary>
public static class BossTestMode
{
    /// <summary>ボスの確認中。</summary>
    public static bool Active;
    /// <summary>出すボスの bossIndex（`LevelDesign/BossDesign.md` の 3 章）。</summary>
    public static int BossIndex;
    /// <summary>オンなら、ふつうの列も出す。オフなら、ボスだけ（召喚ボスが呼ぶ雑魚は出る）。</summary>
    public static bool SpawnRows;
    /// <summary>オンなら、ボスが画面のまん中まで下りたら、場の下降を止める。</summary>
    public static bool HoldBoss;
    /// <summary>オンなら、デッドラインに着いても負けない。</summary>
    public static bool NoFail;

    public static bool SkipRows => Active && !SpawnRows;

    // ---- 自分の強さ ----
    // OverridePlayer がオンなら、手持ちのボールと攻撃力を、セーブのスキルではなく下の値で決める（SkillTreeBonus が読む）。
    /// <summary>オンなら、自分の強さを下の値にする。</summary>
    public static bool OverridePlayer;
    /// <summary>普通のボールの数。</summary>
    public static int NormalBalls = 1;
    /// <summary>特殊なボールの数。BlockBallKind の番号（Bomb 1〜Poison 7）で引く。0 なら持っていない。</summary>
    public static readonly int[] SpecialBalls = new int[8];
    /// <summary>攻撃力のスキルの分を、スキルを全部最大まで取ったときに対する % で決める（100 で最大）。0 より小さいとセーブのまま。</summary>
    public static float PowerPercent = -1f;
    /// <summary>クリティカル率（0〜1）。0 より小さいとセーブのまま。</summary>
    public static float CritRate = -1f;

    public static bool Overrides => Active && OverridePlayer;

    /// <summary>特殊なボールの数。BossTest で強さを決めていないときは -1。</summary>
    public static int SpecialBallCount(BlockBallKind kind)
    {
        int i = (int)kind;
        if (!Overrides || i <= 0 || i >= SpecialBalls.Length) return -1;
        return Mathf.Max(0, SpecialBalls[i]);
    }
}
