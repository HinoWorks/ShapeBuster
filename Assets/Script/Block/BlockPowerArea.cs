using UnityEngine;

/// <summary>
/// パワーアップエリア。この円の中から撃ったボールは、戻ってくるまで攻撃力が上がる（SkillTreeBonus.PowerAreaRate）。
/// スキル（PowerAreaUnlock）を取ると、BlockSession が 1 つ出す。当たり判定は持たない。
/// 数秒ごとに、点滅で知らせてから別の場所へ移る。中を基点に狙っている間は、移るまでの時間を止める。
/// ブロックが下りてきてかかったら、空いた場所があれば、時間を待たずに移る（ブロックの上からは撃てないため）。
/// </summary>
public class BlockPowerArea : MonoBehaviour
{
    enum Phase { Appear, Stay, Leave }

    /// <summary>ブロックがかかっていないか調べる間隔（秒）。</summary>
    const float CheckInterval = 0.5f;

    [Header("動き")]
    [Tooltip("半径（マス）。1 なら幅が 2 マス")]
    [SerializeField] float radiusCells = 1f;
    [Tooltip("1 か所にとどまる秒数。予告の時間を含む")]
    [SerializeField] float stayTime = 9f;
    [Tooltip("移る前に点滅して知らせる秒数")]
    [SerializeField] float warnTime = 1.5f;
    [Tooltip("前の場所から、これより離れた所へ移る（ワールド単位）。空きがなければ近くでもよい")]
    [SerializeField] float minMove = 3f;
    [SerializeField] float appearTime = 0.25f;
    [SerializeField] float leaveTime = 0.2f;

    [Header("見た目")]
    [Tooltip("絵の親。絵は designRadius の大きさで作り、実際の半径に合わせて拡大する")]
    [SerializeField] Transform body;
    [Tooltip("絵を作ったときの半径（ワールド単位）")]
    [SerializeField] float designRadius = 0.875f;
    [SerializeField] SpriteRenderer fill;
    [SerializeField] SpriteRenderer ring;
    [Tooltip("上へ流れる矢印")]
    [SerializeField] SpriteRenderer[] arrows;
    [SerializeField] Color color = new Color(1f, 0.36f, 0.72f, 1f);
    [Tooltip("カーソルが中にあるときと、中を基点に狙っているときの色")]
    [SerializeField] Color hotColor = new Color(1f, 0.72f, 0.9f, 1f);
    [SerializeField, Range(0f, 1f)] float fillAlpha = 0.22f;
    [SerializeField] float ringSpeed = 20f;
    [Tooltip("矢印が下から上まで流れる秒数")]
    [SerializeField] float arrowTime = 1.2f;
    [Tooltip("矢印が流れる高さ（designRadius に対する割合）")]
    [SerializeField] float arrowRange = 0.5f;
    [Tooltip("ここから撃った 1 発ごとに出す。順番に使い回す。上（+Y）が撃った向き")]
    [SerializeField] ParticleSystem[] launchEffects;

    BlockSession session;
    Phase phase;
    float clock;
    float arrowClock;
    float heat;
    float checkLeft;
    int nextEffect;

    public float Radius { get; private set; }
    /// <summary>1 か所にとどまる秒数。</summary>
    public float StayTime => Mathf.Max(warnTime, stayTime);

    public void Init(BlockSession owner)
    {
        session = owner;
        Radius = Mathf.Max(0.1f, owner.CellSize * radiusCells);
        owner.TryPickPowerAreaPoint(null, Radius, StayTime, minMove, out var point);
        MoveTo(point);
        RefreshLook();
    }

    /// <summary>この点から撃つと効果がつく。消えていく途中は含めない。</summary>
    public bool Contains(Vector2 point)
    {
        return phase != Phase.Leave && ((Vector2)transform.position - point).sqrMagnitude <= Radius * Radius;
    }

    /// <summary>ここから 1 発撃った。</summary>
    public void PlayLaunch(Vector2 point, Vector2 direction)
    {
        if (launchEffects == null || launchEffects.Length == 0) return;
        var effect = launchEffects[nextEffect];
        nextEffect = (nextEffect + 1) % launchEffects.Length;
        if (effect == null) return;
        effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        effect.transform.SetPositionAndRotation(point, Quaternion.FromToRotation(Vector3.up, direction));
        effect.Play(true);
    }

