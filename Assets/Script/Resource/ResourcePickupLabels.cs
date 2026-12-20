using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 拾った量の表示（アイコンと「+75」）。続けて拾った分は、資源の種類ごとに 1 つの数字へ足していく。
/// カーソルで拾った分はカーソルの右上に、自動回収機が拾った分は回収機の上に小さく出す。
/// </summary>
public class ResourcePickupLabels : MonoBehaviour
{
    [SerializeField] ResourcePickupLabel prefab;
    [Tooltip("カーソルから見た、いちばん下の行の位置（ワールド単位）")]
    [SerializeField] Vector2 cursorOffset = new Vector2(0.4f, 0.35f);
    [Tooltip("自動回収機から見た、いちばん下の行の位置（ワールド単位）")]
    [SerializeField] Vector2 collectorOffset = new Vector2(-0.2f, 0.45f);
    [SerializeField] float rowHeight = 0.3f;
    [SerializeField] float collectorScale = 0.75f;
    [Tooltip("フィールドの右端から離す距離。数字が端で切れないようにする")]
    [SerializeField] float rightMargin = 1.1f;

    readonly List<ResourcePickupLabel> labels = new();
    Transform collector;
    Vector2 collectorPoint;

    /// <summary>by は拾った自動回収機。カーソルで拾ったなら null。</summary>
    public void Show(ResourceType type, int amount, bool byCollector, Transform by, bool hate = false)
    {
        if (prefab == null || amount <= 0) return;

        if (byCollector && by != null)
        {
            collector = by;
            collectorPoint = by.position;
        }

        ResourcePickupLabel free = null;
        for (int i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            if (!label.Playing)
            {
                free = label;
                continue;
            }
            if (label.Type != type || label.Hate != hate || label.ByCollector != byCollector || label.Fading) continue;
            label.Add(amount);
            return;
        }

        if (free == null)
        {
            free = Instantiate(prefab, transform);
            labels.Add(free);
        }
        int row = FreeRow(byCollector);
        free.Play(type, amount, byCollector, row, byCollector ? collectorScale : 1f, hate);
        Place(free);
    }

    public void Clear()
    {
        for (int i = 0; i < labels.Count; i++)
            labels[i].Stop();
        collector = null;
    }

    int FreeRow(bool byCollector)
    {
        for (int row = 0; ; row++)
        {
            bool used = false;
            for (int i = 0; i < labels.Count && !used; i++)
                used = labels[i].Playing && !labels[i].Fading && labels[i].ByCollector == byCollector && labels[i].Row == row;
            if (!used) return row;
        }
    }

    void LateUpdate()
    {
        if (collector != null)
            collectorPoint = collector.position;
        for (int i = 0; i < labels.Count; i++)
        {
            if (!labels[i].Playing) continue;
            // 消えるときは、その場で上へ流す。
            if (!labels[i].Fading)
                Place(labels[i]);
        }
    }

    void Place(ResourcePickupLabel label)
    {
        Vector2 point = label.ByCollector
            ? collectorPoint + collectorOffset
            : (Vector2)PointerWorld.Position + cursorOffset;
        point.y += rowHeight * label.Row * (label.ByCollector ? collectorScale : 1f);
        if (BlockSession.Inst != null)
            point.x = Mathf.Min(point.x, BlockSession.Inst.PlayArea.xMax - rightMargin);
        label.SetPosition(point);
    }
}
