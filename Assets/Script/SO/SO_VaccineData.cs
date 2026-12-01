using UnityEngine;

/// <summary>
/// ワクチンの値段。Unity のインスペクターで直す（シートからは読まない）。
/// 注ぐ回数と工程の数は、セーブと演出に関わるので VaccineRuntime の定数のまま。
/// </summary>
[CreateAssetMenu(menuName = "SO/VaccineData")]
public class SO_VaccineData : ScriptableObject
{
    /// <summary>アセットが無いときの合計の値段（DD）。</summary>
    public const int DefaultTotalCost = 1000;

    [Tooltip("ワクチンの完成に要る DD の合計。1 回に払う量は、これを注ぐ回数（10 回）で割ったもの。端数が出ないよう、10 の倍数に切り上げる")]
    [Delayed] public int totalCost = DefaultTotalCost;

#if UNITY_EDITOR
    void OnValidate()
    {
        totalCost = VaccineRuntime.RoundTotalCost(totalCost);
    }
#endif
}
