using UnityEngine;
using UnityEngine.UI;
using UniRx;

public class UIManager_Ingame : MonoBehaviour
{
    public static UIManager_Ingame Inst { get; private set; }
    [SerializeField] UI_ResourceCounter[] resourceCounters;
    [SerializeField] Canvas dynamicCanvas;
    public Canvas DynamicHudCanvas => dynamicCanvas;

    [Space(10)]
    public UI_ResultManager ui_ResultManager;

    Canvas canvas;
    GraphicRaycaster raycaster;
    GraphicRaycaster dynamicRaycaster;
    public Canvas HudCanvas => canvas;



    private void Awake()
    {
        if (Inst == null) Inst = this;
        else Destroy(gameObject);

        canvas = GetComponent<Canvas>();
        raycaster = GetComponent<GraphicRaycaster>();
        if (dynamicCanvas != null)
            dynamicRaycaster = dynamicCanvas.GetComponent<GraphicRaycaster>();

        GameEvent.GameState.SetGameState.Subscribe(OnGameStateChanged).AddTo(this);
        Apply(GameStateType.Title);
    }


    private void Start()
    {
        foreach (var resourceCounter in resourceCounters)
        {
            resourceCounter.AwakeCall_Ingame();
        }
    }


    private void OnGameStateChanged(GameStateType state)
    {
        Apply(state);
    }

    void Apply(GameStateType state)
    {
        bool show = GameWatcher.IsIngameScreen(state);
        if (canvas != null) canvas.enabled = show;
        if (raycaster != null) raycaster.enabled = show;
        if (dynamicCanvas != null) dynamicCanvas.enabled = show;
        if (dynamicRaycaster != null) dynamicRaycaster.enabled = show;

        if (state == GameStateType.InGame_Ready)
        {
            foreach (var resourceCounter in resourceCounters)
            {
                resourceCounter.Set_Init();
            }
        }

        if (ui_ResultManager == null) return;
        if (state == GameStateType.Result)
        {
            var record = IngameRecordManager.Inst != null ? IngameRecordManager.Inst.Record : null;
            ui_ResultManager.Show(record);
        }
        else
        {
            ui_ResultManager.Hide();
        }
    }






    #region -- OnClick --
    public void OnClick_ForceEnd()
    {
        // 空のアジトはリザルトを挟まずにアウトゲームへもどるので、幕を使う。
        if (EndingRuntime.InEmptyRevengeStage)
        {
            GameWatcher.Inst?.ChangeScreen(GameStateType.InGame_End);
            return;
        }
        GameWatcher.Inst?.SetGameState(GameStateType.InGame_End);
    }
    #endregion
}
