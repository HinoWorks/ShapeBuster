using System;
using System.Collections.Generic;
using UnityEngine;

public enum SkillParamTarget
{
    None,
    Cursor,
    Player,
    Attack,
    Ball,
    Block
}

public enum SkillParamStat
{
    // == Common ==
    None = 0,

    // == Ball ==
    BallUnlock = 28, // 特殊ボールを解放。targetIndex はボム0、縦レーザー1、ヘビー2、横レーザー3、オービット4、クロス5、ポイズン6
    BallCount = 30, // ノーマル弾の本数
    BallSpeed = 31, // 全ボールの速さへの倍率。0.15 で +15%
    BallFlatDamage = 32, // ノーマル攻撃力への加算
    BallDamageRate = 35, // ノーマル攻撃力への倍率
    BallCritRate = 33, // ボールのクリティカル率
    BallCritDamage = 34, // クリティカル倍率への加算。素の2倍に足す
    BallChain = 36, // 1以上で、同じフライトの連続ヒットが次弾を強くする（1 ヒットごとに +10%、上限は BallChainCap）
    BallChainCap = 73, // 連撃の上限への加算。素の上限 50% に足す。0.1 で +10%
    BallBoss = 37, // ボスへの攻撃力倍率
    BallFirstAttack = 61, // まだダメージを受けていないブロックへの攻撃力倍率。0.2 で +20%
    BallLastAttack = 62, // 残りHPが25%以下のブロックへの攻撃力倍率
    BallFullStack = 63, // ボールを全部回収してから撃ったときの攻撃力倍率
    PowerAreaUnlock = 76, // 1Lv以上でパワーアップエリアが出る。値は、そこから撃ったボールの攻撃力への加算。0.3 で +30%
    PowerAreaPower = 77, // パワーアップエリアの効果への加算。0.1 で +10%
    BallCatch = 65, // 1以上で、発射エリアへ戻るボールをカーソルで触れると回収する

    // == Ball : 特殊弾 ==
    BallProc = 38, // 特殊弾の発生率への加算。targetIndex はボム0から
    BallRatio = 39, // 特殊弾の素の比率へ足す分。シートの baseDamageRate が 0.5 なら、0.5 で 100% になる
    BallExtra = 40, // その特殊弾の本数
    BallHeavySpeed = 41, // ヘビーの速さの割合への加算。素の30%に足す
    BallOrbitCount = 42, // オービットの周回の数

    // == Block ==
    BlockCompact = 29, // 1レベルで列を1つ増やす。ブロックの大きさは変えない
    BlockShrink = 64, // 未使用。1レベルで一辺6%縮小し、破壊資源は+12%。将来のスキル用
    BlockFallFast = 43, // ブロック下降を速くする割合。0.1 で +10%
    BlockHarvest = 44, // ブロックが落とすAへの倍率
    BlockDoubleDrop = 68, // ブロックが落とすAが2倍になる確率。0.1 で 10%
    BlockMagnet = 45, // 拾得半径への倍率
    BlockLinger = 46, // 1以上で、資源がデッドラインに残る
    RegenSpawn = 47, // 再生ブロックの生成重み。0.04 で通常群の4%
    ArmorSpawn = 48, // 壁ブロックの生成重み
    RegenDrop = 49, // 再生ブロックの固有ドロップへの加算
    ArmorDrop = 50, // 壁ブロックの固有ドロップへの加算
    ChestSpawn = 69, // 宝箱の生成重み。0.02 で通常群の2%。0 なら宝箱は出ない
    ChestReward = 70, // 宝箱が落とすAへの倍率。0.25 で +25%
    WallBoostInterval = 71, // 1Lv以上で壁の加速帯が出る。出る間隔（秒）＝ SO_BlockSession の wallBoostBaseInterval ＋ この値。短くするので負の値
    WallBoostPower = 72, // 加速帯で上がる速さへの加算。素の +60% に足す。0.1 で +10%
    WallBoostDamage = 78, // 加速帯で速くなっている間の攻撃力への倍率。0.1 で +10%
    EEDrop = 79, // 分裂・幽霊が落とすEEへの倍率。0.2 で +20%
    AADrop = 80, // 落とすAA全体（宝箱も）への倍率。BlockHarvest とは足さずに掛ける。0.1 で +10%

