using System;

/// <summary>
/// 攻撃力のボーナス。ボールと、そのボールが起こす爆発・レーザー・毒に付く。
/// - 全弾・パワーアップエリア：発射したときに決まり、次に撃つまで変わらない。
/// - 加速：加速帯で速くなっている間だけ、当たったときに付く（BlockBall.Bonus）。
/// 倍率は SkillTreeBonus.StrikeScale で決める（全弾とエリアは足してから掛け、加速は別に掛ける）。
/// </summary>
[Flags]
public enum LaunchBonus
{
    None = 0,
    /// <summary>全弾：ボールが全部手元にあるときに撃った。</summary>
    FullStack = 1,
    /// <summary>パワーアップエリアの中から撃った。</summary>
    PowerArea = 2,
    /// <summary>加速帯で速くなっている間に当たった。</summary>
    WallBoost = 4,
}
