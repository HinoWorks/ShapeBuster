using UnityEngine;

/// <summary>
/// 資源を拾う案内（TutorialHints の 1002）の間だけ、資源 1 つの上に下向きの矢印を出す。
/// 指す資源は、カーソルに一番近いもの。拾われたり消えたりするまでは同じものを指し続け、なくなったら次に近いものへ移る。
/// 案内が終わったら（カーソルで 1 つ拾ったら）消える。TutorialHints が最初に要るときに作る。
/// </summary>
public class TutorialCollectArrow : MonoBehaviour
{
    const string SpritePath = "Tutorial/tutorial_arrow";
    /// <summary>資源より手前、拾った量の表示（9）より手前。LevelDesign/README.md の「インゲームの表示順」。</summary>
    const int SortingOrder = 10;
    /// <summary>資源の絵の上端から、矢印の先までのすき間（ワールド単位）。</summary>
    const float Gap = 0.06f;
    const float BobHeight = 0.08f;
    const float BobSpeed = 6f;

    static TutorialCollectArrow inst;

    SpriteRenderer view;
    ResourceCont target;
    int targetSpawnId;

    /// <summary>まだなければ作る。</summary>
    public static void Ensure()
    {
        if (inst != null) return;
        var sprite = Resources.Load<Sprite>(SpritePath);
        if (sprite == null)
        {
            Debug.LogWarning($"案内の矢印の絵がありません：Resources/{SpritePath}");
            return;
        }
        var go = new GameObject("TutorialCollectArrow");
        inst = go.AddComponent<TutorialCollectArrow>();
        inst.view = go.AddComponent<SpriteRenderer>();
        inst.view.sprite = sprite;
        inst.view.sortingOrder = SortingOrder;
        inst.view.enabled = false;
    }

    void OnDestroy()
    {
        if (inst == this) inst = null;
    }

    void LateUpdate()
    {
        if (!TutorialHints.CollectPending || !PointerWorld.IsInsidePlayfield)
        {
            Hide();
            return;
        }

        if (!IsValid(target))
            target = FindNearest();
        if (target == null)
        {
            Hide();
            return;
        }

        var sr = target.Sprite;
        if (sr != null && view.sharedMaterial != sr.sharedMaterial)
            view.sharedMaterial = sr.sharedMaterial;   // 資源と同じ光の当たり方にする

        float top = sr != null ? sr.bounds.extents.y : target.SingleSize * 0.5f;
        float half = view.sprite.bounds.extents.y;
        float bob = BobHeight * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * BobSpeed));
        var p = target.transform.position;
        transform.position = new Vector3(p.x, p.y + top + Gap + half + bob, p.z);
        view.enabled = true;
    }

    bool IsValid(ResourceCont r)
    {
        // プールから使い回されたものは、別の資源として扱う。
        return r != null && r.CanCollect && r.SpawnId == targetSpawnId;
    }

    ResourceCont FindNearest()
    {
        Vector2 cursor = PointerWorld.Position;
        ResourceCont best = null;
        float bestDist = float.MaxValue;
        foreach (var r in ResourceCont.Active)
        {
            if (r == null || !r.CanCollect) continue;
            float d = ((Vector2)r.transform.position - cursor).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = r;
            }
        }
        targetSpawnId = best != null ? best.SpawnId : 0;
        return best;
    }

    void Hide()
    {
        target = null;
        if (view != null && view.enabled)
            view.enabled = false;
    }
}