    // == Convert ==
    ConvertUnlock = 51, // 1以上で Convert タブを出す
    ConvertRate = 52, // 未使用。変換レートは固定で、速度だけが EE で上がる
    MilestoneUnlock = 60, // 1以上で Milestone タブを出す
    VaccineLabUnlock = 66, // 1以上でワクチンのタブを出す。FF で開く不穏な一本道の先にある
    BestiaryUnlock = 67, // 1以上でゾンビ図鑑のタブを出す
    ForgottenUnlock = 81, // 1以上で「わすれもの」のタブを出す。ワクチンを撒いたあとに出る「奥のかぎ」
    EndingForget = 82, // 9990「思い出さない」。取るとトゥルーエンド（EndingFlow）。わすれものを全部見つけると「奥のかぎ」の左に出る
    EndingRemember = 83, // 9991「思い出す」。警告 2 回のあとに取り、ゲームが落ちてバッドの道へ（EndingFlow）。「奥のかぎ」の右に出る

    // == Player ==
    GlassSpawnRate = 27, // 敵が1体出るときの、ガラスカプセルの出現率。0.05 で 5%
    TurretUnlock = 53, // 1以上で、左右の下に固定砲台が付く
    RowBeamUnlock = 54, // 1以上で、一番下の段へ横ビームを撃つ
    TurretDamage = 55, // タレット攻撃力への倍率。0.1 で +10%
    TurretFireRate = 56, // タレットの攻撃速度への倍率。間隔をこの割合だけ短くする
    TurretExtra = 57, // タレットが続けて撃つ追加弾
    RowBeamDamage = 58, // オートビーム攻撃力への倍率
    CollectorUnlock = 74, // 1以上で、資源を拾って回る自動回収機が出る
    CollectorSpeed = 75, // 自動回収機の速さへの倍率。0.2 で +20%
    RowBeamInterval = 59, // オートビームの攻撃間隔への倍率。この割合だけ間隔を短くする
}

[Serializable]
public class SkillTreeBase
{
    public int baseSkillIndex; //スキル定義の固定ID。SkillTreeUnit の baseSkillIndex と一致させる
    public string skillName; //翻訳が無いときの名前。表示は skill.{id}.name
    public string jpSkillName; //シートの [JP]skillName。読み込み後に skillName へ移す
    public Sprite icon; //スキルアイコン。空でもよい
    public int maxLevel = 1; //上限レベル。シートには持たず、読み込みで SkillCost シートの値段の入っている最後の段から入れる
    public string unit = "NA"; //表示単位。SkillBase の unit。% は100倍、Sec は秒、Count は整数。NA は数値を出さない
    public SkillParamTarget paramTarget; //効果の対象。SkillBase の paramTarget
    public int targetIndex; //SkillBase。ボールはボム0、縦レーザー1、ヘビー2、横レーザー3、オービット4、クロス5、ポイズン6
    public SkillParamStat paramStat; //効果。SkillBase の paramStat
    public float deltaValue; //SkillBase。1レベルあたりの変化量。間隔を短くする効果は負の値
}

[Serializable]
public class SkillTreeUnit
{
    public int skillTreeIndex; //配置ノードのID。段が違っても同じ値
    //public int baseSkillIndex;
    public int level; //この行が払う段。現在0なら次は1。0だけの行は全段で同じ値段
    public int maxLevel; //このスキルの上限。同じIDの行のうち最大を SkillTreeBase へ移す


    public int cost_AA;
    public int cost_BB;
    public int cost_CC;
    public int cost_DD;
    public int cost_EE;
    public int cost_FF;

    public int CostOf(ResourceType resourceType)
    {
        switch (resourceType)
        {
            case ResourceType.AA: return cost_AA;
            case ResourceType.BB: return cost_BB;
            case ResourceType.CC: return cost_CC;
            case ResourceType.DD: return cost_DD;
            case ResourceType.EE: return cost_EE;
            case ResourceType.FF: return cost_FF;
            default: return 0;
        }
    }

