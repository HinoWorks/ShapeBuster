using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>ゾンビ図鑑の研究を進める条件で数えるもの。</summary>
public enum BestiaryCount
{
    /// <summary>倒した数。</summary>
    Kill = 0,
    /// <summary>ボールを当てた回数（倒せない石）。爆発・レーザー・毒は数えない。</summary>
    Hit = 1,
}

/// <summary>ゾンビ図鑑の研究で伸びる効果。値はアセットに保存されるので、途中に挟まず末尾に足す。</summary>
public enum BestiaryEffect
{
    None = 0,
    /// <summary>普通のゾンビへのダメージ（割合）。</summary>
    NormalDamage = 1,
    /// <summary>装甲の殻に当たったとき、本体に通るダメージ（割合）。</summary>
    ArmorPierce = 2,
    /// <summary>再生ゾンビの回復が始まるまでの時間（割合）。</summary>
    RegenDelay = 3,
    /// <summary>膨張ゾンビの爆発の範囲（割合）。</summary>
    BloatRadius = 4,
    /// <summary>分裂ゾンビの分かれた子の HP（割合で減らす）。</summary>
    SplitHp = 5,
    /// <summary>幽霊ゾンビが実体でいる時間（割合）。</summary>
    GhostSolid = 6,
    /// <summary>ガラスへのダメージ（割合）。</summary>
    GlassDamage = 7,
    /// <summary>宝箱の出やすさ（割合）。</summary>
    ChestWeight = 8,
    /// <summary>全ボールの攻撃力（割合）。</summary>
    AllDamage = 9,
    /// <summary>せっかちゾンビが下りるまでの時間（割合）。</summary>
    StepDelay = 10,
    /// <summary>くるりゾンビが向きを変えるまでの時間（割合）。</summary>
    SpinDelay = 11,
}

/// <summary>
/// ゾンビ図鑑の 1 項目。スプレッドシート Bestiary の列名とフィールド名をそろえる。
/// 配列は 1|4|15 のように区切る。count や effect は列挙名を書く。
/// </summary>
[Serializable]
public class BestiaryData
{
    public int id; //固定 ID。セーブもこの ID。雑魚は 1〜、ボスは形ごとに 101 ＋ bossIndex
    public string memo; //内部のメモ（画面には出さない）
    public bool boss; //ボス。研究も効果もなく、記録だけ残す
    public BestiaryCount count; //研究の条件で数えるもの
    public int baseCount; //研究の条件の基準数。Lv n の条件は baseCount × countRates[n-1]
    public int[] countRates; //Lv ごとの撃破数（当てた回数）の倍率。1|4|15|50|150
    public BestiaryEffect effect; //研究で伸びる効果
    public float perLevel; //1 Lv あたりの効果量。0.04 で +4%
    public ResourceType costResource = ResourceType.DD; //研究で払う資源の種類。列が無いか空なら DD
    public long[] costs; //Lv ごとの値段（costResource の数）。1|4|15|50|150

    /// <summary>研究できる最大の Lv。ボスは 0。</summary>
    public int MaxLevel
    {
        get
        {
            if (boss) return 0;
            int rates = countRates != null ? countRates.Length : 0;
            int prices = costs != null ? costs.Length : 0;
            return Mathf.Min(rates, prices);
        }
    }

    /// <summary>Lv level（1 始まり）を研究するのに要る数。</summary>
    public long Requirement(int level)
    {
        if (level < 1 || level > MaxLevel) return long.MaxValue;
        return (long)Mathf.Max(0, baseCount) * Mathf.Max(0, countRates[level - 1]);
    }

    /// <summary>Lv level（1 始まり）を研究する値段（costResource の数）。</summary>
    public long Cost(int level)
    {
        if (level < 1 || level > MaxLevel) return long.MaxValue;
        return Math.Max(0L, costs[level - 1]);
    }
}

/// <summary>
/// ゾンビ図鑑の項目の一覧。Resources/SO/SO_BestiaryData から読む。
/// 名前と観察日記は SO_Locale のキー（bestiary.&lt;id&gt;.name、bestiary.&lt;id&gt;.diary0〜diary5）。
/// </summary>
[CreateAssetMenu(menuName = "SO/BestiaryData")]
public class SO_BestiaryData : ScriptableObject
{
    public BestiaryData[] entries = Array.Empty<BestiaryData>();

    Dictionary<int, BestiaryData> map;

