/// <summary>
/// 効果音の種類。SO_SoundData の項目と対応する。
/// 値はアセットに保存されるので、途中に挟まず末尾に足す。
/// </summary>
public enum SEType
{
    None = 0,

    // --- UI ---
    UI_Click = 1,
    UI_Hover = 2,
    UI_Cancel = 3,
    UI_Purchase = 4,
    UI_PurchaseMax = 5,
    UI_PopupOpen = 6,
    UI_Error = 7,

    // --- インゲーム ---
    BallLaunch = 100,
    BlockHit = 101,
    BlockHitCritical = 102,
    BlockBreak = 103,
    ArmorDeflect = 104,
    RegenHeal = 105,
    Explosion = 106,
    /// <summary>縦のレーザー。横は LaserRow、十字は LaserCross。</summary>
    Laser = 107,
    Poison = 108,
    ResourceCollect = 109,
    BossSpawn = 110,
    BossDefeat = 111,
    StageClear = 112,
    StageFail = 113,
    /// <summary>ガラスに当たった（割れていないとき）。</summary>
    GlassHit = 114,
    /// <summary>画面切り替えの幕が閉じ始めた。</summary>
    Transition = 115,
    /// <summary>横のレーザー。</summary>
    LaserRow = 116,
    /// <summary>斜め十字のレーザー。</summary>
    LaserCross = 117,
    /// <summary>宝箱に当たった（壊れていないとき）。</summary>
    ChestHit = 118,
    /// <summary>宝箱を壊した。</summary>
    ChestBreak = 119,
    /// <summary>F を押して発射場所が決まった。</summary>
    AimPin = 120,
    /// <summary>パワーアップエリアの中で発射場所が決まった（AimPin の代わりに鳴る）。</summary>
    AimPinPowerArea = 121,
    /// <summary>スキルを買って、隣のスキルが出てきた（1 つ出るごと）。</summary>
    UI_SkillReveal = 122,
    /// <summary>召喚ボスが、周りに雑魚を呼んだ（1 回ごと）。</summary>
    BossSummon = 123,
    /// <summary>もぐもぐボスが、ボールを食べた。</summary>
    BossEat = 124,
    /// <summary>もぐもぐボスが、食べたボールを吐き出した。</summary>
    BossSpit = 125,
    // 126 は使っていない（復讐のツリーの 1 つ取った音。スキルは 1 回で最大なので、127 にまとめた）。
    /// <summary>復讐のツリーでスキルを取った（普通のツリーの UI_Purchase とは分ける。スキルは 1 回で最大になるので、これだけ）。</summary>
    UI_RevengeLearnAll = 127,
    /// <summary>復讐のツリーで、スキルを取って次のノードが出てきた（1 つ出るごと。普通のツリーの UI_SkillReveal とは分ける）。</summary>
    UI_RevengeReveal = 128,
}

/// <summary>
/// BGM の場面。曲は場面によらず同じ一覧から流し続け、場面ごとに音量だけを変える。
/// 値はアセットに保存されるので、途中に挟まず末尾に足す。
/// </summary>
public enum BGMType
{
    None = 0,
    Title = 1,
    OutGame = 2,
    InGame = 3,
    Boss = 4,
    Result = 5,
}
