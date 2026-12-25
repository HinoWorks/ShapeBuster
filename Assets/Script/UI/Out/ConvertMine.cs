using System;
using System.Collections.Generic;
using System.Globalization;
using BigInteger = System.Numerics.BigInteger;
using UnityEngine;

/// <summary>
/// AAを時間をかけてDへ換える。Dはここ以外では増えない。
/// レートは固定で、資源を払うと速度が1段上がる。変換中でも上げられ、残りの分からすぐ速くなる。
/// 段ごとの速度・払う資源・値段は SO_ConvertData（シート Convert）から読む。
/// SaveLoader が起動時に読み込む。保存するときは、途中経過と資源の増減（AA・DD・EE）を必ず1回の書き込みにまとめる。
/// </summary>
public static class ConvertMine
{
    /// <summary>1 AA = 0.001 D。1000 AA で 1 D。</summary>
    public const long BitsPerUnit = 1000;

    public static readonly int[] DepositAmounts = { 1000, 5000, 10000, 50000, 100000, 1000000 };

    const float SaveInterval = 2f;

    static readonly List<(ResourceType type, BigInteger delta)> changes = new();
    static bool dirty;
    /// <summary>直前の保存に失敗した。毎フレーム書き直さないように、SaveInterval 秒待ってから書く。</summary>
    static bool saveFailed;
    static BigInteger deposited;
    /// <summary>今の変換で預けた合計。ゲージの満タンの量。途中で足すと増え、全部変換し終わると 0 に戻る。</summary>
    static BigInteger depositTotal;
    static long credit;
    static int speedLevel;
    static int unsavedWhole;
    static double bitCarry;
    static float saveWait;

    public static BigInteger Deposited
    {
        get
        {
            return deposited;
        }
    }

    public static int SpeedLevel
    {
        get
        {
            return speedLevel;
        }
    }

    /// <summary>上げられる最大の段。</summary>
    public static int MaxLevel => SOLoader.ConvertData != null ? SOLoader.ConvertData.MaxLevel : 0;

    /// <summary>今の速度（1 秒に変換する AA の量）。</summary>
    public static long Speed => SpeedOf(speedLevel);

    /// <summary>次の段の速度。最大の段なら今の速度。</summary>
    public static long NextSpeed => SpeedOf(speedLevel + 1);

    static long SpeedOf(int level)
    {
        var data = LevelData(level);
        return data != null ? data.speed : 0;
    }

    /// <summary>level 段の中身。最大の段より上は、最大の段。</summary>
    static ConvertLevel LevelData(int level)
    {
        return SOLoader.ConvertData != null ? SOLoader.ConvertData.Get(level) : null;
    }

    public static bool TryDeposit(int amount)
    {
        if (amount <= 0 || SaveLoader.Inst == null) return false;
        if (SaveLoader.Inst.Get_ResourceCount(ResourceType.AA) < amount) return false;

        return Commit(deposited + amount, credit, speedLevel, ResourceType.AA, -amount);
    }

    public static bool CanUpgradeSpeed()
    {
        if (speedLevel >= MaxLevel) return false;
        return SaveLoader.Inst != null && SaveLoader.Inst.Get_ResourceCount(UpgradeResource) >= UpgradeCost;
    }

    /// <summary>次の段へ上げるときに払う資源。最大の段なら、最後の段で払った資源。</summary>
    public static ResourceType UpgradeResource
    {
        get
        {
            var data = LevelData(speedLevel + 1);
            return data != null ? data.costResource : ResourceType.EE;
        }
    }

    /// <summary>次の段へ上げる値段。最大の段なら 0。</summary>
    public static long UpgradeCost
    {
        get
        {
            if (speedLevel >= MaxLevel) return 0;
            var data = LevelData(speedLevel + 1);
            return data != null ? data.cost : 0;
        }
    }

    public static bool TryUpgradeSpeed()
    {
        if (!CanUpgradeSpeed() || SaveLoader.Inst == null) return false;
        return Commit(deposited, credit, speedLevel + 1, UpgradeResource, -UpgradeCost);
    }

    public static void DebugSetSpeedLevel(int level)
    {
        Commit(deposited, credit, Mathf.Clamp(level, 0, MaxLevel));
    }

