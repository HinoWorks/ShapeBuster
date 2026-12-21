using UniRx;
using UnityEngine;
using UnityEngine.UI;

public class UI_TItleManager : MonoBehaviour
{
    Canvas canvas;
    GraphicRaycaster raycaster;

    [Tooltip("ワクチンを撒いたあとに出す、小さな緑のしずくの印")]
    [SerializeField] GameObject obj_vaccineMark;

    void Awake()
    {
        canvas = GetComponent<Canvas>();
        raycaster = GetComponent<GraphicRaycaster>();
        GameEvent.GameState.SetGameState.Subscribe(OnGameState).AddTo(this);
        // 結末の分岐によるタイトルの変化（ひび・閉じた目の印・選んだ日に戻る）。
        if (GetComponent<UI_EndingTitle>() == null)
            gameObject.AddComponent<UI_EndingTitle>();
        Apply(GameStateType.Title);
    }


    void OnGameState(GameStateType state)
    {
        Apply(state);
    }

    void Apply(GameStateType state)
    {
        bool show = state == GameStateType.Title;
        SetScreenVisible(show);
        if (obj_vaccineMark != null)
            obj_vaccineMark.SetActive(show && VaccineRuntime.Cleared);
    }

    void SetScreenVisible(bool show)
    {
        if (canvas != null) canvas.enabled = show;
        if (raycaster != null) raycaster.enabled = show;
    }

    #region -- OnClick --
    public void OnClick_ToOutGame()
    {
        // 初めてのプレイは、物語の始まりの文を出してから、アウトゲームを通らずに最初の段を始める。
        if (StoryIntro.Playing) return;
        if (StoryIntro.ShouldPlay && StoryIntro.Play(StoryIntro.StartFirstStage)) return;
        // 思い出して落ちたあと、初めて Start を押したときは、アジトへ向かうことを匂わせる一言を出してからアウトゲームへ。
        if (StoryIntro.RevengeShouldPlay && StoryIntro.PlayRevenge(() => GameWatcher.Inst.ChangeScreen(GameStateType.OutGame))) return;
        // アウトゲームへも、ほかの画面の切り替えと同じ幕を通す。
        GameWatcher.Inst.ChangeScreen(GameStateType.OutGame);
    }

    public void OnClick_Exit()
    {
        UI_Options.QuitGame();
    }
    #endregion
}
