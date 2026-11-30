using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 自動回収機。フィールドを飛び回り、落ちている資源を拾う小さなロボット。
/// スキル（CollectorUnlock）を取ると、BlockSession が 1 体出す。当たり判定は持たず、ボールやブロックには触れない。
/// ねらうのは、近くて低い（デッドラインに近い）資源。飛んでいる途中で近くを通った資源も拾う。
/// 拾う範囲は、カーソルと同じく磁石のスキルとマイルストーンで広がる。
/// </summary>
public class BlockCollector : MonoBehaviour
{
    const float ThinkInterval = 0.4f;

    [Header("動き")]
    [Tooltip("飛ぶ速さ（毎秒のワールド単位）。スキルの回収機の速さが 0.2 なら 1.2 倍")]
    [SerializeField] float moveSpeed = 1.6f;
    [Tooltip("速さが変わる勢い。大きいほど、きびきび動く")]
    [SerializeField] float acceleration = 9f;
    [Tooltip("資源を拾う半径（ワールド単位）。磁石のスキルで広がる")]
    [SerializeField] float pickRadius = 0.3f;
    [Tooltip("低い資源をどれだけ優先するか。0 なら近さだけで選ぶ。1 なら、デッドラインからの高さを距離と同じ重さで見る")]
    [SerializeField] float lowPriority = 0.6f;
    [Tooltip("フィールドの端とデッドラインから離しておく距離（ワールド単位）")]
    [SerializeField] float margin = 0.35f;

    [Header("見た目")]
    [Tooltip("絵の親。浮き沈みと傾きは、ここだけを動かす")]
    [SerializeField] Transform body;
    [SerializeField] SpriteRenderer propeller;
    [Tooltip("プロペラの絵。順に切り替えて、回っているように見せる")]
    [SerializeField] Sprite[] propellerFrames;
    [SerializeField] float propellerInterval = 0.06f;
    [SerializeField] SpriteRenderer face;
    [Tooltip("目を開けた絵と、まばたきの絵")]
    [SerializeField] Sprite faceOpen;
    [SerializeField] Sprite faceBlink;
    [SerializeField] float bobHeight = 0.05f;
    [SerializeField] float bobSpeed = 3f;
    [Tooltip("横へ飛ぶときの傾き（度）")]
    [SerializeField] float tilt = 14f;

    BlockSession session;
    ResourceCont target;
    Vector2 velocity;
    float thinkLeft;
    float propellerClock;
    float blinkClock;

    public float Speed => Mathf.Max(0.1f, moveSpeed) * (1f + SkillTreeBonus.CollectorSpeedRate);
    public float PickRadius => Mathf.Max(0.05f, pickRadius) * ResourceCont.PickupScale;

    public void Init(BlockSession owner)
    {
        session = owner;
        target = null;
        velocity = Vector2.zero;
        thinkLeft = 0f;
        blinkClock = Random.Range(1.5f, 3.5f);
    }

    void Update()
    {
        TickLook();
        if (session == null || !session.FieldMoving) return;

        var manager = EnemyGenerateManager.Inst;
        if (manager == null) return;

        PickNearby(manager.ActiveResources);
        Think(manager.ActiveResources);
        Move();
    }

    /// <summary>拾う範囲に入った資源を、ねらいかどうかに関わらず拾う。</summary>
    void PickNearby(IReadOnlyList<ResourceCont> resources)
    {
        float radius = PickRadius;
        bool picked = false;
        // Collect しても一覧からはすぐに消えない（プールに戻るのは吸い込み終わってから）。
        for (int i = 0; i < resources.Count; i++)
        {
            var resource = resources[i];
            if (resource == null || !resource.CanCollect) continue;
            Vector2 delta = (Vector2)resource.transform.position - (Vector2)transform.position;
            float reach = radius + resource.PickPadding;
            if (delta.sqrMagnitude > reach * reach) continue;
            resource.Collect(transform);
            picked = true;
        }
        if (picked)
            PlayPick();
    }

