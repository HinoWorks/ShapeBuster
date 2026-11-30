using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 資源の塊の、見た目だけの粒。拾えず、当たり判定もない。全部の粒を 1 つのメッシュで描く。
/// - 集まる粒：倒した所からたくさん弾け、塊へ吸い込まれる。落ちた量が減って見えないようにする。
/// - ほどける粒：塊を拾ったとき、粒に分かれてカーソル（か自動回収機）へ吸い込まれる。
/// - きらめき：大きな塊の上で、ときどき光る。
/// 絵は resource_grains.png（横に 7 マス。ResourceType の順に 6 つ、最後がきらめき）。
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ResourceGrains : MonoBehaviour
{
    enum Mode { Gather, Pull, Spark }

    struct Grain
    {
        public Mode mode;
        public int cell;
        public float size;
        public float delay;
        public float time;
        public float duration;
        /// <summary>外へ飛び出している時間の割合。残りで goal へ吸い込まれる。</summary>
        public float split;
        public Vector2 from;
        public Vector2 mid;
        public Vector2 position;
        // 集まる先、きらめきが付く塊。使い回されたら spawnId が変わるので、最後にいた所（goal）を使う。
        public ResourceCont target;
        public int spawnId;
        public Vector2 goal;
        // 吸い込まれる先。towardCollector でなければカーソル。
        public Transform collector;
        public bool towardCollector;
    }

    const int Columns = 7;
    const int SparkCell = 6;
    /// <summary>1 マスは 36 ドットで、絵は真ん中の 32 ドット。</summary>
    const float CellPadding = 36f / 32f;

    [Tooltip("同時に出せる粒の数。超えた分は出さない")]
    [SerializeField] int capacity = 700;
    [Tooltip("集まる粒が、外へ飛び出している時間の割合")]
    [SerializeField, Range(0.1f, 0.9f)] float gatherSplit = 0.5f;
    [Tooltip("ほどけた粒が、吸い込まれる前に散らばる距離（ワールド単位）")]
    [SerializeField] float pullScatter = 0.35f;
    [Tooltip("ほどけた粒を、ずらして吸い込む時間（秒）")]
    [SerializeField] float pullDelay = 0.08f;
    [Tooltip("きらめきの大きさ（ワールド単位）")]
    [SerializeField] float sparkSize = 0.2f;
    [SerializeField] float sparkTime = 0.45f;

    Grain[] grains;
    int count;
    Mesh mesh;
    MeshRenderer view;
    Vector3[] vertices;
    Vector2[] uvs;

    public int Count => count;

    void Awake()
    {
        int max = Mathf.Max(1, capacity);
        grains = new Grain[max];
        vertices = new Vector3[max * 4];
        uvs = new Vector2[max * 4];
        var colors = new Color32[max * 4];
        var triangles = new int[max * 6];
        for (int i = 0; i < max; i++)
        {
            for (int k = 0; k < 4; k++)
                colors[i * 4 + k] = new Color32(255, 255, 255, 255);
            int v = i * 4;
            int t = i * 6;
            triangles[t] = v;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = v + 2;
            triangles[t + 3] = v;
            triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }

        mesh = new Mesh { name = "ResourceGrains" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors32 = colors;
        mesh.triangles = triangles;
        // 位置は毎フレーム変わるので、はみ出して消えないよう広く取っておく。
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        view = GetComponent<MeshRenderer>();
        view.enabled = false;
    }

    void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }

    public void Clear()
    {
        count = 0;
        if (view != null)
            view.enabled = false;
    }

    /// <summary>origin から amount 個が半径 spread に弾け、duration 秒で target に集まる。出せた数を返す。</summary>
    public int Gather(ResourceCont target, Vector2 origin, int amount, float spread, float duration)
    {
        int made = 0;
        for (; made < amount && count < grains.Length; made++)
        {
            var mid = origin + Random.insideUnitCircle * spread;
            if (BlockSession.Inst != null)
            {
                var area = BlockSession.Inst.PlayArea;
                mid.x = Mathf.Clamp(mid.x, area.xMin + 0.1f, area.xMax - 0.1f);
            }
            Add(new Grain
            {
                mode = Mode.Gather,
                cell = (int)target.ResourceType,
                size = target.SingleSize * CellPadding,
                duration = duration * Random.Range(0.85f, 1f),
                split = gatherSplit,
                from = origin,
                mid = mid,
                target = target,
                spawnId = target.SpawnId,
                goal = target.transform.position,
            });
        }
        return made;
    }

    /// <summary>
    /// 塊が amount 個の粒にほどけ、少し散らばってから吸い込まれる。collector が null ならカーソルへ。
    /// 全部を出せないときは 1 つも出さず、false を返す。
    /// </summary>
    public bool Pull(ResourceCont source, int amount, Transform collector, float kickTime, float pullTime)
    {
        if (count + amount > grains.Length) return false;

        Vector2 center = source.transform.position;
        float turn = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < amount; i++)
        {
            float angle = turn + Mathf.PI * 2f * i / amount;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Add(new Grain
            {
                mode = Mode.Pull,
                cell = (int)source.ResourceType,
                size = source.SingleSize * CellPadding,
                delay = pullDelay * i / amount,
                duration = Mathf.Max(0.05f, kickTime + pullTime),
                split = Mathf.Clamp(kickTime / Mathf.Max(0.05f, kickTime + pullTime), 0.1f, 0.9f),
                from = center + direction * 0.06f,
                mid = center + direction * (pullScatter * Random.Range(0.7f, 1.1f)),
                collector = collector,
                towardCollector = collector != null,
                goal = collector != null ? (Vector2)collector.position : (Vector2)PointerWorld.Position,
            });
        }
        return true;
    }

    /// <summary>target の上で 1 回光る。offset は塊の中心からの位置。</summary>
    public void Spark(ResourceCont target, Vector2 offset)
    {
        if (count >= grains.Length) return;
        Add(new Grain
        {
            mode = Mode.Spark,
            cell = SparkCell,
            size = sparkSize,
            duration = Mathf.Max(0.05f, sparkTime),
            mid = offset,
            target = target,
            spawnId = target.SpawnId,
            goal = target.transform.position,
        });
    }

    void Add(Grain grain)
    {
        grain.position = grain.mode == Mode.Spark ? grain.goal + grain.mid : grain.from;
        grains[count++] = grain;
    }

    void LateUpdate()
    {
        if (count == 0)
        {
            if (view.enabled) view.enabled = false;
            return;
        }

        float delta = Time.deltaTime;
        for (int i = count - 1; i >= 0; i--)
        {
            if (Step(ref grains[i], delta)) continue;
            // 並び順は問わないので、最後の粒で埋める。
            grains[i] = grains[--count];
        }
        Draw();
    }

    /// <summary>1 フレーム進める。終わったら false。</summary>
    bool Step(ref Grain grain, float delta)
    {
        if (grain.delay > 0f)
        {
            grain.delay -= delta;
            return true;
        }

        grain.time += delta;
        float t = grain.time / grain.duration;
        if (t >= 1f) return false;

        if (grain.mode == Mode.Pull)
        {
            if (!grain.towardCollector)
                grain.goal = PointerWorld.Position;
            else if (grain.collector != null)
                grain.goal = grain.collector.position;
        }
        else if (grain.target != null && grain.target.SpawnId == grain.spawnId && grain.target.gameObject.activeSelf)
            grain.goal = grain.target.transform.position;
        else if (grain.mode == Mode.Spark)
            return false;

        if (grain.mode == Mode.Spark)
        {
            grain.position = grain.goal + grain.mid;
            return true;
        }

        if (t < grain.split)
        {
            // 勢いよく飛び出して、ゆっくりになる。
            float rest = 1f - t / grain.split;
            grain.position = Vector2.LerpUnclamped(grain.from, grain.mid, 1f - rest * rest * rest);
        }
        else
        {
            float move = (t - grain.split) / (1f - grain.split);
            grain.position = Vector2.LerpUnclamped(grain.mid, grain.goal, move * move * move);
        }
        return true;
    }

    void Draw()
    {
        if (count == 0)
        {
            view.enabled = false;
            return;
        }

        const float cellWidth = 1f / Columns;
        for (int i = 0; i < count; i++)
        {
            ref var grain = ref grains[i];
            float half = grain.size * 0.5f;
            if (grain.mode == Mode.Spark)
                half *= Mathf.Sin(Mathf.Clamp01(grain.time / grain.duration) * Mathf.PI);
            float x = grain.position.x;
            float y = grain.position.y;
            int v = i * 4;
            vertices[v] = new Vector3(x - half, y - half);
            vertices[v + 1] = new Vector3(x - half, y + half);
            vertices[v + 2] = new Vector3(x + half, y + half);
            vertices[v + 3] = new Vector3(x + half, y - half);
            float left = grain.cell * cellWidth;
            uvs[v] = new Vector2(left, 0f);
            uvs[v + 1] = new Vector2(left, 1f);
            uvs[v + 2] = new Vector2(left + cellWidth, 1f);
            uvs[v + 3] = new Vector2(left + cellWidth, 0f);
        }

        const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
        mesh.SetVertices(vertices, 0, vertices.Length, flags);
        mesh.SetUVs(0, uvs, 0, uvs.Length, flags);
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6), flags);
        view.enabled = true;
    }
}
