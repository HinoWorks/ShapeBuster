using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 落とす資源を、価値の違う塊に分ける。画面に出す数を減らすためのもので、合計は変えない。
/// 1 個の資源は、Small（5）以上なら小さな塊、Big（25）以上なら大きな塊の絵になる。
/// 数が足りないときは 1 個の価値をもっと上げるので、塊の中身は絵の数より多いことがある（少ないことはない）。
/// </summary>
public static class ResourceClump
{
    public const int Small = 5;
    public const int Big = 25;

    /// <summary>絵の段階。0 は 1 個、1 は小さな塊、2 は大きな塊。</summary>
    public static int TierOf(int value)
    {
        if (value >= Big) return 2;
        return value >= Small ? 1 : 0;
    }

    /// <summary>
    /// total を分けて、価値の高い順に into へ入れる。
    /// - total が keepSingles 以下なら、まとめない。
    /// - それより多ければ、25・5・1 を混ぜる（例：75 は 25 × 2、5 × 4、1 × 5）。
    /// - limit 個に収まらないときは、1 と 5 を減らす。それでも収まらなければ、limit 個に等しく分ける。
    /// 4 以下は塊にできないので、limit より多くなることがある。
    /// </summary>
    public static void Split(int total, int keepSingles, int limit, List<int> into)
    {
        into.Clear();
        if (total <= 0) return;

        limit = Mathf.Max(1, limit);
        if (total < Small || (total <= keepSingles && total <= limit))
        {
            Fill(into, 1, total);
            return;
        }

        // 大きな塊だけにならないよう、1 と 5 を少し多めに残す。
        int ones = total % Small;
        if (ones < 4 && total >= ones + Small)
            ones += Small;
        int rest = (total - ones) / Small;
        int ratio = Big / Small;
        int fives = rest % ratio;
        if (fives < 2 && rest >= fives + ratio)
            fives += ratio;
        int bigs = (rest - fives) / ratio;

        if (ones + fives + bigs > limit)
        {
            ones = total % Small;
            rest = total / Small;
            fives = rest % ratio;
            bigs = rest / ratio;
        }

        if (ones + fives + bigs <= limit)
        {
            Fill(into, Big, bigs);
            Fill(into, Small, fives);
            Fill(into, 1, ones);
            return;
        }

        int count = Mathf.Clamp(limit, 1, total / Small);
        int each = total / count;
        int extra = total % count;
        Fill(into, each + 1, extra);
        Fill(into, each, count - extra);
    }

    /// <summary>今、場に active 個あるとき、1 体から出してよい数。soft を超えると減っていき、max で 1 個になる。</summary>
    public static int LimitFor(int active, int dropMax, int soft, int max)
    {
        dropMax = Mathf.Max(1, dropMax);
        if (active <= soft) return dropMax;
        float t = Mathf.Clamp01((active - soft) / (float)Mathf.Max(1, max - soft));
        return Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(dropMax, 1f, t)));
    }

    static void Fill(List<int> into, int value, int count)
    {
        for (int i = 0; i < count; i++)
            into.Add(value);
    }
}
