using UnityEngine;

/// <summary>資源の演出（粒と、拾った量の表示）。EnemyGenerateManager が SO_ResourceData のプレハブから 1 つ作る。</summary>
public class ResourceEffects : MonoBehaviour
{
    [SerializeField] ResourceGrains grains;
    [SerializeField] ResourcePickupLabels labels;

    public ResourceGrains Grains => grains;
    public ResourcePickupLabels Labels => labels;

    public void Clear()
    {
        if (grains != null) grains.Clear();
        if (labels != null) labels.Clear();
    }
}
