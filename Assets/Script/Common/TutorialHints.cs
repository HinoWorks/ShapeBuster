using UnityEngine;

/// <summary>
/// 初めて遊ぶ人への一度きりの案内（ゲームを止めずに、カーソルの横に一言出す）。
/// 出し終えたことは SaveLoader の「出したチュートリアル」に番号で残す。
/// 仕様は LevelDesign/Tutorial.md。
/// </summary>
public static class TutorialHints
{
    /// <summary>段 0 で、しばらく撃たないときの「F を長押し」。</summary>
    public const int FirstShotIndex = 1001;
    /// <summary>初めて資源が落ちたときの「カーソルで拾う」（文と、資源 1 つの上の矢印）。</summary>
    public const int CollectIndex = 1002;
    /// <summary>初めて負けたときのリザルト（リトライを出さず、強化へ進ませる）。</summary>
    public const int FirstLossIndex = 1003;

    /// <summary>段 0 で、何秒撃たなければ「F を長押し」を出すか（ステージの経過時間）。</summary>
    public const float FirstShotDelay = 5f;

    /// <summary>撃ち方の案内の文（このキーのときは、発射できる範囲も光らせる）。</summary>
    public const string FireHintKey = "tutorial.fire";
    public const string CollectHintKey = "tutorial.collect";

    /// <summary>このランで、資源が落ちてまだカーソルで拾っていない。</summary>
    static bool collectPending;
    /// <summary>拾う案内を出している間（文と、資源の上の矢印）。</summary>
    public static bool CollectPending => collectPending;

    static SaveLoader Save => SaveLoader.Inst;

    static bool Shown(int index) => Save == null || Save.IsTutorialShown(index);

    static void MarkShown(int index)
    {
        if (Save == null || Save.IsTutorialShown(index)) return;
        Save.Request_SaveTutorialShown(index);
    }

    /// <summary>ランの始まりと終わりで呼ぶ。拾う案内は、落ちたのを見てから出し直す。</summary>
    public static void ResetRun()
    {
        collectPending = false;
    }

    /// <summary>ボールを撃った。一度撃てば、撃ち方の案内はもう出さない。</summary>
    public static void NotifyFired()
    {
        MarkShown(FirstShotIndex);
    }

    /// <summary>資源が場に落ちた。</summary>
    public static void NotifyResourceDropped()
    {
        if (collectPending || Shown(CollectIndex)) return;
        collectPending = true;
        TutorialCollectArrow.Ensure();
    }

    /// <summary>カーソルで資源を拾った（自動回収機が拾った分は数えない）。</summary>
    public static void NotifyCursorCollected()
    {
        collectPending = false;
        MarkShown(CollectIndex);
    }

    /// <summary>カーソルの横に出す案内の Locale キー。出さないときは null。</summary>
    public static string CursorHintKey(bool aiming)
    {
        if (aiming) return null;

        var time = StageTimeManager.Inst;
        if (time != null && time.StageIndex == 0 && time.isTimeRunning
            && time.stageTime >= FirstShotDelay && !Shown(FirstShotIndex))
            return FireHintKey;

        if (collectPending)
            return CollectHintKey;

        return null;
    }

    /// <summary>
    /// 負けたリザルトで、リトライを隠すか。初めて負けたときだけ隠して、強化（アウトゲーム）へ進ませる。
    /// 呼ぶと出したことを記録するので、リザルトを開くときに 1 回だけ呼ぶ。
    /// </summary>
    public static bool TakeFirstLoss()
    {
        if (Shown(FirstLossIndex)) return false;
        MarkShown(FirstLossIndex);
        return true;
    }
}
