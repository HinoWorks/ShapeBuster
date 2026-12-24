using DG.Tweening;
using System.Numerics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// リザルト画面。UI_result 上のタイトル、進捗、獲得リソースへ記録を出す。
/// </summary>
public class UI_ResultManager : MonoBehaviour
{
    [SerializeField] Color clearColor;
    [SerializeField] Color endColor;

    [Space(7)]
    [SerializeField] Image background;
    [SerializeField] TextMeshProUGUI tmp_title;
    [SerializeField] Image progressFill;
    [SerializeField] TextMeshProUGUI tmp_progress;
    [Tooltip("エンドレスモードの自己ベスト。ほかのステージでは出さない")]
    [SerializeField] TextMeshProUGUI tmp_endlessBest;
    [SerializeField] UI_ResourceCounter[] resourceCounters;
    [Tooltip("アウトゲームへ進むボタン。クリアしたときは中央に出す")]
    [SerializeField] RectTransform outGameButton;
    [Tooltip("リトライのボタン。クリアしたときと、初めて負けたとき（強化へ進ませる）は出さない")]
    [SerializeField] GameObject retryButton;

    IngameRecordData shown;
    /// <summary>リザルトを開いたときだけ、数字を数え上げ、ゲージを伸ばす。言語を変えて出し直すときは動かさない。</summary>
    bool animateNext;
    Tween progressTween;
    // 数え上げの時間。資源ごとに CountStagger 秒ずつずらす。
    const float CountDelay = 0.25f;
    const float CountTime = 0.7f;
    const float CountStagger = 0.15f;
    const float ProgressTime = 0.6f;

    // ---- ゲージの右端のボスの印 ----
    // ゲージの右に、その段のボスの顔を出す。まだ会っていないボスは影にする。倒したら、ゲージが伸びきったあとに ✕ を押す。
    // 印は実行時に作る（ゲージの土台 progressFill の親の子）。エンドレスでは出さない。
    const string BossCrossPath = "Result/result_boss_cross";
    const float BossIconSize = 56f;
    const float BossIconGap = 8f;
    const float BossCrossSize = 44f;
    const float BossCrossTilt = -8f;
    static readonly Color BossUnseen = new Color(0f, 0f, 0f, 0.85f);
    Image bossIcon;
    Image bossCross;
    Sequence bossCrossTween;
    bool showing;
    bool placeSaved;
    /// <summary>今出しているリザルトでリトライを隠すか（初めて負けたとき）。言語を変えて出し直しても変えない。</summary>
    bool hideRetry;
    float outGameButtonX;

    void OnEnable()
    {
        Loc.Changed += OnLanguage;
    }

    void OnDisable()
    {
        Loc.Changed -= OnLanguage;
    }

    void OnLanguage(GameLanguage _)
    {
        if (showing)
            Apply(shown);
    }

    public void Hide()
    {
        progressTween?.Kill();
        bossCrossTween?.Kill();
        showing = false;
        gameObject.SetActive(false);
    }

    public void Show(IngameRecordData record)
    {
        shown = record;
        showing = true;
        animateNext = true;
        bool lost = record != null && !record.isCleared && !record.isEndless;
        hideRetry = lost && TutorialHints.TakeFirstLoss();
        gameObject.SetActive(true);
        PlayEnter();
        Apply(record);
    }

    void Apply(IngameRecordData record)
    {
        bool cleared = record != null && record.isCleared;
        bool endless = record != null && record.isEndless;
        float stageTime = record != null ? record.stageTime : 0f;

        if (tmp_title != null)
        {
            Loc.UseFont(tmp_title);
            tmp_title.text = Loc.Text(cleared ? "ui.result.clear" : endless ? "ui.endless" : "ui.result.end");
        }

        if (background != null)
            background.color = cleared ? clearColor : endColor;

        ApplyButtons(cleared || hideRetry);

        bool animate = animateNext;
        animateNext = false;
        // 通常の段は、ボスが出るまでの時間に対する割合（%）。ボスが出たら 100%。エンドレスは今までどおり時間。
        float ratio = endless ? EndlessRatio(stageTime) : cleared ? 1f : ProgressRatio(stageTime);
        progressTween?.Kill();
        if (animate)
        {
            SetProgress(0f, endless, stageTime);
            float shown = 0f;
            progressTween = DOTween.To(() => shown, x =>
                {
                    shown = x;
                    SetProgress(x, endless, stageTime * (ratio > 0f ? x / ratio : 0f));
                }, ratio, ProgressTime)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(() => SetProgress(ratio, endless, stageTime));
        }
        else
            SetProgress(ratio, endless, stageTime);
        ApplyBossMark(!endless, cleared, animate);
        ApplyEndlessBest(record, endless);

        // 今回のプレイで手に入れた資源だけを出す。ボスの FF のように、拾わずに直接もらった分も記録に入っている。
        // 開いたときは、0 から数え上げる。資源ごとに少しずつずらし、後のものほど音を少し高くする。
        if (resourceCounters == null) return;
        int order = 0;
        for (int i = 0; i < resourceCounters.Length; i++)
        {
            var counter = resourceCounters[i];
            if (counter == null) continue;
            var count = record != null ? record.GetResourceCount(counter.ResourceType) : BigInteger.Zero;
            bool got = count > BigInteger.Zero;
            counter.gameObject.SetActive(got);
            if (!got) continue;
            if (animate)
                counter.PlayCountUp(count, CountDelay + CountStagger * order, CountTime, 1f + 0.06f * order);
            else
            {
                counter.StopCountUp();
                counter.SetCount(count);
            }
            order++;
        }
    }

