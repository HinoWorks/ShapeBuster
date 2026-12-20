using UnityEngine;

/// <summary>
/// アウトゲームのヘッダー右上、オプションのボタンの下にある「タイトルに戻る」ボタン。
/// 押すと、ほかの画面の切り替えと同じ幕を通ってタイトルへ戻る。進行は変わるたびに保存しているので、確認は出さない。
/// 同じ GameObject の HButton に、押したときの処理をつなぐ。
/// </summary>
[RequireComponent(typeof(HButton))]
public class UI_BackToTitleButton : MonoBehaviour
{
    void Awake()
    {
        GetComponent<HButton>().onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        var watcher = GameWatcher.Inst;
        if (watcher == null || watcher.currentGameState != GameStateType.OutGame) return;
        // 画面の切り替え中・結末やワクチンの演出中は戻らない。
        if (watcher.IsChangingScreen || EndingFlow.Playing || VaccineEnding.Playing) return;
        ConvertMine.Flush();
        watcher.ChangeScreen(GameStateType.Title);
    }
}
