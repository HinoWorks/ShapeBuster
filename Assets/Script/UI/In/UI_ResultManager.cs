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
        showing = false;
        gameObject.SetActive(false);
    }

    public void Show(IngameRecordData record)
    {
        shown = record;
        showing = true;
        bool lost = record != null && !record.isCleared && !record.isEndless;
        hideRetry = lost && TutorialHints.TakeFirstLoss();
        gameObject.SetActive(true);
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

        int sec = Mathf.Max(0, Mathf.FloorToInt(stageTime));
        if (progressFill != null)
            progressFill.fillAmount = endless ? EndlessRatio(stageTime) : ProgressRatio(stageTime);
        if (tmp_progress != null)
            tmp_progress.text = endless ? StageTimeManager.FormatRecordTime(stageTime) : $"{sec / 60}:{sec % 60:00}";
        ApplyEndlessBest(record, endless);

        // 今回のプレイで手に入れた資源だけを出す。ボスの FF のように、拾わずに直接もらった分も記録に入っている。
        if (resourceCounters == null) return;
        for (int i = 0; i < resourceCounters.Length; i++)
        {
            var counter = resourceCounters[i];
            if (counter == null) continue;
            var count = record != null ? record.GetResourceCount(counter.ResourceType) : BigInteger.Zero;
            bool got = count > BigInteger.Zero;
            counter.gameObject.SetActive(got);
            if (got)
                counter.SetCount(count);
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