    void MoveTo(Vector2 point)
    {
        transform.position = new Vector3(point.x, point.y, transform.position.z);
        phase = Phase.Appear;
        clock = 0f;
    }

    void Update()
    {
        if (session == null) return;
        if (session.FieldMoving)
            Tick();
        RefreshLook();
    }

    void Tick()
    {
        // 中を基点に狙っている間は動かない。撃つ直前に逃げないようにする。
        if (session.AimingInPowerArea) return;

        clock += Time.deltaTime;
        switch (phase)
        {
            case Phase.Appear:
                if (clock < appearTime) return;
                phase = Phase.Stay;
                clock = 0f;
                break;
            case Phase.Stay:
                // ブロックがかかって、ほかに空いた場所があれば、予告へ進める。なければ動かない（動き続けてしまうため）。
                float warnStart = StayTime - warnTime;
                checkLeft -= Time.deltaTime;
                if (clock < warnStart && checkLeft <= 0f)
                {
                    checkLeft = CheckInterval;
                    if (session.PowerAreaBlocked(transform.position, Radius * 0.5f, 0f)
                        && session.TryPickPowerAreaPoint(transform.position, Radius, StayTime, minMove, out _))
                        clock = warnStart;
                }
                if (clock < StayTime) return;
                phase = Phase.Leave;
                clock = 0f;
                break;
            case Phase.Leave:
                if (clock < leaveTime) return;
                session.TryPickPowerAreaPoint(transform.position, Radius, StayTime, minMove, out var next);
                MoveTo(next);
                break;
        }
    }

    void RefreshLook()
    {
        float size = 1f;
        if (phase == Phase.Appear)
        {
            // 少し行き過ぎてから戻る。
            float t = Mathf.Clamp01(clock / Mathf.Max(0.01f, appearTime)) - 1f;
            size = 1f + 2.7f * t * t * t + 1.7f * t * t;
        }
        else if (phase == Phase.Leave)
            size = 1f - Mathf.Clamp01(clock / Mathf.Max(0.01f, leaveTime));
        if (body != null)
            body.localScale = Vector3.one * (Mathf.Max(0f, size) * Radius / Mathf.Max(0.01f, designRadius));

        bool hot = session.AimingInPowerArea || (PointerWorld.IsInsidePlayfield && !session.IsAiming && Contains(PointerWorld.Position));
        heat = Mathf.MoveTowards(heat, hot ? 1f : 0f, Time.deltaTime * 8f);
        var tint = Color.Lerp(color, hotColor, heat);

        // 移る前は、だんだん速く点滅する。
        float show = 1f;
        float left = StayTime - clock;
        if (phase == Phase.Stay && left < warnTime)
        {
            float k = 1f - left / Mathf.Max(0.01f, warnTime);
            show = Mathf.Lerp(1f, 0.25f, 0.5f - 0.5f * Mathf.Cos(k * (1f + k) * 3f * Mathf.PI * 2f));
        }

        Paint(fill, tint, fillAlpha * Mathf.Lerp(1f, 1.8f, heat) * show);
        Paint(ring, tint, show);
        if (ring != null)
            ring.transform.Rotate(0f, 0f, -ringSpeed * Mathf.Lerp(1f, 3f, heat) * Time.deltaTime);

        if (arrows == null || arrows.Length == 0) return;
        arrowClock = Mathf.Repeat(arrowClock + Time.deltaTime * Mathf.Lerp(1f, 1.8f, heat) / Mathf.Max(0.05f, arrowTime), 1f);
        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i] == null) continue;
            float t = Mathf.Repeat(arrowClock + i / (float)arrows.Length, 1f);
            arrows[i].transform.localPosition = new Vector3(0f, Mathf.Lerp(-1f, 1f, t) * arrowRange * designRadius, 0f);
            Paint(arrows[i], tint, Mathf.Sin(t * Mathf.PI) * show);
        }
    }

    static void Paint(SpriteRenderer target, Color tint, float alpha)
    {
        if (target == null) return;
        tint.a = Mathf.Clamp01(alpha);
        target.color = tint;
    }
}
