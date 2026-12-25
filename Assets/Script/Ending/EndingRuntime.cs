using System;
using UniRx;
using UnityEngine;

/// <summary>思い出す／思い出さないの、どちらを選んだか。</summary>
public enum EndingRoute
{
    /// <summary>まだ選んでいない（わすれものを全部見つけても、選ぶまではここ）。</summary>
    None = 0,
    /// <summary>9990「思い出さない」。トゥルーエンド。</summary>
    Forget = 1,
    /// <summary>9991「思い出す」。バッドの道（段 14・裏スキルツリー）。</summary>
    Remember = 2,
}

/// <summary>裏スキルツリーのスキルの効果。どれも段 14（アジト）の中だけで効く。</summary>
public enum RevengeStat
{
    None = 0,
    /// <summary>ワクチン①：人をきずつけることを許す。取るまでは攻撃力が NoHurtScale 倍しか出ない。</summary>
    VaccineHurt = 1,
    /// <summary>ワクチン②：ゾンビになる前の状態に戻す。取るまでは、倒したボスがよみがえる。</summary>
    VaccineMortal = 2,
    /// <summary>攻撃力への倍率の加算。1 で +100%。</summary>
    Damage = 3,
    /// <summary>ノーマル弾の本数への加算。</summary>
    BallCount = 4,
    /// <summary>新しい資源の集まりへの倍率の加算。0.5 で +50%。</summary>
    Gain = 5,
    /// <summary>クリティカル率への加算。0.2 で +20%。</summary>
    Crit = 6,
    /// <summary>ボールの速さへの倍率の加算。0.2 で +20%。</summary>
    Speed = 7,
    /// <summary>ボスへの攻撃力への倍率の加算。1 で +100%。</summary>
    BossDamage = 8,
}

/// <summary>
/// 裏スキルツリーの 1 つのスキル。普通のスキルツリーと同じく、マス目の上に置き、前提のスキル（parent）を取ると出てくる。
/// </summary>
[Serializable]
public class RevengeSkill
{
    public int id;
    public RevengeStat stat;
    public float value;
    /// <summary>取るのに払う新しい資源。</summary>
    public long cost;
    /// <summary>名前（日本語）。Locale の revenge.&lt;id&gt;.name が無いときに出す。</summary>
    public string jaName;
    /// <summary>説明（日本語）。Locale の revenge.&lt;id&gt;.desc が無いときに出す。</summary>
    public string jaDesc;
    /// <summary>マス目の位置（根のワクチン①が 0,0。右と上がプラス）。</summary>
    public int x;
    public int y;
    /// <summary>前提のスキルの id。0 なら根（最初から出ている）。</summary>
    public int parent;
    /// <summary>ほかのスキルを全部取ると出てくる（ワクチン②。普通のツリーの下の一本道の先と同じ扱い）。</summary>
    public bool needsAll;

    public bool IsVaccine => stat == RevengeStat.VaccineHurt || stat == RevengeStat.VaccineMortal;
    public string Name => Loc.Content("revenge." + id + ".name", jaName);
    public string Desc => Loc.Content("revenge." + id + ".desc", jaDesc);
}

/// <summary>
/// 結末の分岐（思い出す／思い出さない）と、バッドの道の進み具合。仕様は LevelDesign/TrueStory.md の 11 章。
/// - どちらを選んだか（route）。選ぶのはスキルツリーの 9990・9991（EndingFlow）。
/// - バッドの道の中身：新しい資源（Hate）と、裏スキルツリー（ワクチン 2 つを含む一本道）。どちらもここだけで持つ。
/// - 見た結末（trueSeen・badSeen）。「選んだ日に戻る」でも消さない（ボタンと実績に使う）。
/// 「選んだ日に戻る」（Restore）は、選ぶ前の状態へ戻す。結末に関わるもの（ここの中身と 9990・9991 のレベル）だけを戻し、
/// 本編の資源やスキルはそのまま残す（シーンを読み直さずに済み、結末のあとに遊んだ分も失わない）。
/// SaveLoader が起動時に読み込む。変わったら保存する。
/// </summary>
public static class EndingRuntime
{
    /// <summary>選択のノード（スキルツリー）。9007「奥のかぎ」の左右に置く。</summary>
    public const int ForgetSkillIndex = 9990;
    public const int RememberSkillIndex = 9991;
    /// <summary>復讐の段（段 14）の stageIndex。ステージ選択は 0 から数えるので、画面では「13」と出る。</summary>
    public const int RevengeStageIndex = 13;
    /// <summary>ワクチン①を取るまでの攻撃力の倍率（当ててもにこにこしている）。</summary>
    public const float NoHurtScale = 0.1f;