    /// <summary>リトライを隠すとき（クリアしたとき、初めて負けたとき）は、残ったボタンを中央に置く。ほかは、プレハブのとおり 2 つ並べる。</summary>
    void ApplyButtons(bool noRetry)
    {
        if (retryButton != null)
            retryButton.SetActive(!noRetry);
        if (outGameButton == null) return;

        var position = outGameButton.anchoredPosition;
        if (!placeSaved)
        {
            placeSaved = true;
            outGameButtonX = position.x;
        }
        position.x = noRetry ? 0f : outGameButtonX;
        outGameButton.anchoredPosition = position;
    }

    /// <summary>エンドレスモードだけ、自己ベストか「新記録」を出す。</summary>
    void ApplyEndlessBest(IngameRecordData record, bool endless)
    {
        if (tmp_endlessBest == null) return;
        tmp_endlessBest.gameObject.SetActive(endless);
        if (!endless) return;

        Loc.UseFont(tmp_endlessBest);
        tmp_endlessBest.text = record.isNewBest
            ? Loc.Text("ui.endless.newBest")
            : Loc.Format("ui.endless.best", StageTimeManager.FormatRecordTime(EndlessBest()));
    }

    static float EndlessBest() => SaveLoader.Inst != null ? SaveLoader.Inst.EndlessBestTime : 0f;

    /// <summary>エンドレスモードのゲージは、自己ベストに対する割合。</summary>
    static float EndlessRatio(float stageTime)
    {
        float best = EndlessBest();
        return best <= 0f ? 1f : Mathf.Clamp01(stageTime / best);
    }

    // ---- 出てくるときの動き ----
    // 全体をふわっと出し、タイトルの文字を弾ませる。クリアのときは少し大きく弾ませる。
    const float EnterFadeTime = 0.25f;
    CanvasGroup enterGroup;

    void PlayEnter()
    {
        if (enterGroup == null)
            enterGroup = GetComponent<CanvasGroup>();
        if (enterGroup == null)
            enterGroup = gameObject.AddComponent<CanvasGroup>();
        enterGroup.DOKill(true);
        enterGroup.alpha = 0f;
        enterGroup.DOFade(1f, EnterFadeTime).SetEase(Ease.OutQuad).SetUpdate(true);
        if (tmp_title != null)
        {
            bool cleared = shown != null && shown.isCleared;
            UIPopAnim.Play(tmp_title.transform, 0.08f, UIPopAnim.Tilt, cleared ? 1.3f : UIPopAnim.Scale);
        }
    }

    /// <summary>ゲージと数字を出す。通常の段は割合を切り捨てた %（ボスが出るまでは 99% で止まる）、エンドレスは時間。</summary>
    void SetProgress(float ratio, bool endless, float time)
    {
        if (progressFill != null)
            progressFill.fillAmount = ratio;
        if (tmp_progress == null) return;
        tmp_progress.text = endless
            ? StageTimeManager.FormatRecordTime(time)
            : Mathf.FloorToInt(Mathf.Clamp01(ratio) * 100f + 0.0001f) + "%";
    }

