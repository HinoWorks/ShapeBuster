using UniRx;
using UnityEngine;

/// <summary>
/// アウトゲーム右下、Start の上にある「アジトへ」ボタン。段 14（アジト）にはここからだけ入る。
/// 思い出したあと（<see cref="EndingRuntime.RevengeOpen"/>）だけ出し、押すとステージ選択を出さずに段 14 を始める。
/// 町の段の続きではないことを見せるため、色は段 14 の大人たち（ワクチン②の前）と同じ黒と暗い赤にしてある（シーンで設定）。
/// 同じ GameObject の HButton に、押したときの処理をつなぐ。
/// </summary>
[RequireComponent(typeof(HButton))]
public class UI_RevengeStartButton : MonoBehaviour
{
    void Awake()
    {
        GetComponent<HButton>().onClick.AddListener(OnClick);
        // 結末を見て思い出すのはアウトゲームに戻る前なので、アウトゲームに入るたびに出し入れを決め直せば足りる。
        GameEvent.GameState.SetGameState
            .Subscribe(state => { if (state == GameStateType.OutGame) Refresh(); })
            .AddTo(this);
        // 「選んだ日に戻る」やデバッグで結末が変わったときも、すぐ出し入れする（いつもの Start と入れ替わる）。
        EndingRuntime.Changed.Subscribe(_ => Refresh()).AddTo(this);
        Refresh();
    }

    void Refresh()
    {
        gameObject.SetActive(EndingRuntime.RevengeOpen);
    }

    void OnClick()
    {
        var watcher = GameWatcher.Inst;
        if (watcher == null || watcher.currentGameState != GameStateType.OutGame) return;
        if (watcher.IsChangingScreen || EndingFlow.Playing || VaccineEnding.Playing) return;
        if (!EndingRuntime.RevengeOpen || StageTimeManager.Inst == null) return;

        StageTimeManager.Inst.SetStageIndex(EndingRuntime.RevengeStageIndex);
        watcher.ChangeScreen(GameStateType.InGame_Ready);
    }
}
