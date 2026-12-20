using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 復讐のツリーの上の、にくしみのアイコンと数。マウスを乗せると説明（<see cref="UI_ResourceTooltip"/>）を出す。
/// 文言は SO_Locale の revenge.currency / .desc / .source。
/// </summary>
public class HateTooltipHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        UI_ResourceTooltip.Show((RectTransform)transform,
            Loc.Content("revenge.currency", "にくしみ"),
            Loc.Content("revenge.currency.desc", ""),
            Loc.Content("revenge.currency.source", ""));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UI_ResourceTooltip.Hide((RectTransform)transform);
    }

    void OnDisable()
    {
        UI_ResourceTooltip.Hide((RectTransform)transform);
    }
}
