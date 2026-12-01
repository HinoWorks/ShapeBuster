using TMPro;
using UnityEngine;

/// <summary>
/// エンドレスモードのプレイ中だけ、画面の上に経過時間を出す。自己ベストを超えたら色を変える。
/// 出す時間はリザルトの記録と同じもの（StageTimeManager.stageTime）。
/// 毎フレーム書き換えるので、専用の Canvas に分けて、ほかの HUD を作り直させない。
/// </summary>
[RequireComponent(typeof(Canvas))]
public class UI_EndlessTimer : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI tmp_time;
    [SerializeField] Color normalColor = Color.white;
    [Tooltip("自己ベストを超えたあとの色。まだ記録がないときは変えない")]
    [SerializeField] Color newBestColor = new Color(1f, 0.81f, 0.28f);

    Canvas canvas;
    Canvas screen;
    int shownTime = -1;

    void Awake()
    {
        canvas = GetComponent<Canvas>();
        canvas.enabled = false;
        if (transform.parent != null)
            screen = transform.parent.GetComponentInParent<Canvas>();
    }

    void Update()
    {
        var stage = StageTimeManager.Inst;
        var watcher = GameWatcher.Inst;
        bool show = tmp_time != null && stage != null && stage.isEndlessMode
            && watcher != null && watcher.currentGameState == GameStateType.InGame
            && screen != null && screen.enabled;
        if (canvas.enabled != show)
        {
            canvas.enabled = show;
            shownTime = -1;
        }
        if (!show) return;

        // 表示（1/100 秒）が変わったときだけ書き換える。
        int time = Mathf.FloorToInt(stage.stageTime * 100f);
        if (time == shownTime) return;
        shownTime = time;

        float best = SaveLoader.Inst != null ? SaveLoader.Inst.EndlessBestTime : 0f;
        tmp_time.color = best > 0f && stage.stageTime > best ? newBestColor : normalColor;
        // 数字の幅をそろえて、文字が左右に揺れないようにする（: と . は半分の幅）。
        tmp_time.SetText("<mspace=0.6em duospace=1>" + StageTimeManager.FormatRecordTime(stage.stageTime));
    }
}
