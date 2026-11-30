using UnityEngine;
using System.Collections.Generic;
using System;

[System.Serializable]
public class ResourceData
{
    public ResourceType resourceType;
    public Sprite icon;
    public ResourceCont resourceCont;
    [Tooltip("5 個分以上の塊の絵。空なら 1 個の絵のまま（その場に落ちない資源）")]
    public Sprite clumpSmall;
    [Tooltip("25 個分以上の塊の絵")]
    public Sprite clumpBig;
    public string memo;
}

[CreateAssetMenu(menuName = "SO/ResourceData")]
public class SO_ResourceData : ScriptableObject
{
    public ResourceData[] resourceDatas;

    [Header("塊にまとめる（画面に出す数を減らす。合計は変わらない）")]
    [Tooltip("1 体から落ちる数がこれ以下なら、まとめない")]
    public int keepSingles = 12;
    [Tooltip("1 体から画面に出す数の上限")]
    public int dropMax = 24;
    [Tooltip("場の資源がこの数を超えたら、1 体から出す数を減らし始める")]
    public int fieldSoft = 200;
    [Tooltip("場の資源がこの数になったら、1 体から 1 個だけ出す（4 以下しか落ちないときは、まとめずに出す）")]
    public int fieldMax = 400;
    [Tooltip("粒と、拾った量の表示")]
    public ResourceEffects effects;

    public ResourceData GetResourceData(ResourceType resourceType)
    {
        var data = Array.Find(resourceDatas, data => data.resourceType == resourceType);
        return data;
    }
}