    public void SetCost(ResourceType resourceType, int cost)
    {
        switch (resourceType)
        {
            case ResourceType.AA: cost_AA = cost; break;
            case ResourceType.BB: cost_BB = cost; break;
            case ResourceType.CC: cost_CC = cost; break;
            case ResourceType.DD: cost_DD = cost; break;
            case ResourceType.EE: cost_EE = cost; break;
            case ResourceType.FF: cost_FF = cost; break;
        }
    }

    public ResourceCount[] ToResourceCounts()
    {
        return new[]
        {
            new ResourceCount { resourceType = ResourceType.AA, requiredCount = cost_AA },
            new ResourceCount { resourceType = ResourceType.BB, requiredCount = cost_BB },
            new ResourceCount { resourceType = ResourceType.CC, requiredCount = cost_CC },
            new ResourceCount { resourceType = ResourceType.DD, requiredCount = cost_DD },
            new ResourceCount { resourceType = ResourceType.EE, requiredCount = cost_EE },
            new ResourceCount { resourceType = ResourceType.FF, requiredCount = cost_FF },
        };
    }

    public ResourceCount[] CopyPositiveCosts()
    {
        var counts = ToResourceCounts();
        var costs = new List<ResourceCount>();
        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i].requiredCount <= 0) continue;
            costs.Add(counts[i]);
        }
        return costs.ToArray();
    }
}

[CreateAssetMenu(menuName = "SO/SkillTreeData")]
public class SO_SkillTreeData : ScriptableObject
{
    public SkillTreeBase[] skillTreeBases;
    public SkillTreeUnit[] skillTreeUnits;

    public SkillTreeUnit GetSkillTreeUnitData(int skillIndex)
    {
        if (skillTreeUnits == null) return null;
        SkillTreeUnit found = null;
        for (int i = 0; i < skillTreeUnits.Length; i++)
        {
            var unit = skillTreeUnits[i];
            if (unit == null || unit.skillTreeIndex != skillIndex) continue;
            if (found == null || unit.level < found.level)
                found = unit;
        }
        return found;
    }

    public SkillTreeUnit GetSkillTreeUnitCost(int skillIndex, int level)
    {
        if (skillTreeUnits == null) return null;

        SkillTreeUnit flat = null;
        bool hasRankedCost = false;
        for (int i = 0; i < skillTreeUnits.Length; i++)
        {
            var unit = skillTreeUnits[i];
            if (unit == null || unit.skillTreeIndex != skillIndex) continue;
            if (unit.level == level) return unit;
            if (unit.level > 0) hasRankedCost = true;
            else if (flat == null) flat = unit;
        }

        return hasRankedCost ? null : flat;
    }

    public SkillTreeBase GetSkillTreeBaseData(int refIndex)
    {
        if (skillTreeBases == null) return null;
        var data = Array.Find(skillTreeBases, basis => basis != null && basis.baseSkillIndex == refIndex);
        return data;
    }

    /// <summary>再取り込みで、シートにアイコン列が無いスキルのスプライトを残す。</summary>
    public void KeepIcons(SkillTreeBase[] incoming)
    {
        if (skillTreeBases == null || incoming == null) return;
        var icons = new Dictionary<int, Sprite>();
        for (int i = 0; i < skillTreeBases.Length; i++)
        {
            var basis = skillTreeBases[i];
            if (basis == null || basis.icon == null || icons.ContainsKey(basis.baseSkillIndex)) continue;
            icons[basis.baseSkillIndex] = basis.icon;
        }
        for (int i = 0; i < incoming.Length; i++)
        {
            var basis = incoming[i];
            if (basis == null || basis.icon != null) continue;
            if (icons.TryGetValue(basis.baseSkillIndex, out var icon))
                basis.icon = icon;
        }
    }

    public void ApplyImportedText()
    {
        if (skillTreeBases == null) return;
        for (int i = 0; i < skillTreeBases.Length; i++)
        {
            var basis = skillTreeBases[i];
            if (basis == null) continue;
            if (!string.IsNullOrEmpty(basis.jpSkillName))
                basis.skillName = basis.jpSkillName;
        }
    }