    /// <summary>預けているAAと端数を、待たずにDへ換える。</summary>
    public static void DebugFinishDeposit()
    {
        if (SaveLoader.Inst == null) return;

        BigInteger total = deposited + credit;
        BigInteger units = total / BitsPerUnit;
        long rest = (long)(total % BitsPerUnit);
        if (Commit(BigInteger.Zero, rest, speedLevel, ResourceType.DD, units))
            bitCarry = 0d;
    }

    public static void Tick(float deltaTime)
    {
        float step = Mathf.Clamp(deltaTime, 0f, 1f);
        if (step <= 0f) return;
        saveWait += step;

        if (deposited > 0 && SaveLoader.Inst != null)
        {
            bitCarry += Speed * (double)step;
            if (bitCarry >= 1d)
            {
                long whole = (long)bitCarry;
                bitCarry -= whole;
                if (deposited < whole)
                {
                    whole = (long)deposited;
                    bitCarry = 0d;
                }

                deposited -= whole;
                credit += whole;
                dirty = true;

                int granted = 0;
                while (credit >= BitsPerUnit)
                {
                    credit -= BitsPerUnit;
                    granted++;
                }

                if (granted > 0)
                    unsavedWhole += granted;
                if (deposited == 0)
                    bitCarry = 0d;
            }
        }

        if (dirty && ((deposited == 0 && !saveFailed) || saveWait >= SaveInterval))
            Flush();
    }

    /// <summary>変換中か、1 D に満たない端数や未保存の D があるか。DD のセーブキーができる前でも所持表示を出すのに使う。</summary>
    public static bool HasProgress
    {
        get
        {
            return deposited > 0 || credit > 0 || unsavedWhole > 0;
        }
    }

    /// <summary>まだディスクに書いていない整数D。購入判定はこれに足す。</summary>
    public static int UnsavedWhole
    {
        get
        {
            return unsavedWhole;
        }
    }

    /// <summary>溜まった整数Dと変換の途中経過を、まとめて一度だけ書く。失敗したときは、溜めたまま次の機会に書く。</summary>
    public static void Flush()
    {
        saveWait = 0f;
        if (dirty)
            Commit(deposited, credit, speedLevel);
    }

    /// <summary>
    /// 途中経過を次の値にして、資源の増減と一緒に1回で保存する。まだ書いていない整数Dも、必ず一緒に所持へ足す。
    /// 端数（credit）は整数Dを引いたあとの値なので、途中経過だけを書くとその D が消えるため。
    /// 保存できなかったときは、途中経過も資源も元のままにして false を返す。
    /// </summary>
    static bool Commit(BigInteger nextDeposited, long nextCredit, int nextLevel,
        ResourceType type = ResourceType.DD, BigInteger delta = default)
    {
        if (SaveLoader.Inst == null) return false;

        var oldDeposited = deposited;
        var oldTotal = depositTotal;
        long oldCredit = credit;
        int oldLevel = speedLevel;
        int grant = unsavedWhole;

        changes.Clear();
        if (grant > 0) changes.Add((ResourceType.DD, grant));
        if (!delta.IsZero) changes.Add((type, delta));

        // 保存が終わると資源の通知が飛び、表示や購入判定がここの値を読む。D を二重に数えないよう、先に次の値にしておく。
        if (nextDeposited <= 0)
            depositTotal = BigInteger.Zero;
        else if (nextDeposited > deposited)
            depositTotal = (deposited > 0 ? depositTotal : BigInteger.Zero) + (nextDeposited - deposited);
        deposited = nextDeposited;
        credit = nextCredit;
        speedLevel = nextLevel;
        unsavedWhole = 0;
        saveWait = 0f;

        if (SaveLoader.Inst.SaveConvert(Capture(), changes))
        {
            dirty = false;
            saveFailed = false;
            return true;
        }

        deposited = oldDeposited;
        depositTotal = oldTotal;
        credit = oldCredit;
        speedLevel = oldLevel;
        unsavedWhole = grant;
        saveFailed = true;
        return false;
    }

