using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// アウトゲームの左下の「復讐のツリー」ボタン（プレハブ Resources/Revenge/pf_ui_revengeTreeButton）の部品の参照。
/// 思い出したあとだけ出し、押すと復讐のツリーを開く。出し入れと押したときの処理は EndingHud が持つ。
/// 文字は Locale の revenge.open から入る。
/// プレハブは pf_buttonBase のバリアント（乗ると白い縁が出て大きく、押すと弾む）。開く音は EndingHud が鳴らすので、HButton の押した音は None。
/// </summary>
public class UI_RevengeTreeButton : MonoBehaviour
{
    public Button button;
    public TextMeshProUGUI label;
}