    /// <summary>ゲージの右のボスの印。倒したときは ✕ を付ける（開いたときは、ゲージが伸びきってから押す）。</summary>
    void ApplyBossMark(bool show, bool cleared, bool animate)
    {
        bossCrossTween?.Kill();
        if (show && bossIcon == null)
            CreateBossMark();
        if (bossIcon == null) return;

        // アジト（段 14）のボスは図鑑に載らず、見た目も「大人」なので、専用の絵を使う。
        bool revenge = IsRevengeStage();
        int id = revenge ? 0 : BossBestiaryId();
        Sprite portrait = revenge ? EndingArt.Boss : id > 0 ? UI_BestiaryManager.Portrait(id) : null;
        show = show && portrait != null;
        bossIcon.gameObject.SetActive(show);
        if (!show) return;

        bossIcon.sprite = portrait;
        bool found = revenge ? EndingRuntime.RevengeCleared : BestiaryRuntime.Get(id).found;
        bossIcon.color = found || cleared ? Color.white : BossUnseen;

        var cross = bossCross.rectTransform;
        cross.localScale = UnityEngine.Vector3.one;
        cross.localRotation = UnityEngine.Quaternion.Euler(0f, 0f, BossCrossTilt);
        bossCross.gameObject.SetActive(cleared);
        if (!cleared || !animate) return;

        // ゲージが伸びきったら、上から押しつけるように ✕ を付ける。
        cross.localScale = UnityEngine.Vector3.one * 2.2f;
        bossCross.color = new Color(1f, 1f, 1f, 0f);
        bossCrossTween = DOTween.Sequence()
            .SetUpdate(true)
            .AppendInterval(ProgressTime + 0.1f)
            .AppendCallback(() => SoundManager.SE(SEType.UI_Purchase))
            .Append(cross.DOScale(1f, 0.18f).SetEase(Ease.InQuad))
            .Join(bossCross.DOFade(1f, 0.1f))
            .Append(bossIcon.rectTransform.DOPunchScale(UnityEngine.Vector3.one * 0.15f, 0.25f, 6, 0.6f));
    }

    void CreateBossMark()
    {
        if (progressFill == null) return;
        // ゲージの土台（progressFill の親）の右の外側に置く。
        var gauge = progressFill.transform.parent as RectTransform;
        if (gauge == null) return;

        var iconGo = new GameObject("BossMark", typeof(RectTransform), typeof(Image));
        var iconRt = (RectTransform)iconGo.transform;
        iconRt.SetParent(gauge, false);
        iconRt.anchorMin = iconRt.anchorMax = new UnityEngine.Vector2(1f, 0.5f);
        iconRt.pivot = new UnityEngine.Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new UnityEngine.Vector2(BossIconGap, 0f);
        iconRt.sizeDelta = new UnityEngine.Vector2(BossIconSize, BossIconSize);
        bossIcon = iconGo.GetComponent<Image>();
        bossIcon.preserveAspect = true;
        bossIcon.raycastTarget = false;

        var crossGo = new GameObject("Cross", typeof(RectTransform), typeof(Image));
        var crossRt = (RectTransform)crossGo.transform;
        crossRt.SetParent(iconRt, false);
        crossRt.anchorMin = crossRt.anchorMax = new UnityEngine.Vector2(0.5f, 0.5f);
        crossRt.sizeDelta = new UnityEngine.Vector2(BossCrossSize, BossCrossSize);
        bossCross = crossGo.GetComponent<Image>();
        bossCross.sprite = Resources.Load<Sprite>(BossCrossPath);
        bossCross.raycastTarget = false;
        if (bossCross.sprite == null)
            Debug.LogWarning($"✕ の絵がありません: Resources/{BossCrossPath}");
    }

    /// <summary>今の段がアジト（段 14）か。</summary>
    static bool IsRevengeStage()
    {
        var time = StageTimeManager.Inst;
        return EndingRuntime.Remembered && time != null && time.activeStageIndex == EndingRuntime.RevengeStageIndex;
    }

    /// <summary>今の段のボスの図鑑の ID（101 ＋ bossIndex）。わからなければ 0。</summary>
    static int BossBestiaryId()
    {
        var time = StageTimeManager.Inst;
        var table = SOLoader.StageData;
        if (time == null || table == null) return 0;
        var stage = table.FindStage(time.activeStageIndex);
        if (stage == null) return 0;
        return 101 + stage.bossIndex;
    }

    static float ProgressRatio(float stageTime)
    {
        var stage = StageTimeManager.Inst;
        if (stage == null || stage.stageMaxTime <= 0f) return 0f;
        return Mathf.Clamp01(stageTime / stage.stageMaxTime);
    }



    #region -- OnClick --
    public void OnClick_ToOutGame()
    {
        GameWatcher.Inst.ChangeScreen(GameStateType.ResultEnd_ToOutGame);
    }
    public void OnClick_ToRetry()
    {
        GameWatcher.Inst.ChangeScreen(GameStateType.ResultEnd_ToIngameReady);
    }
    #endregion
}