    /// <summary>変換中か（預けた AA が残っているか）。</summary>
    public static bool Converting => deposited > 0;

    /// <summary>預けた分全体の進み（0〜1）。変換していないときは 0。</summary>
    public static float TotalProgress
    {
        get
        {
            if (deposited <= 0 || depositTotal <= 0) return 0f;
            return Mathf.Clamp01((float)(1d - ((double)deposited - bitCarry) / (double)depositTotal));
        }
    }

    /// <summary>所持Dに、まだ書いていない整数を足した数。1 未満の端数は入れない。</summary>
    public static BigInteger OwnedWhole
    {
        get
        {
            BigInteger whole = SaveLoader.Inst != null ? SaveLoader.Inst.Get_ResourceCount(ResourceType.DD) : BigInteger.Zero;
            if (whole < 0) whole = BigInteger.Zero;
            return whole + unsavedWhole;
        }
    }

    /// <summary>所持Dに、まだ書いていない整数と1未満の端数を足した表示。</summary>
    public static string OwnedText()
    {
        decimal pending = (decimal)credit / BitsPerUnit;
        return FormatDecimal(ToDecimal(OwnedWhole) + pending);
    }

    public static string FormatUnits(BigInteger units)
    {
        if (units < 0) units = BigInteger.Zero;
        return FormatDecimal(ToDecimal(units));
    }

    static string FormatDecimal(decimal value)
    {
        if (value < 0m) value = 0m;
        if (value == 0m) return "0.00000";
        if (value < 1m) return value.ToString("0.00000", CultureInfo.InvariantCulture);
        return value.ToString("0.000", CultureInfo.InvariantCulture);
    }

    static decimal ToDecimal(BigInteger value)
    {
        if (value > (BigInteger)decimal.MaxValue) return decimal.MaxValue;
        return (decimal)value;
    }

    public static string TimeText()
    {
        if (deposited <= 0 || Speed <= 0) return "00:00";

        BigInteger seconds = deposited / Speed;
        if (seconds > int.MaxValue) seconds = int.MaxValue;
        int total = (int)seconds;
        int hour = total / 3600;
        int minute = (total % 3600) / 60;
        int second = total % 60;
        if (hour > 0)
            return $"{hour}:{minute:00}:{second:00}";
        return $"{minute:00}:{second:00}";
    }

    #region -- セーブ（SaveLoader から使う） --
    /// <summary>セーブの中身に置き換える。null なら最初の状態。読めない値があれば、何も変えずに false を返す。</summary>
    public static bool TryReplace(ConvertSave save)
    {
        var nextDeposited = BigInteger.Zero;
        if (save != null)
        {
            if (!BigInteger.TryParse(save.deposited, out nextDeposited)) return false;
            if (nextDeposited < 0 || save.credit < 0) return false;
        }

        deposited = nextDeposited;
        // 合計の無い古いセーブや、残りより小さい値のときは、今の残りを合計にする（ゲージは空から始まる）。
        depositTotal = save != null && BigInteger.TryParse(save.total, out var savedTotal) && savedTotal > deposited && deposited > 0
            ? savedTotal
            : deposited;
        credit = save != null ? save.credit : 0;
        // 上限では切らない。シートで段を減らしたときや SO が読めないときに、上げた段を失わないため（速度は最大の段のものを使う）。
        speedLevel = save != null ? Mathf.Max(0, save.speedLevel) : 0;
        ResetPending();
        return true;
    }

    public static ConvertSave Capture()
    {
        return new ConvertSave { deposited = deposited.ToString(), total = depositTotal.ToString(), credit = credit, speedLevel = speedLevel };
    }
    #endregion

    static void ResetPending()
    {
        unsavedWhole = 0;
        bitCarry = 0d;
        saveWait = 0f;
        dirty = false;
        saveFailed = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        TryReplace(null);
    }
}

/// <summary>変換の途中経過のセーブ。Easy Save 3 で書く。</summary>
[Serializable]
public class ConvertSave
{
    public string deposited; //預けている AA。大きくなるので文字列
    public string total; //今の変換で預けた合計。古いセーブには無い
    public long credit; //1 D に満たない端数（AA の数）
    public int speedLevel; //速度の段
}
