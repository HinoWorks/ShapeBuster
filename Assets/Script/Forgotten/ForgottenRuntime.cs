using System;
using UniRx;
using UnityEngine;

/// <summary>
/// わすれもの（研究所の奥で、真相を匂わせる物を集める）の進み具合。物は SO_ForgottenData の並び順に 1 つずつ見つかる。
/// 値段が 0 の物はタブを開いたときから見つかっていて、AllSkills の物はスキルをすべて取ると見つかる。ほかは資源を払って調べる。
/// セーブには「資源を払って調べた数」と「詳細を開いた数」だけを残し、見つかった数は毎回そこから数える。
/// SaveLoader が起動時に読み込む。仕様は LevelDesign/TrueStory.md。
/// </summary>
public static class ForgottenRuntime
{
    /// <summary>物の絵（Resources からの道すじ。後ろに id を付ける）。</summary>
    public const string PortraitPath = "Forgotten/forgotten_";

    static int searched;
    static int seen;
    static int editVersion;
    static int savedVersion;
    static readonly Subject<Unit> changed = new();

    public static IObservable<Unit> Changed => changed;
    public static int EditVersion => editVersion;
    public static bool IsDirty => editVersion != savedVersion;

    /// <summary>「わすれもの」のタブを出すか（スキルツリーの「奥のかぎ」）。</summary>
    public static bool Unlocked => SkillTreeBonus.ForgottenUnlocked;

    /// <summary>物の数。</summary>
    public static int Count => SOLoader.ForgottenData != null ? SOLoader.ForgottenData.Count : 0;

    public static ForgottenItem Item(int index) => SOLoader.ForgottenData != null ? SOLoader.ForgottenData.Get(index) : null;

    /// <summary>
    /// 見つかった物の数。調べた数から始めて、値段 0 の物と、条件を満たした AllSkills の物を順に足す。
    /// 並び順のとおりにしか見つからないので、途中に見つからない物があれば、そこで止まる。
    /// </summary>
    public static int FoundCount
    {
        get
        {
            if (!Unlocked) return 0;
            int count = Count;
            int found = Mathf.Clamp(searched, 0, count);
            while (found < count)
            {
                var item = Item(found);
                if (item == null) break;
                if (item.Free || (item.condition == ForgottenCondition.AllSkills && AllSkillsLearned))
                    found++;
                else
                    break;
            }
            return found;
        }
    }

    /// <summary>次に見つかる物（もう全部見つかっていれば null）。</summary>
    public static ForgottenItem NextItem => Item(FoundCount);

    /// <summary>まだ詳細を開いていない物がある（タブとカードの「NEW」）。</summary>
    public static bool HasUnseen => FoundCount > seen;

    /// <summary>index 番目の物の「NEW」を出すか。</summary>
    public static bool IsUnseen(int index) => index >= seen && index < FoundCount;

    /// <summary>
    /// スキルツリーのスキルを、すべて上限まで取った。並べてあるノード（UI_SkillTreeUnit）のレベルで見る。
    /// ノードのレベルは、アウトゲームに入ってノードを読み直したあとに入る。
    /// </summary>
    public static bool AllSkillsLearned
    {
        get
        {
            var outGame = UI_OutGameManager.Inst;
            var tree = outGame != null ? outGame.UI_SkillTreeManager : null;
            var units = tree != null ? tree.skillTreeUnits : null;
            if (units == null || units.Length == 0) return false;
            int counted = 0;
            foreach (var unit in units)
            {
                // データの無いノード（シートから消したスキル）は数えない。
                if (unit == null || unit.skillTree == null || unit.skillTreeUnit == null) continue;
                // 思い出す／思い出さない（9990・9991）は、わすれものを全部見つけたあとに出る選択なので数えない。
                var stat = unit.skillTree.paramStat;
                if (stat == SkillParamStat.EndingForget || stat == SkillParamStat.EndingRemember) continue;
                counted++;
                if (unit.level < Mathf.Max(1, unit.skillTree.maxLevel)) return false;
            }
            return counted > 0;
        }
    }

    /// <summary>次の物を資源を払って調べられる。</summary>
    public static bool CanSearch()
    {
        var item = NextItem;
        if (!Unlocked || item == null || item.condition != ForgottenCondition.Cost || item.cost <= 0) return false;
        return StaticManager.IsResourceEnough(item.costResource, (int)Math.Min(item.cost, int.MaxValue));
    }

    /// <summary>資源を払って、次の物を見つける。</summary>
    public static bool TrySearch()
    {
        ConvertMine.Flush();
        if (!CanSearch() || SaveLoader.Inst == null) return false;

        int index = FoundCount;
        var item = Item(index);
        SaveLoader.Inst.Request_SaveResource(item.costResource, -item.cost);
        searched = index + 1;
        Touch();
        return true;
    }

    /// <summary>index 番目の物の詳細を開いた。そこまでの物を見たことにする（「NEW」を消す）。</summary>
    public static void MarkSeen(int index)
    {
        int next = Mathf.Min(index + 1, FoundCount);
        if (seen >= next) return;
        seen = next;
        Touch();
    }

    static void Touch()
    {
        editVersion++;
        changed.OnNext(Unit.Default);
        Flush();
    }

    #region -- 保存 --
    public static void Flush()
    {
        if (SaveLoader.Inst != null)
            SaveLoader.Inst.Request_SaveForgotten();
    }

    public static void Replace(ForgottenSave save)
    {
        searched = save != null ? Mathf.Max(0, save.searched) : 0;
        seen = save != null ? Mathf.Max(0, save.seen) : 0;
        editVersion = 0;
        savedVersion = 0;
    }

    public static ForgottenSave Capture()
    {
        return new ForgottenSave { searched = searched, seen = seen };
    }

    public static void MarkSaved(int version)
    {
        savedVersion = version;
    }
    #endregion

    /// <summary>試すとき用（デバッグメニューから使う）。調べた数と開いた数を直接決めて保存する。</summary>
    public static void DebugSet(int newSearched, int newSeen)
    {
        searched = Mathf.Max(0, newSearched);
        seen = Mathf.Max(0, newSeen);
        Touch();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        searched = 0;
        seen = 0;
        editVersion = 0;
        savedVersion = 0;
    }
}

/// <summary>わすれもののセーブ。Easy Save 3 で書く。</summary>
[Serializable]
public class ForgottenSave
{
    /// <summary>資源を払って調べて、見つけた物の数（並び順の先頭から。値段 0 の物も含めて数える）。</summary>
    public int searched;
    /// <summary>詳細を開いて「NEW」を消した物の数。</summary>
    public int seen;
}
