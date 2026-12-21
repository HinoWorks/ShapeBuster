using UniRx;
using UnityEngine;

/// <summary>
/// アウトゲーム右下の、いつもの Start ボタン（町の段 0〜12 へ）。
/// 思い出したあと（<see cref="EndingRuntime.Remembered"/>）は隠し、町の段へは行けなくする。行けるのは「アジトへ」（<see cref="UI_RevengeStartButton"/>）だけ。
/// 「選んだ日に戻る」で思い出す前に戻ると、また出す。
/// </summary>
public class UI_NormalStartButton : MonoBehaviour
{
    void Awake()
    {
        GameEvent.GameState.SetGameState
            .Subscribe(state => { if (state == GameStateType.OutGame) Refresh(); })
            .AddTo(this);
        EndingRuntime.Changed.Subscribe(_ => Refresh()).AddTo(this);
        Refresh();
    }

    void Refresh()
    {
        gameObject.SetActive(!EndingRuntime.Remembered);
    }
}
