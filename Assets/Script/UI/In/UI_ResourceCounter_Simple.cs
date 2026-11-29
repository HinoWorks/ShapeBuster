using UnityEngine;
using System.Numerics;
using TMPro;
using UnityEngine.UI;


public class UI_ResourceCounter_Simple : MonoBehaviour
{
    [SerializeField] ResourceType resourceType;
    public ResourceType ResourceType => resourceType;

    [Space(10)]
    [SerializeField] Image icon;
    [SerializeField] TextMeshProUGUI tmp_resourceCount;
    [SerializeField] Color color_enough;
    [SerializeField] Color color_notEnough;

    void Awake()
    {
        // 親が非表示のまま SetCount されると、Awake は表示した瞬間に後から動く。ここで数字を初期化すると上書きしてしまうので、アイコンだけ入れる。
        icon.sprite = SOLoader.ResourceData.GetResourceData(resourceType).icon;
    }


    /// <summary>
    /// リザルトなど、確定した所持数をそのまま出す。
    /// </summary>
    public void SetCount(BigInteger count, bool isEnabled = true)
    {
        if (icon != null) icon.enabled = true;
        tmp_resourceCount.text = resourceType == ResourceType.DD
            ? ConvertMine.FormatUnits(count)
            : StaticManager.Get_BigintegerToString(count);
        tmp_resourceCount.color = isEnabled ? color_enough : color_notEnough;
    }

    /// <summary>まだ入手したことのない資源。種類と個数の代わりに ?? を出す。</summary>
    public void SetUnknown()
    {
        if (icon != null) icon.enabled = false;
        tmp_resourceCount.text = "??";
        tmp_resourceCount.color = color_notEnough;
    }


}
