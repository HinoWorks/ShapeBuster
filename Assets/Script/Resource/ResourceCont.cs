using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// 敵を倒したときに出るリソース。生成とプールは EnemyGenerateManager が行う。
/// 1 個で Value 個分の価値を持つ。5 個分からは塊の絵になる（分け方は ResourceClump）。
/// </summary>
[DisallowMultipleComponent]
public class ResourceCont : MonoBehaviour
{
    /// <summary>塊が集まるまでの、いちばん短い時間（秒）。</summary>
    const float GatherMinTime = 0.36f;
    /// <summary>集まる粒とほどける粒の数。集まる粒は中身と同じ数で、これより多くは出さない。</summary>
    const int GatherMax = 25;
    const int PullSmall = 5;
    const int PullBig = 10;
    /// <summary>この価値からは、大きな塊がよく光る。絵の大きさは変えない（ドットの粗さがそろわなくなるため）。</summary>
    const int HugeValue = 100;
    const float HugeSparkRate = 0.35f;

    EnemyGenerateManager owner;
    Rigidbody2D body;
    SpriteRenderer sprite;
    Sprite singleSprite;
    Vector3 singleScale = Vector3.one;
    int singleOrder;
    float sparkLeft;
    bool inPool;
    float fallSpeed = 1f;
    float linger;
    public bool isCollecting { get; private set; } = false;

    // 弾け飛び（宝箱など）。物理を止めて、時間から位置を決める。終わったら普段の落下へ戻る。
    Vector3 burstFrom;
    Vector3 burstTo;
    float burstArc;
    float burstDuration;
    float burstTime;
    float burstDrift;
    bool burstCollectable;
    /// <summary>弾け飛んでいる最中。</summary>
    public bool IsBursting => burstDuration > 0f;
    /// <summary>今、拾える。吸い込まれている途中と、飛び終わるまで拾えないもの（宝箱）は拾えない。</summary>
    public bool CanCollect => !inPool && !isCollecting && (!IsBursting || burstCollectable);
    /// <summary>拾える範囲の倍率（磁石のスキルとマイルストーン）。カーソルと自動回収機の両方に掛ける。</summary>
    public static float PickupScale => 1f + SkillTreeBonus.BlockMagnetRate + MilestoneBonus.PickupRange;
    // 吸い込まれる先。null ならカーソル。自動回収機が途中で消えたら、最後にいた所へ吸い込む。
    Transform collector;
    bool towardCollector;
    Vector3 collectorPoint;

    public ResourceType ResourceType { get; private set; }
    /// <summary>にくしみ（段 14 の敵が落とす、裏のスキルツリーの資源）。ResourceType の絵を借りて、絵だけ替えてある。</summary>
    public bool IsHate { get; private set; }
    /// <summary>何個分か。拾うと、この数だけもらえる。</summary>
    public int Value { get; private set; } = 1;
    /// <summary>絵の段階（ResourceClump.TierOf）。</summary>
    public int Tier { get; private set; }
    /// <summary>出すたびに変わる番号。プールから使い回されたことを、粒が見分けるのに使う。</summary>
    public int SpawnId { get; private set; }
    /// <summary>1 個の絵の大きさ（ワールド単位）。</summary>
    public float SingleSize { get; private set; } = 0.2f;
    /// <summary>塊は絵が大きいので、その分だけ拾える範囲を広げる（ワールド単位）。</summary>
    public float PickPadding => Tier == 2 ? 0.11f : Tier == 1 ? 0.08f : 0f;
    public ResourceCont SourcePrefab { get; private set; }