    /// <summary>
    /// 裏スキルツリーの中身（仮の値。値段と効果は、遊んで 30 分くらいになるように直す）。
    /// 普通のスキルツリーと同じく、根から上・左・右の 3 方向へ広がる（2026-12-20 に一本道から変えた）。
    /// - 根：ワクチン①（これを取るまで、ほとんど攻撃が効かない）
    /// - 上：攻撃（攻撃力・クリティカル・ボス）。途中で左右に分かれる
    /// - 右：ボール（ボールの数・速さ）
    /// - 左：にくしみ（集まりを増やす）
    /// - 下：ワクチン②。ほかを全部取ると出てくる（元の薬を「きずつけなくなる」→「死んだ人がもどる」の順にほどく）
    /// 並び順は id 順のまま変えない（取ったものはこの順の番号で覚える。一本道のときのセーブは「先頭から何個」で読み替える）。
    /// 値はスプレッドシートの Revenge シートで管理する（SO_RevengeData）。ここにあるのは、アセットが無いときに使う元の値と、Locale に無いときに出す日本語。
    /// </summary>
    public static RevengeSkill[] Skills
    {
        get
        {
            var data = SOLoader.RevengeData;
            return data != null && data.IsValid ? data.skills : DefaultSkills;
        }
    }

    public static readonly RevengeSkill[] DefaultSkills =
    {
        new RevengeSkill { id = 1, stat = RevengeStat.VaccineHurt, value = 1f, cost = 15, x = 0, y = 0, parent = 0,
            jaName = "復讐のワクチン", jaDesc = "あの大人たちは当ててもにこにこしている。\n自分に打つ。もうやさしくしなくていい。" },
        new RevengeSkill { id = 2, stat = RevengeStat.Damage, value = 1f, cost = 40, x = 0, y = 1, parent = 1,
            jaName = "復讐の形", jaDesc = "攻撃力 +100%" },
        new RevengeSkill { id = 3, stat = RevengeStat.BallCount, value = 2f, cost = 70, x = 1, y = 0, parent = 1,
            jaName = "敵意", jaDesc = "ボール +2" },
        new RevengeSkill { id = 4, stat = RevengeStat.Gain, value = 0.5f, cost = 100, x = -1, y = 0, parent = 1,
            jaName = "恨み", jaDesc = "にくしみ +50%" },
        new RevengeSkill { id = 5, stat = RevengeStat.Damage, value = 1f, cost = 140, x = 0, y = 2, parent = 2,
            jaName = "怒り", jaDesc = "攻撃力 +100%" },
        new RevengeSkill { id = 6, stat = RevengeStat.Crit, value = 0.2f, cost = 180, x = -1, y = 3, parent = 5,
            jaName = "報い", jaDesc = "クリティカル率 +20%" },
        new RevengeSkill { id = 7, stat = RevengeStat.Speed, value = 0.2f, cost = 230, x = 2, y = 0, parent = 3,
            jaName = "牙", jaDesc = "ボールの速さ +20%" },
        new RevengeSkill { id = 8, stat = RevengeStat.BossDamage, value = 1f, cost = 290, x = 1, y = 3, parent = 5,
            jaName = "呪い", jaDesc = "ボスへの攻撃力 +100%" },
        new RevengeSkill { id = 9, stat = RevengeStat.Damage, value = 1.5f, cost = 360, x = -2, y = 3, parent = 6,
            jaName = "仕返し", jaDesc = "攻撃力 +150%" },
        new RevengeSkill { id = 10, stat = RevengeStat.BallCount, value = 3f, cost = 440, x = 3, y = 0, parent = 7,
            jaName = "執念", jaDesc = "ボール +3" },
        new RevengeSkill { id = 11, stat = RevengeStat.Damage, value = 2f, cost = 530, x = 2, y = 3, parent = 8,
            jaName = "憎しみ", jaDesc = "攻撃力 +200%" },
        new RevengeSkill { id = 12, stat = RevengeStat.VaccineMortal, value = 1f, cost = 650, x = 0, y = -1, parent = 1, needsAll = true,
            jaName = "元にもどす薬", jaDesc = "アジトに撒く。\nあの大人たちはゾンビになる前にもどる。\n町には使わない。\nお母さんがいなくなってしまうから。" },
        new RevengeSkill { id = 13, stat = RevengeStat.Gain, value = 0.5f, cost = 200, x = -2, y = 0, parent = 4,
            jaName = "妬み", jaDesc = "にくしみ +50%" },
        new RevengeSkill { id = 14, stat = RevengeStat.Gain, value = 1f, cost = 400, x = -3, y = 0, parent = 13,
            jaName = "怨念", jaDesc = "にくしみ +100%" },
    };