    public BestiaryData Find(int id)
    {
        if (map == null)
        {
            map = new Dictionary<int, BestiaryData>();
            if (entries != null)
            {
                foreach (var entry in entries)
                    if (entry != null) map[entry.id] = entry;
            }
        }
        map.TryGetValue(id, out var found);
        return found;
    }

    public void ApplyImported(BestiaryData[] imported)
    {
        if (imported == null || imported.Length == 0)
        {
            Debug.LogWarning("Bestiary シートが空なので、今の中身を残します。");
            return;
        }
        entries = imported;
        map = null;
    }

    void OnValidate()
    {
        map = null;
    }

    /// <summary>仕様書（LevelDesign/Bestiary.md）の仮の値で埋める。</summary>
    [ContextMenu("仕様書の初期値で埋める")]
    public void FillDefaults()
    {
        int[] rates = { 1, 4, 15, 50, 150 };
        // 値段は「DD で払うときの値」に、資源ごとの倍率を掛ける。AA は変換のレート（1000 AA で 1 DD）と同じ。
        long[] prices = { 1, 4, 15, 50, 150 };
        long Rate(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.AA: return 1000;
                case ResourceType.BB:
                case ResourceType.CC: return 100;
                case ResourceType.EE: return 10;
                default: return 1;
            }
        }
        // 払う資源は、その敵が落とすもの。何も落とさないガラスと石は DD。
        BestiaryData Mob(int id, string memo, int baseCount, BestiaryEffect effect, float perLevel, ResourceType resource, BestiaryCount count = BestiaryCount.Kill)
        {
            return new BestiaryData
            {
                id = id, memo = memo, count = count, baseCount = baseCount,
                countRates = (int[])rates.Clone(), effect = effect, perLevel = perLevel,
                costResource = resource, costs = Array.ConvertAll(prices, price => price * Rate(resource)),
            };
        }
        BestiaryData Boss(int id, string memo)
        {
            return new BestiaryData { id = id, memo = memo, boss = true, countRates = Array.Empty<int>(), costs = Array.Empty<long>() };
        }

        entries = new[]
        {
            Mob(1, "ゾンビ（正方形・縦長・横長）", 50, BestiaryEffect.NormalDamage, 0.04f, ResourceType.AA),
            Mob(2, "装甲ゾンビ", 20, BestiaryEffect.ArmorPierce, 0.05f, ResourceType.CC),
            Mob(3, "再生ゾンビ", 20, BestiaryEffect.RegenDelay, 0.10f, ResourceType.BB),
            Mob(4, "膨張ゾンビ", 20, BestiaryEffect.BloatRadius, 0.06f, ResourceType.AA),
            Mob(5, "分裂ゾンビ（分かれた子も）", 20, BestiaryEffect.SplitHp, 0.06f, ResourceType.EE),
            Mob(6, "幽霊ゾンビ", 5, BestiaryEffect.GhostSolid, 0.08f, ResourceType.EE),
            Mob(7, "ガラス", 5, BestiaryEffect.GlassDamage, 0.10f, ResourceType.DD),
            Mob(8, "宝箱", 5, BestiaryEffect.ChestWeight, 0.08f, ResourceType.AA),
            Mob(9, "石（当てた回数）", 100, BestiaryEffect.AllDamage, 0.01f, ResourceType.DD, BestiaryCount.Hit),
            Mob(10, "せっかちゾンビ", 20, BestiaryEffect.StepDelay, 0.10f, ResourceType.AA),
            Mob(11, "くるりゾンビ", 20, BestiaryEffect.SpinDelay, 0.10f, ResourceType.AA),
            Boss(101, "大ゾンビ・四角（段 0）"),
            Boss(120, "うろうろ・六角形（段 1）"),
            Boss(106, "大ゾンビ・十字（段 2）"),
            Boss(102, "甲羅・台形（段 3）"),
            Boss(121, "おとも・六角形（段 4）"),
            Boss(119, "シールド・菱形（段 5）"),
            Boss(103, "再生・菱形（段 6）"),
            Boss(118, "シールド・四角（段 7）"),
            Boss(114, "再生・砂時計（段 8）"),
            Boss(111, "甲羅・砂時計（段 9）"),
            Boss(116, "召喚・逆台形（段 10）"),
            Boss(117, "召喚・六角形（段 11）"),
            Boss(123, "継ぎはぎの王・王冠（段 12）"),
        };
        map = null;
    }
}