    /// <summary>場に出ている資源（拾われる前と、吸い込まれている途中）。案内の矢印（TutorialCollectArrow）が一番近いものを探すのに使う。</summary>
    public static readonly HashSet<ResourceCont> Active = new();
    /// <summary>絵（SpriteRenderer）。塊は段階で大きさが変わる。</summary>
    public SpriteRenderer Sprite => sprite;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        sprite = GetComponentInChildren<SpriteRenderer>(true);
        if (sprite == null) return;
        singleSprite = sprite.sprite;
        singleScale = sprite.transform.localScale;
        singleOrder = sprite.sortingOrder;
        if (singleSprite != null)
            SingleSize = singleSprite.rect.width / singleSprite.pixelsPerUnit * singleScale.x;
    }

    public void Bind(EnemyGenerateManager manager, ResourceCont sourcePrefab)
    {
        owner = manager;
        SourcePrefab = sourcePrefab;
    }

    public void Activate(Vector3 worldPosition, ResourceType resourceType, float speed, int value = 1)
    {
        inPool = false;
        isCollecting = false;
        ResourceType = resourceType;
        IsHate = false;
        Value = Mathf.Max(1, value);
        SpawnId++;
        fallSpeed = Mathf.Max(0.01f, speed);
        linger = 0f;
        burstDuration = 0f;
        gameObject.SetActive(true);
        Active.Add(this);
        TutorialHints.NotifyResourceDropped();
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.position = worldPosition;
        ApplyLook();
        if (body != null)
        {
            body.simulated = true;
            body.position = worldPosition;
            body.linearVelocity = Vector2.down * fallSpeed;
        }
    }

    /// <summary>価値に合わせて絵を替える。塊の絵がない資源は、1 個の絵のまま。</summary>
    void ApplyLook()
    {
        Tier = 0;
        sparkLeft = Random.Range(0.4f, 1.6f);
        if (sprite == null) return;

        int tier = ResourceClump.TierOf(Value);
        var data = tier > 0 && SOLoader.ResourceData != null ? SOLoader.ResourceData.GetResourceData(ResourceType) : null;
        var clump = data == null ? null : tier == 2 ? data.clumpBig : data.clumpSmall;
        sprite.enabled = true;
        if (clump == null)
        {
            sprite.sprite = singleSprite;
            sprite.transform.localScale = singleScale;
            sprite.sortingOrder = singleOrder;
            return;
        }

        Tier = tier;
        sprite.sprite = clump;
        sprite.transform.localScale = Vector3.one;
        // 価値の高いものほど手前に出す。
        sprite.sortingOrder = singleOrder + tier;
    }

    /// <summary>
    /// にくしみにする。塊の絵は無いので、1 個の絵を価値に合わせて少し大きくする。
    /// 絵の大きさは、借りた資源の 1 個の絵と同じに合わせる。
    /// </summary>
    public void MakeHate()
    {
        IsHate = true;
        Tier = 0;
        var art = EndingArt.Hate;
        if (sprite == null || art == null) return;
        int tier = ResourceClump.TierOf(Value);
        float size = singleSprite != null ? singleSprite.rect.width / singleSprite.pixelsPerUnit : 1f;
        float artSize = art.rect.width / art.pixelsPerUnit;
        float grow = tier == 2 ? 1.6f : tier == 1 ? 1.3f : 1f;
        sprite.enabled = true;
        sprite.sprite = art;
        sprite.transform.localScale = singleScale * (size / Mathf.Max(0.0001f, artSize) * grow);
        sprite.sortingOrder = singleOrder + tier;
    }

    /// <summary>出た瞬間、小さい状態からぷるんと広がる。</summary>
    public void PlayAppear()
    {
        transform.localScale = Vector3.one * 0.35f;
        transform.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack).SetTarget(transform);
    }

    /// <summary>origin からたくさんの粒が弾けて、この塊に集まる。集まるまで塊の絵は出さない。Burst のあとに呼ぶ。</summary>
    public void GatherFromGrains(Vector3 origin, float spread)
    {
        if (Tier == 0 || sprite == null || owner == null) return;
        var effects = owner.Effects;
        if (effects == null || effects.Grains == null) return;

        float time = Mathf.Max(GatherMinTime, burstDuration);
        if (effects.Grains.Gather(this, origin, Mathf.Min(Value, GatherMax), spread, time) == 0) return;

        sprite.enabled = false;
        transform.DOKill();
        transform.localScale = Vector3.one;
        DOVirtual.DelayedCall(time * 0.85f, () =>
        {
            if (inPool || sprite == null) return;
            sprite.enabled = true;
            PlayAppear();
        }, false).SetTarget(transform);
    }

    /// <summary>大きな塊は、ときどき光る。</summary>
    void TickSpark()
    {
        if (Tier < 2 || sprite == null || !sprite.enabled) return;
        sparkLeft -= Time.deltaTime;
        if (sparkLeft > 0f) return;

        sparkLeft = Random.Range(0.8f, 2.2f) * (Value >= HugeValue ? HugeSparkRate : 1f);
        if (owner == null) return;
        var effects = owner.Effects;
        if (effects != null && effects.Grains != null)
            effects.Grains.Spark(this, Random.insideUnitCircle * 0.18f);
    }

    /// <summary>
    /// 今の位置から to へ弧を描いて飛ぶ。arc は弧の高さ（ワールド単位）。
    /// 飛んでいる間もフィールドと一緒に下へ流れるので、着地点も同じだけ下がる。
    /// collectable が false なら、飛び終わるまで拾えない（宝箱）。
    /// </summary>
    public void Burst(Vector3 to, float duration, float arc, bool collectable)
    {
        if (inPool) return;
        burstCollectable = collectable;
        burstFrom = transform.position;
        burstTo = new Vector3(to.x, to.y, burstFrom.z);
        burstArc = arc;
        burstDuration = Mathf.Max(0.01f, duration);
        burstTime = 0f;
        burstDrift = 0f;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
    }

    void TickBurst()
    {
        burstTime += Time.deltaTime;
        burstDrift += fallSpeed * Time.deltaTime;
        float t = Mathf.Clamp01(burstTime / burstDuration);
        // 横は勢いよく飛び出して減速し、縦は山なりに上がってから着地点へ下りる。
        float move = 1f - (1f - t) * (1f - t) * (1f - t);
        var pos = Vector3.LerpUnclamped(burstFrom, burstTo, move);
        pos.y += burstArc * 4f * t * (1f - t) - burstDrift;
        transform.position = pos;
        if (t < 1f) return;

        burstDuration = 0f;
        if (body != null)
        {
            body.simulated = true;
            body.position = pos;
            body.linearVelocity = Vector2.down * fallSpeed;
        }
    }

    void Update()
    {
        if (inPool || isCollecting) return;
        TickSpark();
        if (IsBursting)
        {
            TickBurst();
            if (IsBursting && !burstCollectable) return;
        }
        if (!PointerWorld.IsInsidePlayfield) return;

        var player = SO_Player.Current;
        float range = player.pickupRange * PickupScale + PickPadding;
        Vector2 delta = (Vector2)PointerWorld.Position - (Vector2)transform.position;
        if (delta.sqrMagnitude > range * range) return;
        Collect();
        TutorialHints.NotifyCursorCollected();
    }

    void OnDestroy()
    {
        Active.Remove(this);
    }

    void FixedUpdate()
    {
        if (inPool || isCollecting || IsBursting || body == null) return;

        var session = BlockSession.Inst;
        if (session != null)
            fallSpeed = Mathf.Max(0.01f, session.BlockFallSpeed);

        body.linearVelocity = Vector2.down * fallSpeed;
        if (body.position.y > DeadlineTop()) return;

        if (SkillTreeBonus.BlockLinger && linger <= 0f)
            linger = 0.4f;
        if (linger > 0f)
        {
            linger -= Time.fixedDeltaTime;
            body.linearVelocity = Vector2.zero;
            if (linger > 0f) return;
        }
        Release();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (inPool || isCollecting) return;
        if (!other.CompareTag("DeadLine")) return;
        if (SkillTreeBonus.BlockLinger && linger <= 0f)
            linger = 0.4f;
        if (linger > 0f) return;
        Release();
    }

    public void MarkInPool()
    {
        inPool = true;
    }

    /// <summary>Value 個分を獲得してプールへ戻す。塊は粒にほどけて吸い込まれる。プール済みなら何もしない。by を渡すと、カーソルではなくそこへ吸い込む（自動回収機）。</summary>
    public void Collect(Transform by = null)
    {
        if (inPool || isCollecting) return;

        isCollecting = true;
        collector = by;
        towardCollector = by != null;
        if (towardCollector)
            collectorPoint = by.position;
        burstDuration = 0f;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
        var start = transform.position;
        var cursor = CollectPoint(start.z);
        var awayDir = start - cursor;
        if (awayDir.sqrMagnitude < 0.0001f)
            awayDir = Vector3.up;
        else
            awayDir.Normalize();
        var player = SO_Player.Current;
        float kickDistance = player.collectKickDistance;
        float kickDuration = player.collectKickDuration;
        float pullDuration = player.collectPullDuration;
        Unravel(by, kickDuration, pullDuration);
        var away = start + awayDir * kickDistance;
        away.z = start.z;

        var pullFrom = away;
        DOTween.Sequence()
            .SetTarget(transform)
            .Append(transform.DOMove(away, kickDuration).SetEase(Ease.OutCubic))
            .AppendCallback(() => pullFrom = transform.position)
            .Append(DOTween.To(() => 0f, rate =>
            {
                transform.position = Vector3.LerpUnclamped(pullFrom, CollectPoint(pullFrom.z), rate);
            }, 1f, pullDuration).SetEase(Ease.InCubic))
            .OnComplete(() =>
            {
                if (inPool) return;
                // 価値が高いほど、大きく低い音にする。
                SoundManager.SE(SEType.ResourceCollect, 1f + 0.25f * Tier, 1f - 0.12f * Tier);
                Grant();
                var effects = owner != null ? owner.Effects : null;
                if (effects != null && effects.Labels != null)
                    effects.Labels.Show(ResourceType, Value, towardCollector, collector, IsHate);
                Release();
            });
    }

    /// <summary>拾った分を入れる。</summary>
    void Grant()
    {
        if (IsHate)
            EndingRuntime.GainHate(Value);
        else
            GameEvent.UI.PublishResourceMod_Ingame(ResourceType, Value);
    }

    /// <summary>
    /// 吸い込まれている途中なら、動きの終わりを待たずに数えてプールへ戻す。ランが終わって場を片付ける前に呼ぶ。
    /// 片付け（Release）で動きを止めると、終わりで数える処理が呼ばれず、拾った分が入らないため。音と数字の表示は出さない。
    /// </summary>
    public void FinishCollectNow()
    {
        if (inPool || !isCollecting) return;
        Grant();
        Release();
    }

    /// <summary>塊を粒にほどく。まだ粒が集まっている途中なら、その粒がそのまま付いてくるので何もしない。</summary>
    void Unravel(Transform by, float kickTime, float pullTime)
    {
        if (Tier == 0 || sprite == null || !sprite.enabled || owner == null) return;
        var effects = owner.Effects;
        if (effects == null || effects.Grains == null) return;
        if (effects.Grains.Pull(this, Tier == 2 ? PullBig : PullSmall, by, kickTime, pullTime))
            sprite.enabled = false;
    }

    Vector3 CollectPoint(float z)
    {
        if (!towardCollector) return CursorPoint(z);
        if (collector != null)
            collectorPoint = collector.position;
        return new Vector3(collectorPoint.x, collectorPoint.y, z);
    }

    static Vector3 CursorPoint(float z)
    {
        Vector3 point = PointerWorld.Position;
        point.z = z;
        return point;
    }

    /// <summary>管理者のプールへ戻す。管理者がいなければ破棄する。</summary>
    public void Release()
    {
        if (inPool) return;

        Active.Remove(this);
        inPool = true;
        isCollecting = false;
        collector = null;
        towardCollector = false;
        burstDuration = 0f;
        transform.DOKill();
        transform.localScale = Vector3.one;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
        if (owner != null)
            owner.Return(this);
        else
            Destroy(gameObject);
    }

    static float deadlineTop = float.NaN;

    static float DeadlineTop()
    {
        if (!float.IsNaN(deadlineTop)) return deadlineTop;

        var colliders = FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < colliders.Length; i++)
        {
            var col = colliders[i];
            if (col == null || !col.CompareTag("DeadLine")) continue;
            Vector3 center = col.transform.TransformPoint(col.offset);
            float height = Mathf.Abs(col.transform.lossyScale.y) * col.bounds.size.y;
            if (col is BoxCollider2D box)
                height = Mathf.Abs(col.transform.lossyScale.y) * box.size.y;
            deadlineTop = center.y + height * 0.5f;
            return deadlineTop;
        }

        deadlineTop = -4.75f;
        return deadlineTop;
    }
}
