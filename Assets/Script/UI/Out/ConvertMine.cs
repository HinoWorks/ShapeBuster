using System;
using System.Collections.Generic;
using System.Globalization;
using BigInteger = System.Numerics.BigInteger;
using UnityEngine;

/// <summary>
/// AAを時間をかけてDへ換える。Dはここ以外では増えない。
/// レートは固定で、EE を払うと速度が1段上がる（値段は段ごとに増える）。変換中は速度を上げられない。
/// SaveLoader が起動時に読み込む。保存するときは、途中経過と資源の増減（AA・DD・EE）を必ず1回の書き込みにまとめる。
/// </summary>
public static class ConvertMine
{
    /// <summary>1 AA = 0.001 D。1000 AA で 1 D。</summary>
    public const long BitsPerUnit = 1000;
    public const int MaxLevel = 36;

    public static readonly int[] DepositAmounts = { 1000, 5000, 10000, 50000, 100000, 1000000 };

    /// <summary>0段は毎秒5。36段で毎秒1,280,000。それ以上は上がらない。</summary>
    public static readonly int[] SpeedByLevel =
    {
        5, 10, 20, 40, 80, 160, 320, 640, 1280,
        1800, 2600, 3400, 4200, 5200, 6400, 7600, 8800, 10000,
        12000, 14000, 17000, 21000, 25000, 32000, 42000, 52000, 64000,
        80000, 100000, 124000, 164000, 228000, 320000, 480000, 640000, 820000,
        1280000
    };

    /// <summary>速度を上げる値段。0段→1段が UpgradeCostBase 個で、1段ごとに UpgradeCostGrowth 倍。仮の値。</summary>
    public const ResourceType UpgradeResource = ResourceType.EE;
    const int UpgradeCostBase = 3;
    const double UpgradeCostGrowth = 1.18;

    const float SaveInterval = 2f;

    static readonly List<(ResourceType type, BigInteger delta)> changes = new();
    static bool dirty;
    /// <summary>直前の保存に失敗した。毎フレーム書き直さないように、SaveInterval 秒待ってから書く。</summary>
    static bool saveFailed;
    static BigInteger deposited;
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

    public static int Speed
    {
        get
        {
            int index = Mathf.Clamp(speedLevel, 0, SpeedByLevel.Length - 1);
            return SpeedByLevel[index];
        }
    }

    public static bool TryDeposit(int amount)
    {
        if (amount <= 0 || SaveLoader.Inst == null) return false;
        if (SaveLoader.Inst.Get_ResourceCount(ResourceType.AA) < amount) return false;

        return Commit(deposited + amount, credit, speedLevel, ResourceType.AA, -amount);
    }

    public static bool CanUpgradeSpeed()
    {
        if (speedLevel >= MaxLevel || deposited > 0) return false;
        return SaveLoader.Inst != null && SaveLoader.Inst.Get_ResourceCount(UpgradeResource) >= UpgradeCost;
    }

    /// <summary>今の段から次の段へ上げる値段（EE）。最大の段なら 0。</summary>
    public static int UpgradeCost
    {
        get
        {
            return CostOfLevel(speedLevel);
        }
    }

    /// <summary>level 段から level+1 段へ上げる値段。</summary>
    public static int CostOfLevel(int level)
    {
        if (level < 0 || level >= MaxLevel) return 0;
        return Mathf.Max(1, (int)System.Math.Round(UpgradeCostBase * System.Math.Pow(UpgradeCostGrowth, level)));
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
        long oldCredit = credit;
        int oldLevel = speedLevel;
        int grant = unsavedWhole;

        changes.Clear();
        if (grant > 0) changes.Add((ResourceType.DD, grant));
        if (!delta.IsZero) changes.Add((type, delta));

        // 保存が終わると資源の通知が飛び、表示や購入判定がここの値を読む。D を二重に数えないよう、先に次の値にしておく。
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
        credit = oldCredit;
        speedLevel = oldLevel;
        unsavedWhole = grant;
        saveFailed = true;
        return false;
    }

    public static string RateText()
    {
        return (1m / BitsPerUnit).ToString("0.###", CultureInfo.InvariantCulture);
    }

    /// <summary>所持Dに、まだ書いていない整数と1未満の端数を足した表示。</summary>
    public static string OwnedText()
    {
        BigInteger whole = SaveLoader.Inst != null ? SaveLoader.Inst.Get_ResourceCount(ResourceType.DD) : BigInteger.Zero;
        if (whole < 0) whole = BigInteger.Zero;
        whole += unsavedWhole;
        decimal pending = (decimal)credit / BitsPerUnit;
        return FormatDecimal(ToDecimal(whole) + pending);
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
        credit = save != null ? save.credit : 0;
        speedLevel = save != null ? Mathf.Clamp(save.speedLevel, 0, MaxLevel) : 0;
        ResetPending();
        return true;
    }

    public static ConvertSave Capture()
    {
        return new ConvertSave { deposited = deposited.ToString(), credit = credit, speedLevel = speedLevel };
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
    public long credit; //1 D に満たない端数（AA の数）
    public int speedLevel; //速度の段
}