    public void DropOrphanUnits()
    {
        if (skillTreeUnits == null) return;
        var kept = new List<SkillTreeUnit>();
        for (int i = 0; i < skillTreeUnits.Length; i++)
        {
            var unit = skillTreeUnits[i];
            if (unit != null && HasBase(unit.skillTreeIndex))
                kept.Add(unit);
        }
        skillTreeUnits = kept.ToArray();
    }

    /// <summary>同じスキルの段のうち、最大の level と maxLevel を上限にする。SkillBase に maxLevel の列が残っていても使わない。</summary>
    public void ApplyLimitsFromUnits()
    {
        if (skillTreeBases == null || skillTreeUnits == null) return;
        for (int i = 0; i < skillTreeBases.Length; i++)
        {
            var basis = skillTreeBases[i];
            if (basis == null) continue;
            int max = 0;
            for (int u = 0; u < skillTreeUnits.Length; u++)
            {
                var unit = skillTreeUnits[u];
                if (unit == null || unit.skillTreeIndex != basis.baseSkillIndex) continue;
                if (unit.level > max) max = unit.level;
                if (unit.maxLevel > max) max = unit.maxLevel;
            }
            basis.maxLevel = Mathf.Max(1, max);
        }
    }

    /// <summary>
    /// SkillCost シート（1 スキル 1 行。資源を 1 つ選び、段の値段を Lv1, Lv2… と右へ並べる）を、段ごとの SkillTreeUnit に広げる。
    /// 上限レベルは、値段の入っている最後の段（Lv の列は左から詰めて書く）。見出しに skillTreeIndex と resource が無ければ null を返す。
    /// </summary>
    public static SkillTreeUnit[] UnitsFromCostSheet(List<string[]> rows)
    {
        if (rows == null || rows.Count == 0) return null;
        var head = rows[0];
        int idCol = -1, resCol = -1;
        var lvCols = new List<(int level, int col)>();
        for (int c = 0; c < head.Length; c++)
        {
            string h = head[c] != null ? head[c].Trim().Trim('﻿') : "";
            if (h == "skillTreeIndex") idCol = c;
            else if (h == "resource") resCol = c;
            else if (h.StartsWith("Lv") && int.TryParse(h.Substring(2), out int lv) && lv > 0)
                lvCols.Add((lv, c));
        }
        if (idCol < 0 || resCol < 0) return null;
        lvCols.Sort((a, b) => a.level.CompareTo(b.level));

        var units = new List<SkillTreeUnit>();
        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            if (!int.TryParse(Cell(row, idCol), out int id)) continue;
            if (!Enum.TryParse(Cell(row, resCol), true, out ResourceType res))
            {
                Debug.LogWarning($"SkillCost: {id} の resource「{Cell(row, resCol)}」が読めない。この行は飛ばす。");
                continue;
            }

            // 値段の入っている最後の段を上限にする
            int max = 0;
            foreach (var lc in lvCols)
                if (Cell(row, lc.col) != "") max = lc.level;
            if (max == 0)
            {
                Debug.LogWarning($"SkillCost: {id} に値段が 1 つも無い。");
                continue;
            }

            foreach (var lc in lvCols)
            {
                if (lc.level > max) break;
                string text = Cell(row, lc.col).Replace(",", "");
                if (!double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double cost))
                {
                    Debug.LogWarning($"SkillCost: {id} の Lv{lc.level} に値段が無い（Lv{max} まで値段があるので、この段は買えない）。");
                    continue;
                }
                var unit = new SkillTreeUnit { skillTreeIndex = id, level = lc.level, maxLevel = max };
                unit.SetCost(res, (int)Math.Round(cost));
                units.Add(unit);
            }
        }
        return units.ToArray();
    }

    static string Cell(string[] row, int col)
    {
        if (col < 0 || row == null || col >= row.Length || row[col] == null) return "";
        return row[col].Trim();
    }

    bool HasBase(int index)
    {
        if (skillTreeBases == null) return false;
        for (int i = 0; i < skillTreeBases.Length; i++)
        {
            var basis = skillTreeBases[i];
            if (basis != null && basis.baseSkillIndex == index)
                return true;
        }
        return false;
    }
}
