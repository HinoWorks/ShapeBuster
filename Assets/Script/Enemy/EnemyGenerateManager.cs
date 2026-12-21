using System.Collections.Generic;
using UnityEngine;
using UniRx;

/// <summary>
/// ブロックが落とした資源の生成とプール。
/// </summary>
public class EnemyGenerateManager : MonoBehaviour
{
    public static EnemyGenerateManager Inst { get; private set; }

    readonly Dictionary<ResourceCont, Stack<ResourceCont>> resourcePools = new();
    readonly HashSet<ResourceCont> resourceParked = new();
    readonly List<ResourceCont> resourceActive = new();
    /// <summary>場に出ている資源（吸い込まれている途中のものも含む）。自動回収機が読む。</summary>
    public IReadOnlyList<ResourceCont> ActiveResources => resourceActive;

    ResourceEffects effects;
    /// <summary>粒と、拾った量の表示。プレハブがなければ null（演出なしで動く）。</summary>
    public ResourceEffects Effects
    {
        get
        {
            if (effects != null) return effects;
            var prefab = SOLoader.ResourceData != null ? SOLoader.ResourceData.effects : null;
            if (prefab != null)
                effects = Instantiate(prefab);
            return effects;
        }
    }

    void Awake()
    {
        if (Inst == null) { Inst = this; }
        else { Destroy(this); return; }
        GameEvent.GameState.SetGameState.Subscribe(OnGameState).AddTo(this);
    }

    void OnDestroy()
    {
        if (Inst == this) Inst = null;
    }

    void OnGameState(GameStateType state)
    {
        switch (state)
        {
            case GameStateType.InGame_End:
                // ランの記録を確定する前に、吸い込み途中の分を数える（購読の順番によらず、記録中に入るように）。
                FinishCollecting();
                Clear();
                break;
            case GameStateType.InGame_Ready:
            case GameStateType.Title:
            case GameStateType.OutGame:
                Clear();
                break;
        }
    }

    /// <summary>
    /// origin に出して、target へ弧を描いて弾け飛ばす。collectable が false なら、飛び終わるまで拾えない。
    /// value は何個分か。塊なら、粒が半径 grainSpread に弾けてから塊に集まる。
    /// </summary>
    public void SpawnBurstResource(Vector3 origin, Vector3 target, ResourceType resourceType, float fallSpeed, float duration, float arc, bool collectable, int value = 1, float grainSpread = 0f, bool hate = false)
    {
        var resource = SpawnLooseResource(origin, resourceType, fallSpeed, value);
        if (resource == null) return;
        // にくしみ（段 14）は、絵を替えて、拾ったときに裏のスキルツリーの資源として入れる。
        if (hate)
            resource.MakeHate();
        resource.Burst(target, duration, arc, collectable);
        if (grainSpread > 0f)
            resource.GatherFromGrains(origin, grainSpread);
    }

    public ResourceCont SpawnLooseResource(Vector3 origin, ResourceType resourceType, float fallSpeed = 1f, int value = 1)
    {
        var resourceData = SOLoader.ResourceData != null
            ? SOLoader.ResourceData.GetResourceData(resourceType)
            : null;
        var prefab = resourceData != null ? resourceData.resourceCont : null;
        if (prefab == null) return null;

        var resource = RentResource(prefab);
        resource.Activate(origin, resourceType, fallSpeed, value);
        resource.PlayAppear();
        resourceActive.Add(resource);
        return resource;
    }

    /// <summary>吸い込まれている途中の資源を、動きの終わりを待たずに数える。ランが終わるときに、片付けの前に呼ぶ。</summary>
    public void FinishCollecting()
    {
        if (resourceActive.Count == 0) return;
        var snapshot = resourceActive.ToArray();
        for (int i = 0; i < snapshot.Length; i++)
        {
            if (snapshot[i] != null && snapshot[i].isCollecting)
                snapshot[i].FinishCollectNow();
        }
    }

    public void Clear()
    {
        if (effects != null)
            effects.Clear();
        if (resourceActive.Count == 0) return;

        var snapshot = resourceActive.ToArray();
        for (int i = 0; i < snapshot.Length; i++)
        {
            if (snapshot[i] == null) continue;
            snapshot[i].Release();
        }
        resourceActive.Clear();
    }

    public void Return(ResourceCont resource)
    {
        if (resource == null || !resourceParked.Add(resource)) return;

        resourceActive.Remove(resource);
        resource.MarkInPool();
        resource.gameObject.SetActive(false);
        resource.transform.SetParent(transform, false);

        var key = resource.SourcePrefab;
        if (key == null)
        {
            resourceParked.Remove(resource);
            Destroy(resource.gameObject);
            return;
        }

        if (!resourcePools.TryGetValue(key, out var stack))
        {
            stack = new Stack<ResourceCont>();
            resourcePools[key] = stack;
        }
        stack.Push(resource);
    }

    ResourceCont RentResource(ResourceCont prefab)
    {
        if (resourcePools.TryGetValue(prefab, out var stack))
        {
            while (stack.Count > 0)
            {
                var pooled = stack.Pop();
                resourceParked.Remove(pooled);
                if (pooled == null) continue;
                return pooled;
            }
        }

        var resource = Instantiate(prefab, transform);
        resource.Bind(this, prefab);
        return resource;
    }
}
