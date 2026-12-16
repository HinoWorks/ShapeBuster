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
}