    void Think(IReadOnlyList<ResourceCont> resources)
    {
        thinkLeft -= Time.deltaTime;
        bool lost = target == null || !target.CanCollect;
        if (!lost && thinkLeft > 0f) return;

        thinkLeft = ThinkInterval;
        target = ChooseTarget(resources);
    }

    /// <summary>
    /// 近くて低い資源を選ぶ。たどり着く前にデッドラインへ落ちてしまうものは後回しにする。
    /// </summary>
    ResourceCont ChooseTarget(IReadOnlyList<ResourceCont> resources)
    {
        ResourceCont best = null;
        float bestScore = float.MaxValue;
        Vector2 here = transform.position;
        float bottom = session.PlayArea.yMin;
        float fall = Mathf.Max(0.01f, session.BlockFallSpeed);
        float reach = PickRadius;
        float speed = Speed;
        for (int i = 0; i < resources.Count; i++)
        {
            var resource = resources[i];
            if (resource == null || !resource.CanCollect) continue;

            Vector2 point = resource.transform.position;
            float distance = Vector2.Distance(here, point);
            float height = Mathf.Max(0f, point.y - bottom);
            float score = distance + height * lowPriority;
            if (Mathf.Max(0f, distance - reach) / speed > height / fall)
                score += 100f;
            if (score >= bestScore) continue;
            bestScore = score;
            best = resource;
        }
        return best;
    }

    void Move()
    {
        Vector2 here = transform.position;
        Vector2 wanted = Vector2.zero;
        if (target != null)
        {
            Vector2 delta = ClampPoint(target.transform.position) - here;
            // 近づいたら減速し、通り過ぎて行ったり来たりしないようにする。
            float distance = delta.magnitude;
            if (distance > 0.01f)
                wanted = delta / distance * Mathf.Min(Speed, distance * 6f);
        }
        velocity = Vector2.MoveTowards(velocity, wanted, acceleration * (1f + SkillTreeBonus.CollectorSpeedRate) * Time.deltaTime);
        here = ClampPoint(here + velocity * Time.deltaTime);
        transform.position = new Vector3(here.x, here.y, transform.position.z);
    }

    Vector2 ClampPoint(Vector2 point)
    {
        var area = session.PlayArea;
        point.x = Mathf.Clamp(point.x, area.xMin + margin, area.xMax - margin);
        point.y = Mathf.Clamp(point.y, area.yMin + margin, area.yMax - margin);
        return point;
    }

    void TickLook()
    {
        if (body != null)
        {
            body.localPosition = new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobHeight, 0f);
            float lean = -tilt * Mathf.Clamp(velocity.x / Speed, -1f, 1f);
            body.localRotation = Quaternion.Lerp(body.localRotation, Quaternion.Euler(0f, 0f, lean), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        if (propeller != null && propellerFrames != null && propellerFrames.Length > 0)
        {
            propellerClock += Time.deltaTime;
            int frame = Mathf.FloorToInt(propellerClock / Mathf.Max(0.01f, propellerInterval)) % propellerFrames.Length;
            propeller.sprite = propellerFrames[frame];
        }

        if (face != null && faceOpen != null && faceBlink != null)
        {
            blinkClock -= Time.deltaTime;
            if (blinkClock < -0.12f)
                blinkClock = Random.Range(1.5f, 3.5f);
            face.sprite = blinkClock < 0f ? faceBlink : faceOpen;
        }
    }

    /// <summary>拾ったとき、ぷにっと弾む。</summary>
    void PlayPick()
    {
        if (body == null || DOTween.IsTweening(body)) return;
        body.localScale = Vector3.one;
        body.DOPunchScale(new Vector3(0.14f, -0.12f, 0f), 0.2f, 4, 0.6f);
    }

    void OnDestroy()
    {
        if (body != null)
            body.DOKill();
    }
}