    static EndingRoute route;
    static bool revengeCleared;
    static bool trueSeen;
    static bool badSeen;
    static long hate;
    /// <summary>取った裏スキル（Skills の並びの番号のビット）。</summary>
    static int learned;
    static int editVersion;
    static int savedVersion;
    static readonly Subject<Unit> changed = new();

    public static IObservable<Unit> Changed => changed;
    public static int EditVersion => editVersion;
    public static bool IsDirty => editVersion != savedVersion;

    public static EndingRoute Route => route;
    /// <summary>思い出すを選んだ（タイトルのひび、BGM なし、段 14 と裏スキルツリーが開く）。</summary>
    public static bool Remembered => route == EndingRoute.Remember;
    /// <summary>段 14 を攻略して、バッドエンドを見た（今の道で）。</summary>
    public static bool RevengeCleared => revengeCleared;
    /// <summary>トゥルーエンドを見たことがある（選んだ日に戻っても残る）。</summary>
    public static bool TrueSeen => trueSeen;
    /// <summary>バッドエンドを見たことがある（選んだ日に戻っても残る）。</summary>
    public static bool BadSeen => badSeen;
    /// <summary>新しい資源（名前は未定。仮に「にくしみ」）。段 14 でだけ手に入る。</summary>
    public static long Hate => hate;
    public static int LearnedMask => learned;
    public static int AllMask => (1 << Skills.Length) - 1;
    public static int LearnedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Skills.Length; i++)
                if (IsLearned(i)) count++;
            return count;
        }
    }

    /// <summary>段 14 を選べる（思い出したあと。バッドエンドのあとも、空の段として選べる）。</summary>
    public static bool RevengeOpen => Remembered;
    /// <summary>バッドエンドのあとの段 14：何も生成しない。</summary>
    public static bool RevengeEmpty => Remembered && revengeCleared;
    /// <summary>空のアジトにいる。だれも出てこず、しばらくすると自動でもどる（EndingHud）。リザルトは出さない（GameWatcher）。</summary>
    public static bool InEmptyRevengeStage => RevengeEmpty && InRevengeStage;
    /// <summary>この道の結末を見た（メインメニューに「選んだ日に戻る」を出す）。</summary>
    public static bool CanRestore => (route == EndingRoute.Forget && trueSeen) || (route == EndingRoute.Remember && revengeCleared);

    /// <summary>今、段 14 を遊んでいる。</summary>
    /// <summary>
    /// 段 14 が選ばれている（インゲームに入る前の準備中も含む）。敵の見た目（BlockPiece.AdultMode）に使う。
    /// 準備中に生まれた敵も、はじめから大人の見た目にするため、InRevengeStage とは分けてある。
    /// </summary>
    public static bool RevengeStageSelected
    {
        get
        {
            var time = StageTimeManager.Inst;
            return Remembered && time != null && time.StageIndex == RevengeStageIndex;
        }
    }

    public static bool InRevengeStage
    {
        get
        {
            if (!Remembered) return false;
            var time = StageTimeManager.Inst;
            return time != null && time.activeStageIndex == RevengeStageIndex
                && GameWatcher.Inst != null && IsInGame(GameWatcher.Inst.currentGameState);
        }
    }

    static bool IsInGame(GameStateType state)
    {
        return state == GameStateType.InGame_Ready || state == GameStateType.InGame || state == GameStateType.InGame_End;
    }

    #region -- 裏スキルツリー --
    public static bool IsLearned(int index) => index >= 0 && index < Skills.Length && (learned & (1 << index)) != 0;

    static int IndexOf(int id)
    {
        for (int i = 0; i < Skills.Length; i++)
            if (Skills[i].id == id) return i;
        return -1;
    }

    /// <summary>前提のスキルの番号（根なら -1）。</summary>
    public static int ParentIndex(int index) => index >= 0 && index < Skills.Length ? IndexOf(Skills[index].parent) : -1;

    /// <summary>ツリーに出ている（取った、または前提を取ってある）。普通のツリーと同じく、出ていないノードは見せない。</summary>
    public static bool IsVisible(int index)
    {
        if (index < 0 || index >= Skills.Length) return false;
        if (IsLearned(index)) return true;
        var skill = Skills[index];
        if (skill.needsAll && (learned | (1 << index)) != AllMask) return false;
        int parent = ParentIndex(index);
        return parent < 0 || IsLearned(parent);
    }

    /// <summary>今取れる（出ていて、まだ取っていない）。にくしみが足りるかは見ない。</summary>
    public static bool IsLearnable(int index) => Remembered && !revengeCleared && IsVisible(index) && !IsLearned(index);

    public static bool CanLearn(int index) => IsLearnable(index) && hate >= Skills[index].cost;

    /// <summary>新しい資源を払って、スキルを取る。</summary>
    public static bool TryLearn(int index)
    {
        if (!CanLearn(index)) return false;
        hate -= Skills[index].cost;
        learned |= 1 << index;
        Touch();
        return true;
    }

    /// <summary>にくしみが足りていて、今取れるスキルがある。</summary>
    public static bool AnyLearnable()
    {
        for (int i = 0; i < Skills.Length; i++)
            if (CanLearn(i)) return true;
        return false;
    }

    static float Sum(RevengeStat stat)
    {
        float total = 0f;
        for (int i = 0; i < Skills.Length; i++)
        {
            if (IsLearned(i) && Skills[i].stat == stat) total += Skills[i].value;
        }
        return total;
    }

    static bool Has(RevengeStat stat) => Sum(stat) > 0f;

    public static bool HurtAllowed => Has(RevengeStat.VaccineHurt);
    public static bool Mortal => Has(RevengeStat.VaccineMortal);

    /// <summary>段 14 で、当たったときのダメージに掛ける倍率。段 14 の外では 1。</summary>
    public static float StrikeScale(bool boss)
    {
        if (!InRevengeStage) return 1f;
        float scale = HurtAllowed ? 1f : NoHurtScale;
        scale *= 1f + Sum(RevengeStat.Damage);
        if (boss)
            scale *= 1f + Sum(RevengeStat.BossDamage);
        return scale;
    }

    /// <summary>段 14 で増えるノーマル弾の本数。段 14 の外では 0。</summary>
    public static int ExtraBalls => InRevengeStage ? Mathf.RoundToInt(Sum(RevengeStat.BallCount)) : 0;
    /// <summary>段 14 で足すクリティカル率。</summary>
    public static float ExtraCrit => InRevengeStage ? Sum(RevengeStat.Crit) : 0f;
    /// <summary>段 14 で足すボールの速さの倍率。</summary>
    public static float ExtraSpeed => InRevengeStage ? Sum(RevengeStat.Speed) : 0f;

    /// <summary>段 14 で、倒したボスをよみがえらせる（ワクチン②を取るまで）。</summary>
    public static bool BossRevives => InRevengeStage && !Mortal;
    #endregion

    #region -- 段 14（アジト） --
    static StageData revengeStage;

    /// <summary>
    /// 段 14 の値。シート（Stage）には置かず、ここで持つ（シートの 13 段の読み込みと、キャンペーンの段数を変えないため）。
    /// 値は仮。段 13（stageIndex 12）を元に、HP を高くした。下りる速さとボスが出る時間は段 13 と同じ（にこにこしたまま、反撃しない）。
    /// 敵は「大人たち」の 1 種類だけ（装甲・再生などの性質は持たせず、形の違いだけ）。見た目は BlockPiece.AdultMode。
    /// ボスも、反撃しない大ゾンビ（bossIndex 0、4×2）を、同じ大人の見た目で出す。HP は継ぎはぎの王（22）とほぼ同じ。
    /// </summary>
    public static StageData RevengeStage
    {
        get
        {
            if (revengeStage != null) return revengeStage;
            revengeStage = new StageData
            {
                stageIndex = RevengeStageIndex,
                stageTime = 75,
                blockColumns = 11,
                blockHpRate = 150000f,
                blockSpeedRate = 1.3f,
                blockResourceRate = 0f,
                bossIndex = 0,
                bossHpRate = 3f,
                weightSquare = 30,
                weightWide = 14,
                weightTall = 14,
            };
            return revengeStage;
        }
    }
    #endregion

    #region -- 新しい資源 --
    /// <summary>段 14 で倒したときに落ちる新しい資源。cells はブロックのマス数。ボスは BossHate。</summary>
    public const int BossHate = 10;

    /// <summary>倒したときに落とすにくしみの数（集まりの効果を掛けたもの）。落とさないときは 0。</summary>
    public static int HateDrop(int baseCount)
    {
        if (baseCount <= 0 || !Remembered || revengeCleared) return 0;
        float rate = 1f + Sum(RevengeStat.Gain);
        return Math.Max(1, (int)Math.Round(baseCount * rate));
    }

    /// <summary>落ちたにくしみを拾った。数はそのまま足す（集まりの効果は落とすときに掛けてある）。</summary>
    public static void GainHate(int add)
    {
        if (add <= 0 || !Remembered || revengeCleared) return;
        hate += add;
        changedHate.OnNext(hate);
        // 1 体ごとに書かず、ランの終わりにまとめて書く（Touch はしない）。
        editVersion++;
    }

    static readonly Subject<long> changedHate = new();
    /// <summary>新しい資源が増えた（インゲームの表示用）。</summary>
    public static IObservable<long> HateChanged => changedHate;
    #endregion

    #region -- 進み具合を変える --
    /// <summary>9990「思い出さない」を選んだ。</summary>
    public static void ChooseForget(ResourceType paidType, int paidCount)
    {
        route = EndingRoute.Forget;
        revengeCleared = false;
        SetPaid(paidType, paidCount);
        Touch();
    }

    /// <summary>9991「思い出す」を選んだ。この直後にゲームが落ちる。</summary>
    public static void ChooseRemember(ResourceType paidType, int paidCount)
    {
        route = EndingRoute.Remember;
        revengeCleared = false;
        hate = 0;
        learned = 0;
        SetPaid(paidType, paidCount);
        Touch();
    }

    // 選んだときに払った値段（9990・9991 の SkillCost）。「選んだ日に戻る」で返す。
    // FF は数が限られているので、返さないと、戻ったあともう片方を選べなくなる。
    static int paidType = -1;
    static int paidCount;

    static void SetPaid(ResourceType type, int count)
    {
        paidType = count > 0 ? (int)type : -1;
        paidCount = Math.Max(0, count);
    }

    /// <summary>トゥルーエンドを見終えた。</summary>
    public static void MarkTrueSeen()
    {
        if (trueSeen) return;
        trueSeen = true;
        Touch();
    }

    /// <summary>段 14 を攻略して、バッドエンドを見た。</summary>
    public static void MarkRevengeCleared()
    {
        revengeCleared = true;
        badSeen = true;
        Touch();
    }

    /// <summary>
    /// 「選んだ日に戻る」。選ぶ前（9990・9991 が並んだところ）の状態に戻す。
    /// 結末に関わる中身を空にし、9990・9991 のレベルを 0 にする。見た結末の記録は残す。
    /// </summary>
    public static void Restore()
    {
        route = EndingRoute.None;
        revengeCleared = false;
        hate = 0;
        learned = 0;

        var save = SaveLoader.Inst;
        // 選んだときに払った分を返す。
        if (save != null && paidType >= 0 && paidCount > 0 && Enum.IsDefined(typeof(ResourceType), paidType))
        {
            save.Request_SaveResource((ResourceType)paidType, paidCount);
            GameEvent.UI.PublishResourceMod_OutGame();
        }
        paidType = -1;
        paidCount = 0;
        Touch();

        if (save != null)
        {
            save.Request_SaveSkillTreeData(ForgetSkillIndex, 0);
            save.Request_SaveSkillTreeData(RememberSkillIndex, 0);
        }
        SkillTreeBonus.SetLevel(ForgetSkillIndex, null, 0);
        SkillTreeBonus.SetLevel(RememberSkillIndex, null, 0);
    }

    static void Touch()
    {
        editVersion++;
        changed.OnNext(Unit.Default);
        Flush();
    }
    #endregion

    #region -- 保存 --
    public static void Flush()
    {
        if (SaveLoader.Inst != null)
            SaveLoader.Inst.Request_SaveEnding();
    }

    public static void Replace(EndingSave save)
    {
        route = save != null && Enum.IsDefined(typeof(EndingRoute), save.route) ? (EndingRoute)save.route : EndingRoute.None;
        revengeCleared = save != null && save.revengeCleared;
        trueSeen = save != null && save.trueSeen;
        badSeen = save != null && save.badSeen;
        hate = save != null ? Math.Max(0L, save.hate) : 0L;
        learned = 0;
        if (save != null)
        {
            if (save.learnedMask != 0)
                learned = save.learnedMask & AllMask;
            else if (save.learned > 0)
            {
                // 一本道のときのセーブは「先頭から何個取ったか」。並び順（id 順）は変えていないので、先頭からその数だけ取ったことにする。
                int count = Mathf.Clamp(save.learned, 0, Skills.Length);
                learned = count >= 31 ? AllMask : ((1 << count) - 1) & AllMask;
            }
        }
        // 古いセーブ（払った値段の項目が無い）は -1 にならず 0 で読まれるので、数が 0 なら払っていないことにする。
        paidCount = save != null ? Math.Max(0, save.paidCount) : 0;
        paidType = save != null && paidCount > 0 && route != EndingRoute.None ? save.paidType : -1;
        if (paidType < 0) paidCount = 0;
        // 思い出す道でないのに裏の中身が残っていたら、空にする（壊れたセーブの読み込みで混ざらないように）。
        if (route != EndingRoute.Remember)
        {
            revengeCleared = false;
            hate = 0;
            learned = 0;
        }
        editVersion = 0;
        savedVersion = 0;
    }

    public static EndingSave Capture()
    {
        return new EndingSave
        {
            route = (int)route,
            revengeCleared = revengeCleared,
            trueSeen = trueSeen,
            badSeen = badSeen,
            hate = hate,
            learned = LearnedCount,
            learnedMask = learned,
            paidType = paidType,
            paidCount = paidCount,
        };
    }

    public static void MarkSaved(int version)
    {
        savedVersion = version;
    }
    #endregion

    #region -- デバッグ --
    /// <summary>試すとき用（デバッグメニューから使う）。</summary>
    /// <param name="newLearned">取った裏スキル（LearnedMask と同じビット）。</param>
    public static void DebugSet(EndingRoute newRoute, bool newRevengeCleared, long newHate, int newLearned)
    {
        route = newRoute;
        revengeCleared = newRoute == EndingRoute.Remember && newRevengeCleared;
        hate = Math.Max(0L, newHate);
        learned = newLearned & AllMask;
        if (revengeCleared) badSeen = true;
        if (newRoute == EndingRoute.Forget) trueSeen = true;
        Touch();
    }

    /// <summary>試すとき用。見た結末の記録も含めて、全部を空にする（9990・9991 のレベルも 0 にする）。</summary>
    public static void DebugResetAll()
    {
        trueSeen = false;
        badSeen = false;
        Restore();
    }
    #endregion

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        route = EndingRoute.None;
        revengeCleared = false;
        trueSeen = false;
        badSeen = false;
        hate = 0;
        learned = 0;
        paidType = -1;
        paidCount = 0;
        editVersion = 0;
        savedVersion = 0;
    }
}

/// <summary>結末の分岐のセーブ。Easy Save 3 で書く。</summary>
[Serializable]
public class EndingSave
{
    /// <summary>EndingRoute の値。</summary>
    public int route;
    public bool revengeCleared;
    public bool trueSeen;
    public bool badSeen;
    /// <summary>新しい資源の数。</summary>
    public long hate;
    /// <summary>取った裏スキルの数（一本道のときの読み方。今は書くだけで、読むのは learnedMask が 0 のときだけ）。</summary>
    public int learned;
    /// <summary>取った裏スキル（EndingRuntime.Skills の並びの番号のビット）。</summary>
    public int learnedMask;
    /// <summary>9990・9991 を選んだときに払った資源（ResourceType の値。払っていなければ -1）と数。「選んだ日に戻る」で返す。</summary>
    public int paidType = -1;
    public int paidCount;
}
