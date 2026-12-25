using UniRx;
using UnityEngine;

/// <summary>
/// ステージ経過時間。ブロックセッションの終了はデッドラインで、時間では終わらない。
/// </summary>
public class StageTimeManager : MonoBehaviour
{
    public static StageTimeManager Inst { get; private set; }

    [SerializeField] int stageIndex;

    public int StageIndex => stageIndex;
    public float stageTime { get; private set; }
    public float stageMaxTime { get; private set; }
    public int activeStageIndex { get; private set; }
    public bool isTimeRunning { get; private set; }
    public bool isStageCleared { get; private set; }
    /// <summary>今のランがエンドレスモード（クリア済みの最後の段）か。ランを始めたときに決め、途中では変えない。</summary>
    public bool isEndlessMode { get; private set; }
    public float Progress => stageMaxTime <= 0f ? 1f : Mathf.Clamp01(stageTime / stageMaxTime);

    bool isFailed;

    void Awake()
    {
        if (Inst == null) { Inst = this; }
        else { Destroy(this); return; }

        StageHarvest.Ensure();
        GameEvent.GameState.SetGameState.Subscribe(OnGameState).AddTo(this);
    }

    void OnDestroy()
    {
        if (Inst == this) Inst = null;
    }


    private void OnGameState(GameStateType state)
    {
        switch (state)
        {
            case GameStateType.InGame_Ready:
                // ステージが始まる前に終わっても、前のランの時間を記録しないようにする。
                isEndlessMode = false;
                // 場を作る処理（BlockSession.Begin）は StartStage より先に動くので、どの段かは準備の時点で決めておく。
                // 遅れると、アジトかどうか（EndingRuntime.InRevengeStage）が前の段のまま判定される。
                if (FindStageData(stageIndex) != null)
                    activeStageIndex = stageIndex;
                break;
            case GameStateType.InGame:
                StartStage();
                break;
            case GameStateType.InGame_End:
                isTimeRunning = false;
                if (!isStageCleared)
                    isFailed = true;
                break;
            case GameStateType.Title:
            case GameStateType.OutGame:
                isTimeRunning = false;
                break;
        }
    }



    void Update()
    {
        // 画面切り替えの幕が開ききるまでと、デッドラインに着いて場を止めている間は、ステージの時間を進めない。
        if (isTimeRunning && !BlockSession.CurtainHolds && !BlockSession.FailHolds)
            stageTime += Time.deltaTime;
    }

    public void StartStage()
    {
        var stageData = FindStageData(stageIndex);
        if (stageData == null)
        {
            isTimeRunning = false;
            Debug.LogWarning($"StageData がありません。 stageIndex: {stageIndex}");
            return;
        }

        activeStageIndex = stageData.stageIndex;
        stageMaxTime = Mathf.Max(0f, stageData.stageTime);
        stageTime = 0f;
        isStageCleared = false;
        isFailed = false;
        isEndlessMode = IsEndlessStage(activeStageIndex);
        isTimeRunning = true;
    }

    /// <summary>ボスを倒した。次の段が選べるようにして、ランを終える。</summary>
    public void ClearByBoss()
    {
        FinishStage();
    }

    void FinishStage()
    {
        if (isStageCleared || isFailed) return;

        isStageCleared = true;
        isTimeRunning = false;
        stageTime = stageMaxTime;
        // 片付ける前に、吸い込み途中の資源を数える（このあとのクリアの通知で、ランの記録を確定するため）。
        EnemyGenerateManager.Inst?.FinishCollecting();
        EnemyGenerateManager.Inst?.Clear();
        // 段 14（アジト）を攻略した：クリアの記録は残さず、バッドエンドへ（LevelDesign/TrueStory.md の 11 章）。
        bool revenge = EndingRuntime.InRevengeStage && !EndingRuntime.RevengeCleared;
        if (!revenge && activeStageIndex != EndingRuntime.RevengeStageIndex)
            SaveLoader.Inst?.Request_SaveClearedStage(activeStageIndex);
        GameEvent.Stage.PublishCleared();
        GameWatcher.Inst.SetGameState(GameStateType.InGame_End);
        if (revenge)
            EndingFlow.OnRevengeCleared();
        Debug.Log("<color=yellow> ========= Stage Clear ========= </color>");
    }

    public void SetStageIndex(int index)
    {
        stageIndex = index;
    }

    /// <summary>
    /// エンドレスモードになる段か。最後の段（12）をクリアすると、その段がエンドレスモードになり、生き残った時間を記録する。
    /// ほかのクリア済みの段も、ボスは出ずに続くが、記録はしない。
    /// </summary>
    public static bool IsEndlessStage(int index)
    {
        // ボスの確認中は、クリア済みの段でもボスを出すので、エンドレスにしない。
        if (BossTestMode.Active) return false;
        var table = SOLoader.StageData;
        if (table == null || table.stageDatas == null || SaveLoader.Inst == null) return false;
        if (index > SaveLoader.Inst.ClearedStageIndex) return false;

        int last = -1;
        foreach (var stage in table.stageDatas)
        {
            if (stage != null && stage.stageIndex > last)
                last = stage.stageIndex;
        }
        return last >= 0 && index == last;
    }

    /// <summary>エンドレスの記録の表示。1/100 秒まで出し、端数は切り捨てる（例：2:31.07）。</summary>
    public static string FormatRecordTime(float seconds)
    {
        int total = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 100f);
        return $"{total / 6000}:{total / 100 % 60:00}.{total % 100:00}";
    }

    static StageData FindStageData(int index)
    {
        var stageData = SOLoader.StageData;
        if (stageData == null) return null;
        return stageData.FindStage(index);
    }





    #region -- DEBUG --
    public void Set_ForceBossPhase()
    {
        if (stageMaxTime > 0f)
            stageTime = stageMaxTime;
        FinishStage();
    }
    #endregion
}