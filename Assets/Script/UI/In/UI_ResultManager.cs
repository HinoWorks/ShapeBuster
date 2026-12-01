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
    [SerializeField] UI_ResourceCounter[] resourceCounters;
    [Tooltip("アウトゲームへ進むボタン。クリアしたときは中央に出す")]
    [SerializeField] RectTransform outGameButton;
    [Tooltip("リトライのボタン。クリアしたときは出さない")]
    [SerializeField] GameObject retryButton;

    IngameRecordData shown;
    bool showing;
    bool placeSaved;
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
        gameObject.SetActive(true);
        Apply(record);
    }

    void Apply(IngameRecordData record)
    {
        bool cleared = record != null && record.isCleared;
        float stageTime = record != null ? record.stageTime : 0f;

        if (tmp_title != null)
        {
            Loc.UseFont(tmp_title);
            tmp_title.text = Loc.Text(cleared ? "ui.result.clear" : "ui.result.end");
        }

        if (background != null)
            background.color = cleared ? clearColor : endColor;

        ApplyButtons(cleared);

        int sec = Mathf.Max(0, Mathf.FloorToInt(stageTime));
        if (progressFill != null)
            progressFill.fillAmount = ProgressRatio(stageTime);
        if (tmp_progress != null)
            tmp_progress.text = $"{sec / 60}:{sec % 60:00}";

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

    /// <summary>クリアしたときはリトライを隠し、残ったボタンを中央に置く。失敗したときは、プレハブのとおり 2 つ並べる。</summary>
    void ApplyButtons(bool cleared)
    {
        if (retryButton != null)
            retryButton.SetActive(!cleared);
        if (outGameButton == null) return;

        var position = outGameButton.anchoredPosition;
        if (!placeSaved)
        {
            placeSaved = true;
            outGameButtonX = position.x;
        }
        position.x = cleared ? 0f : outGameButtonX;
        outGameButton.anchoredPosition = position;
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
