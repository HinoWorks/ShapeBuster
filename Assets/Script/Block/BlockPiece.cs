using DG.Tweening;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ブロック1個。プレハブのマス数、色、HP倍率、壊れない設定を使う。
/// 見た目は BlockLevelFill。ボスのプレハブは BlockBossFill（大きなゾンビの顔）を使う。
/// 現在レベルの色を下から塗り、空きは一つ下の色。レベル1の空きは透過。
/// 輪郭の太さはスケールが変わっても同じにする。
/// 被弾で白く光り、一瞬大きくなる。破壊時も同じ演出を出し、その場に破壊エフェクトを出す。
/// 装甲は下端か左右の端だけを受けない。出現のたびにどちらかになる（armorBottomOnly なら、いつも下）。再生はヒットが途切れると失った段を戻す。
/// </summary>
public class BlockPiece : MonoBehaviour
{
    const string LevelShader = "ShapeBuster/BlockLevelFill";
    const string BossShader = "ShapeBuster/BlockBossFill";
    const string StoneShader = "ShapeBuster/BlockStoneFill";
    const float HitHold = 0.05f;
    const float HitReturn = 0.08f;
    const float HitScale = 1.18f;
    const float FlashFade = 0.09f;
    /// <summary>殻のドットを本体のドットの何分の一にするか。2 なら半分の大きさ。</summary>
    const int ShellDetail = 2;

    static readonly int FillColorId = Shader.PropertyToID("_FillColor");
    static readonly int UnderColorId = Shader.PropertyToID("_UnderColor");
    static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
    static readonly int OutlineWidthXYId = Shader.PropertyToID("_OutlineWidthXY");
    static readonly int CellSpanId = Shader.PropertyToID("_CellSpan");
    static readonly int FlashId = Shader.PropertyToID("_Flash");
    static readonly int ZombieId = Shader.PropertyToID("_Zombie");
    static readonly int SeedId = Shader.PropertyToID("_Seed");
    static readonly int RegenGlowId = Shader.PropertyToID("_RegenGlow");
    static readonly int RegenChargeId = Shader.PropertyToID("_RegenCharge");
    static readonly int HealPulseId = Shader.PropertyToID("_HealPulse");
    static readonly int ArmorSideId = Shader.PropertyToID("_ArmorSide");
    static readonly int FaceRectId = Shader.PropertyToID("_FaceRect");
    static readonly int TurnAngleId = Shader.PropertyToID("_TurnAngle");
    static readonly int SplitSideId = Shader.PropertyToID("_SplitSide");
    static readonly int GhostFadeId = Shader.PropertyToID("_GhostFade");
    static readonly int ShellOpenId = Shader.PropertyToID("_ShellOpen");
    static readonly int ShellWarnId = Shader.PropertyToID("_ShellWarn");
    static readonly int ShellHitId = Shader.PropertyToID("_ShellHit");
    static readonly int VeinColorId = Shader.PropertyToID("_VeinColor");
    static readonly int PodCrackId = Shader.PropertyToID("_PodCrack");
    static readonly int FlinchId = Shader.PropertyToID("_Flinch");
    static readonly int GlassCrackId = Shader.PropertyToID("_GlassCrack");
    static readonly int ChestDamageId = Shader.PropertyToID("_ChestDamage");
    static readonly int AdultId = Shader.PropertyToID("_Adult");
    static readonly int CuredId = Shader.PropertyToID("_Cured");
    static readonly int EyeColorId = Shader.PropertyToID("_EyeColor");
    static readonly int MouthColorId = Shader.PropertyToID("_MouthColor");
    static readonly int CorruptionId = Shader.PropertyToID("_Corruption");
    static readonly int VeinStrengthId = Shader.PropertyToID("_VeinStrength");

    // 段 14 の大人（LevelDesign/TrueStory.md）。ワクチン②の前は黒い体に暗い赤の枠、クリーム色の笑い顔。
    // ②のあとは人の肌の色（個体ごとに 4 色から選ぶ）に灰色の枠、ふつうの顔。
    static readonly Color AdultBlack = new Color(0.15f, 0.13f, 0.16f, 1f);
    static readonly Color AdultBlackOutline = new Color(0.52f, 0.09f, 0.12f, 1f);
    static readonly Color AdultSmile = new Color(0.87f, 0.82f, 0.72f, 1f);
    static readonly Color[] AdultSkins =
    {
        new Color(0.93f, 0.78f, 0.65f, 1f),
        new Color(0.86f, 0.67f, 0.52f, 1f),
        new Color(0.71f, 0.51f, 0.37f, 1f),
        new Color(0.53f, 0.37f, 0.27f, 1f),
    };
    static readonly Color AdultHumanOutline = new Color(0.40f, 0.36f, 0.38f, 1f);
    static readonly Color AdultHumanEye = new Color(0.16f, 0.11f, 0.10f, 1f);
    static readonly Color AdultHumanMouth = new Color(0.62f, 0.33f, 0.32f, 1f);
    /// <summary>甲羅ボスの殻が回る前に、点滅して知らせる秒数。</summary>
    const float ShellWarnTime = 0.7f;
    /// <summary>すり抜けの前後に、見た目だけ先に薄くし始める秒数。</summary>
    const float GhostLead = 0.2f;
    /// <summary>せっかちが下りる前と、くるりが回る前に、震えて知らせる秒数。</summary>
    const float MoveWarnTime = 0.7f;
    /// <summary>せっかちが 1 マス下りるのにかかる秒数。</summary>
    const float StepMoveTime = 0.16f;
    /// <summary>くるりの絵が 90° 回るのにかかる秒数。</summary>
    const float SpinMoveTime = 0.2f;
    /// <summary>予告の震えの角度（度）。絵だけが震え、当たり判定は動かない。</summary>
    const float WarnShakeAngle = 7f;
    /// <summary>くるりの顔の大きさ（1 マスに対する割合）と、底辺の側へ寄せる量。</summary>
    const float SpinFaceSize = 5f / 9f;
    const float SpinFaceShift = 2f / 9f;
    static readonly int DotScaleId = Shader.PropertyToID("_DotScale");
    static readonly int ShellDotsId = Shader.PropertyToID("_Dots");
    static readonly int ShellThId = Shader.PropertyToID("_ShellTh");
    static readonly int ShellModeId = Shader.PropertyToID("_ShellMode");
    static readonly int ShellFlashId = Shader.PropertyToID("_Flash");

    static Material sharedFill;

    [Tooltip("横のマス数。ボスはこの幅に通常ブロックを出さない")]
    [SerializeField] int cellsX = 1;
    [Tooltip("縦のマス数。ボスはこの高さに通常ブロックを出さない")]
    [SerializeField] int cellsY = 1;
    [Tooltip("壊せない。デッドラインに触れても終了しない")]
    [SerializeField] bool solid;
    [Tooltip("出現しやすさ")]
    [SerializeField] float weight = 1f;
    [Tooltip("マス数による倍率に、さらに掛けるHP倍率")]
    [SerializeField] float hpScale = 1f;
    [Tooltip("ゾンビ図鑑の id（SO_BestiaryData）。0 なら、ブロックの性質から決める")]
    [SerializeField] int bestiaryId;
    [Tooltip("体の色。HP の量では変わらない。残り HP の割合だけ下から塗られ、減った分は透ける")]
    [SerializeField] Color bodyColor = new Color(0.64f, 0.72f, 0.60f, 1f);
    [Tooltip("0以上ならボス。ステージSOの bossIndex と一致させる。通常ブロックは -1")]
    [SerializeField] int bossIndex = -1;
    [Tooltip("下の面から来た弾はダメージにならない。爆発、レーザー、毒は通る。")]
    [SerializeField] bool armorBottom;
    [Tooltip("オンなら、装甲の殻はいつも下。オフなら、出現のたびに下か左右のどちらかになる。")]
    [SerializeField] bool armorBottomOnly;
    [Tooltip("ヒットが途切れてから、失った段を1つ戻すまでの秒数。0 なら再生しない。")]
    [SerializeField] float regenDelay;
    [Tooltip("0 より大きいと膨張。倒すと、この半径（マス）の中のブロックに爆発のダメージを与える。")]
    [SerializeField] float burstRadius;
    [Tooltip("爆発のダメージ。出現したときの自分の総 HP に掛ける倍率。")]
    [SerializeField] float burstDamageRate = 1f;
    [Tooltip("落とす資源の数に掛ける倍率。通常の AA と、overrideDrop の資源に掛かる。0 なら落とさない。分裂は親が 0、子が 0.5。")]
    [SerializeField] float rewardScale = 1f;
    [Tooltip("分裂。倒すと、このプレハブを splitCount 体その場に出す。空なら分裂しない。")]
    [SerializeField] BlockPiece splitInto;
    [Tooltip("分裂で出す数。横に並べる。")]
    [SerializeField] int splitCount = 2;
    [Tooltip("分裂した 1 体の総 HP。出現したときの自分の総 HP に掛ける倍率。")]
    [SerializeField] float splitHpRate = 0.4f;
    [Tooltip("1 マスに対する大きさ。分裂で出る小さいゾンビは 0.5。")]
    [SerializeField] float sizeScale = 1f;
    [Tooltip("オンなら、AA の代わりに dropResource を 1 個 × rewardScale 落とす。")]
    [SerializeField] bool overrideDrop;
    [SerializeField] ResourceType dropResource = ResourceType.EE;
    [Tooltip("0 より大きいと幽霊。実体でいる秒数。")]
    [SerializeField] float ghostSolidTime;
    [Tooltip("幽霊がすり抜けている秒数。この間はボールが当たらず、レーザーだけが当たる。")]
    [SerializeField] float ghostPhaseTime = 1.6f;
    [Tooltip("ガラス。割れると、その段で出るゾンビ（中に収まるもの）を出現重みで選んで、その場に出す。選べないときはこのプレハブを 1 マスに 1 体ずつ出す。空ならガラスではない")]
    [SerializeField] BlockPiece contents;
    [Tooltip("オンなら資源を落とさず、マイルストーンの破壊数にも数えない")]
    [SerializeField] bool noDrop;
    [Tooltip("宝箱。顔を描かず、揺れずに下りてくる。資源は通常の AA を、その段の 1 マスのゾンビの rewardScale 倍だけ落とす（大きさに関係なく 1 マスとして数える）。スキル（ChestSpawn）の割合で出し、中身はスキル（ChestReward）で増える")]
    [SerializeField] bool chest;
    [Tooltip("0 より大きいと甲羅ボス。殻の開いた面（下→右→上→左）が、この秒数ごとに回る。殻の面に当たったボールは弾かれる（ヘビーは貫通して、一部のダメージを与える）。爆発・レーザー・毒は殻を通る")]
    [SerializeField] float shellTurnTime;
    [Tooltip("ラスボス（継ぎはぎの王）。王冠の形（_Shape 4）で使う。HP が 2/3 になるとトゲが外れ、おとも（bossOrbiter）として周りを回る。1/3 になると、幽霊（ghostSolidTime・ghostPhaseTime）のようにときどき透ける")]
    [SerializeField] bool bossKing;
    [Tooltip("0 より大きいと再生ボス。額の種が溜まるまでの秒数。溜まると HP を回復する。HP が減っていないときは溜めない")]
    [SerializeField] float bossHealTime;
    [Tooltip("再生ボスの 1 回の回復量。出現したときの総 HP に掛ける倍率")]
    [SerializeField] float bossHealRate = 0.2f;
    [Tooltip("種が溜まる間に、この量（出現したときの総 HP に掛ける倍率）のダメージを与えると、種が割れて回復しない")]
    [SerializeField] float bossHealBreakRate = 0.06f;
    [Tooltip("種が割れたあと、また溜め始めるまでの秒数")]
    [SerializeField] float bossHealStun = 2.5f;
    [Tooltip("光ブロックのプレハブ。入れるとシールドボス。左右の壁ぎわに光ブロックを出し、光ブロックが残っている間はシールドでダメージを減らす（全部残っていれば 0、半分なら 50%）")]
    [SerializeField] BlockPiece shieldPylon;
    [Tooltip("シールドボス：光ブロックの数。2 なら左右に 1 個ずつ、1 なら左右のどちらか（出るたびに選ぶ）")]
    [Range(1, 2)]
    [SerializeField] int shieldPylonCount = 2;
    [Tooltip("シールドボス：光ブロックを全部壊してから、また出てくるまでの秒数")]
    [SerializeField] float shieldRespawnTime = 8f;
    [Tooltip("光ブロック自身。顔を描かず、デッドラインで失敗にならず、図鑑に数えない（資源とマイルストーンは noDrop で止める）")]
    [SerializeField] bool shieldPylonPart;
    [Tooltip("おとものプレハブ。入れるとおともボス。おともがボスの周りの楕円をゆっくり回り、ボールを跳ね返す。倒しても bossOrbitRespawn 秒で同じ場所に戻る")]
    [SerializeField] BlockPiece bossOrbiter;
    [Tooltip("おともボス：おともの数")]
    [SerializeField] int bossOrbitCount = 3;
    [Tooltip("おともボス：回る速さ（度／秒）")]
    [SerializeField] float bossOrbitSpeed = 40f;
    [Tooltip("おともボス：倒されたおともが戻るまでの秒数")]
    [SerializeField] float bossOrbitRespawn = 6f;
    [Tooltip("ボスの一部（おともなど）。デッドラインで失敗にならず、図鑑に数えない（資源とマイルストーンは noDrop で止める）")]
    [SerializeField] bool bossPart;
    [Tooltip("0 より大きいともぐもぐボス。口（顔の下のまん中）に当たったボールを、この秒数だけ食べてから下へ吐き出す。一度に 1 個")]
    [SerializeField] float bossEatTime;
    [Tooltip("もぐもぐボス：食べている間に口へ当てたときの、ダメージの倍率（弱点）")]
    [SerializeField] float bossEatWeakRate = 2.5f;
    [Tooltip("0 より大きいとうろうろボス。左右に行き来する速さ（1 秒に進むマス数）。壁かほかのブロックに着くと、少し止まって向きを変える")]
    [SerializeField] float bossWanderSpeed;
    [Tooltip("0 より大きいと召喚ボス。この秒数ごとに、自分の周りの空いたマスに、その段の雑魚（1 マスのもの）を 1 体呼ぶ")]
    [SerializeField] float bossSummonTime;
    [Tooltip("召喚ボスが呼んだ雑魚が、場にこの数だけ残っていたら、それ以上は呼ばない")]
    [SerializeField] int bossSummonMax = 8;
    [Tooltip("0 より大きいとせっかち。すぐ下が空いていると、この秒数ごとに 1 マス下りる")]
    [SerializeField] float stepInterval;
    [Tooltip("せっかちが下りる回数の上限")]
    [SerializeField] int stepMax = 3;
    [Tooltip("せっかちは、下りたあとの下端からデッドラインまでが、このマス数より近くなるなら下りない")]
    [SerializeField] float stepDeadlineCells = 3f;
    [Tooltip("0 より大きいとくるり。この秒数ごとに 90° 向きを変える。左・上・右を行き来し、せっかちと似る下は向かない。当たり判定は PolygonCollider2D（上向きの形）にする")]
    [SerializeField] float spinInterval;
    [Tooltip("くるりの輪郭。先が左・上・右を向いた順に 3 枚")]
    [SerializeField] Sprite[] spinSprites;
    [SerializeField] SpriteRenderer sprite;
    [Tooltip("装甲の板と山形。下から弾かれたとき白く光る。")]
    [SerializeField] SpriteRenderer[] plateMarks;
    [Tooltip("再生の中央印。溜まると大きくなる。")]
    [SerializeField] Transform regenMark;

    BlockSession session;
    MaterialPropertyBlock propertyBlock;
    int level = 1;
    int currentHp = 1;
    int barMax = 1;
    int stepHp = 1;
    int rewardCells;
    int placedX = 1;
    int placedY = 1;
    float half;
    float pushedWidth = -1f;
    float pushedFlash = -1f;
    int pushedX = -1;
    int pushedY = -1;
    float pushedSeed = -1f;
    float pushedPlate = -1f;
    float pushedArmor = -1f;
    float pushedFlinch = -1f;
    int pushedAdult = -1;
    bool pushedCured;
    /// <summary>当たったときのびくっの残り秒数（SO_BlockSession.hitFlinch）。0 以下なら、していない。</summary>
    float flinchLeft;
    /// <summary>びくっが終わってから、次にびくっとできるまでの残り秒数。</summary>
    float flinchCooldown;
    /// <summary>殻が弾いたときの白さ。0〜1。</summary>
    float plateWhite;
    /// <summary>はみ出して描く殻。下は Shell、左右は ShellLeft と ShellRight。</summary>
    SpriteRenderer[] shellParts;
    MaterialPropertyBlock shellBlock;
    /// <summary>顔の形と腐敗の模様を決める個体の種。出現のたびに変える。</summary>
    float faceSeed;
    Vector3 restScale = Vector3.one;
    Vector3 slotLocal;
    float stumbleClock;
    float stumblePeriod = 1.2f;
    float hold;
    float holdOnRecover;
    float lastParentY;
    bool stumbleReady;
    bool armorSides;
    const byte StumbleWalk = 0;
    const byte StumbleTrip = 1;
    const byte StumbleRecover = 2;
    byte stumblePhase;
    const float StumbleTripStart = 0.4f;
    const float StumbleTripEnd = 0.74f;
    const float StumbleMaxHold = 0.08f;

    public Vector3 PlacedScale => restScale;
    /// <summary>生成時のマス位置。つまずきで見た目がずれても、列の空き判定はここを使う。</summary>
    public Vector3 SlotLocalPosition => slotLocal;
    /// <summary>実際に置かれた横のマス数。入りきらないときは CellsX より小さく置かれることがある。</summary>
    public int PlacedCellsX => Mathf.Max(1, placedX);
    /// <summary>実際に置かれた縦のマス数。</summary>
    public int PlacedCellsY => Mathf.Max(1, placedY);
    public float PlacedLocalTop => slotLocal.y + restScale.y * 0.5f + (Orbits && session != null ? OrbitReachCells * session.CellSize : 0f);

    /// <summary>
    /// 等速では落ちず、周期で止まって、それからマスへ落ち直す。
    /// 止まれる距離には上限がある。速い落下でも隣のマスには入らない。
    /// </summary>
    void TickStumble()
    {
        if (!stumbleReady || !IsAlive || breaking) return;

        var parent = transform.parent;
        if (parent == null) return;

        float parentY = parent.position.y;
        float dropped = lastParentY - parentY;
        lastParentY = parentY;
        if (dropped < 0f) dropped = 0f;
        else if (dropped > 0.5f) dropped = 0.5f;

        stumbleClock += Time.deltaTime;
        if (stumbleClock >= stumblePeriod)
            stumbleClock -= stumblePeriod;
        float u = stumblePeriod > 0.01f ? stumbleClock / stumblePeriod : 0f;

        if (u < StumbleTripStart)
        {
            stumblePhase = StumbleWalk;
            hold = 0f;
        }
        else if (u < StumbleTripEnd)
        {
            if (stumblePhase != StumbleTrip)
                stumblePhase = StumbleTrip;
            hold = Mathf.Min(StumbleMaxHold, hold + dropped);
        }
        else
        {
            if (stumblePhase != StumbleRecover)
            {
                stumblePhase = StumbleRecover;
                holdOnRecover = hold;
            }
            float recover = (u - StumbleTripEnd) / (1f - StumbleTripEnd);
            hold = holdOnRecover * (1f - recover);
        }

        var pos = slotLocal;
        pos.y += hold + stepOffset;
        transform.localPosition = pos;
    }

    void PlaySpawnPop()
    {
        var target = restScale;
        transform.DOKill();
        transform.localScale = Vector3.zero;
        transform.DOScale(target, 0.2f).SetEase(Ease.OutBack).SetUpdate(true);
    }
    Color fillColor = Color.white;
    Color underColor = new Color(0f, 0f, 0f, 0f);
    Color pushedFill = new Color(-1f, -1f, -1f, -1f);
    Color pushedUnder = new Color(-1f, -1f, -1f, -1f);
    Color baseOutline = Color.white;
    float flash;
    float reactTime = -1f;
    bool breaking;
    bool outlineReady;
    int spawnLevel = 1;
    int spawnHp = 1;
    int spawnBar = 1;
    float regenTimer;
    float healTime;
    float healPulse;
    float plateFlash = -1f;
    Vector3 regenMarkScale = Vector3.one;
    Color[] plateColors;

    const float HealPop = 0.28f;
    /// <summary>せっかちとくるりが動く前の、輪郭の点滅の色。</summary>
    static readonly Color MoveHot = new Color(1f, 0.95f, 0.6f, 1f);
    static readonly Color RegenHot = new Color(0.55f, 0.9f, 1f, 1f);

    public int CellsX => Mathf.Max(1, cellsX);
    public int CellsY => Mathf.Max(1, cellsY);
    public float Weight => Mathf.Max(0f, weight);
    public float HpScale => Mathf.Max(0f, hpScale);
    public int BossIndex => bossIndex;
    public bool Regenerates => regenDelay > 0f;
    public bool ArmorsBottom => armorBottom;
    /// <summary>膨張。倒すと周りを巻き込んで爆発する。</summary>
    public bool Bursts => burstRadius > 0f;
    /// <summary>爆発の半径（マス）。ゾンビ図鑑の研究で広がる。</summary>
    public float BurstRadius => Mathf.Max(0f, burstRadius) * (1f + BestiaryBonus.BloatRadius);
    /// <summary>爆発のダメージ。出現したときの総 HP × burstDamageRate。</summary>
    public int BurstDamage => Mathf.Max(1, Mathf.RoundToInt(((spawnLevel - 1) * stepHp + spawnHp) * Mathf.Max(0f, burstDamageRate)));
    public float RewardScale => Mathf.Max(0f, rewardScale);
    /// <summary>分裂。倒すと小さいゾンビに分かれる。</summary>
    public bool Splits => splitInto != null && splitCount > 0;
    public BlockPiece SplitInto => splitInto;
    public int SplitCount => Mathf.Max(0, splitCount);
    /// <summary>分裂した 1 体の総 HP。出現したときの総 HP × splitHpRate。</summary>
    /// <remarks>ゾンビ図鑑の研究で減る。</remarks>
    public int SplitHp => Mathf.Max(1, Mathf.RoundToInt(SpawnTotalHp * Mathf.Max(0f, splitHpRate) * (1f - BestiaryBonus.SplitHp)));
    public float SizeScale => Mathf.Clamp(sizeScale, 0.1f, 1f);

    /// <summary>分裂で出た子の向き。-1 が左の子、1 が右の子、0 は分裂の子ではない。縫い目を描く側が変わる。</summary>
    float splitSide;

    /// <summary>分裂で出た子の向きを決める。Spawn より前に呼ぶ。</summary>
    public void SetSplitSide(float side) => splitSide = side;
    /// <summary>幽霊。一定の間隔で半透明になり、その間はボールがすり抜ける。</summary>
    public bool Ghosts => ghostSolidTime > 0f && (!bossKing || kingPhase >= 3);
    /// <summary>幽霊がすり抜けている最中。</summary>
    public bool Phased => phased;
    float GhostCycle => GhostSolidTime + Mathf.Max(0.1f, ghostPhaseTime);
    /// <summary>実体でいる秒数。ゾンビ図鑑の研究で延びる。</summary>
    float GhostSolidTime => ghostSolidTime * (1f + BestiaryBonus.GhostSolid);
    /// <summary>再生が始まるまでの秒数。ゾンビ図鑑の研究で延びる。</summary>
    float RegenWait => regenDelay * (1f + BestiaryBonus.RegenDelay);
    /// <summary>せっかち。すぐ下が空いていると、1 マスずつ下りる。</summary>
    public bool StepsDown => stepInterval > 0f;
    /// <summary>くるり。一定の間隔で 90° ずつ向きを変える。</summary>
    public bool Spins => spinInterval > 0f;
    /// <summary>せっかちが、下りたあとにデッドラインから空けておくマス数。</summary>
    public float StepDeadlineCells => Mathf.Max(0f, stepDeadlineCells);
    /// <summary>下りている途中の、行き先のマスから見た高さ。止まっているときは 0。</summary>
    public float StepOffset => stepOffset;
    /// <summary>下りるまでの秒数。ゾンビ図鑑の研究で延びる。</summary>
    float StepWait => Mathf.Max(MoveWarnTime, stepInterval * (1f + BestiaryBonus.StepDelay));
    /// <summary>向きを変えるまでの秒数。ゾンビ図鑑の研究で延びる。</summary>
    float SpinWait => Mathf.Max(MoveWarnTime, spinInterval * (1f + BestiaryBonus.SpinDelay));
    float stepClock;
    float stepOffset;
    int stepsLeft;
    float spinClock;
    /// <summary>くるりの先の向き。-1 左、0 上、1 右。下は向かない（せっかちと似るため）。</summary>
    int spinSide;
    /// <summary>次に回る向き。1 時計回り、-1 反時計回り。左右の端で折り返す。</summary>
    int spinTurn = 1;
    /// <summary>回っている途中の、いまの向きから見た絵の角度（度）。時計回りなら正、反時計回りなら負。0 なら止まっている。</summary>
    float spinAngle;
    Vector2[] spinPath;
    float ghostClock;
    float ghostFade;
    bool phased;
    /// <summary>デッドラインに着いて失敗の原因になってからの秒数。-1 は着いていない。</summary>
    float failTime = -1f;
    static readonly Color FailRed = new Color(1f, 0.18f, 0.16f, 1f);
    const float FailPulseSpeed = 3f;
    const float FailPopTime = 0.18f;
    const float FailPopScale = 1.25f;
    const float FailBobScale = 0.06f;
    /// <summary>失敗の原因になったブロック。手前に出して、赤く点滅させる。</summary>
    public bool FailMarked => failTime >= 0f;
    /// <summary>ガラス。割れると中のゾンビが出てくる。</summary>
    public bool ReleasesContents => contents != null;
    public BlockPiece Contents => contents;
    /// <summary>資源を落とさない（ガラスなど）。</summary>
    public bool NoDrop => noDrop;
    /// <summary>宝箱。1 マスのゾンビの rewardScale 倍の AA を落とす。</summary>
    public bool IsChest => chest;
    /// <summary>甲羅ボス。開いた面にしかボールが効かない。</summary>
    public bool Shelled => shellTurnTime > 0f;
    /// <summary>再生ボス。種が溜まると大きく回復する。</summary>
    public bool BossHeals => bossHealTime > 0f;
    /// <summary>殻の開いた面。0 下、1 右、2 上、3 左。シェーダーの _ShellOpen と同じ。</summary>
    int shellOpen;
    float shellClock;
    float bossHealClock;
    float bossHealDamage;
    float bossHealStunLeft;
    public bool OverridesDrop => overrideDrop;
    public ResourceType DropResource => dropResource;
    /// <summary>出現したときの総 HP。</summary>
    public int SpawnTotalHp => Mathf.Max(1, (spawnLevel - 1) * stepHp + spawnHp);
    /// <summary>
    /// ゾンビ図鑑の id。プレハブで決めていなければ、ブロックの性質から決める。
    /// 雑魚：1 ゾンビ、2 装甲、3 再生、4 膨張、5 分裂、6 幽霊、7 ガラス、8 宝箱、9 石、10 せっかち、11 くるり。ボス：形ごとに 1 項目で、101 ＋ bossIndex（101 四角の大ゾンビ、102 台形の甲羅、103 菱形の再生…）。
    /// </summary>
    /// <summary>ボスの図鑑の id。形（＝ボスのプレハブ）ごとに分ける。</summary>
    public static int BossBestiaryId(int bossIndex) => 101 + bossIndex;

    public int BestiaryId
    {
        get
        {
            if (IsBossPart) return 0;
            if (bestiaryId > 0) return bestiaryId;
            if (BossIndex >= 0)
                return BossBestiaryId(BossIndex);
            if (solid) return 9;
            if (chest) return 8;
            if (StepsDown) return 10;
            if (Spins) return 11;
            if (ReleasesContents) return 7;
            if (Ghosts) return 6;
            if (Splits) return 5;
            if (Bursts) return 4;
            if (Regenerates) return 3;
            if (ArmorsBottom) return 2;
            return 1;
        }
    }
    /// <summary>出てからの秒数（図鑑のボスの記録）。</summary>
    public float AliveSeconds => Mathf.Max(0f, Time.time - spawnedAt);
    float spawnedAt;
    public bool IsAlive { get; private set; }
    public bool IsSolid => solid;
    /// <summary>生成されてから、一度もダメージを受けていない。</summary>
    public bool Unhurt { get; private set; }
    public int Level => level;
    public int Hp => currentHp;
    public int HpMax => barMax;
    /// <summary>生成時の総HPに対する、いま残っている総HP。</summary>
    public float HpRatio
    {
        get
        {
            int total = (spawnLevel - 1) * stepHp + spawnHp;
            if (total <= 0) return 1f;
            int left = (level - 1) * stepHp + currentHp;
            return Mathf.Clamp01((float)left / total);
        }
    }
    public float Bottom => transform.position.y - half;
    /// <summary>ブロックの中心。ボールスキルの発生位置はここを基準にする。</summary>
    public Vector2 Center => transform.position;

    void OnEnable()
    {
        if (!Application.isPlaying)
            ApplyEditorPreview();
    }

    void OnValidate()
    {
        cellsX = Mathf.Max(1, cellsX);
        cellsY = Mathf.Max(1, cellsY);
        if (!Application.isPlaying)
            ApplyEditorPreview();
    }

    void ApplyEditorPreview()
    {
        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) return;

        transform.localScale = new Vector3(CellsX, CellsY, 1f);
        if (!solid)
        {
            level = 1;
            currentHp = 1;
            barMax = 1;
            stepHp = 1;
        }
        faceSeed = Mathf.Repeat(GetInstanceID() * 0.6180339f, 1f);
        CacheOutline();
        RefreshColor();
    }

    void Update()
    {
        if (failTime >= 0f)
        {
            TickFail();
            return;
        }
        TickStep();
        TickFlinch();
        TickStumble();
        TickSpin();
        TickPlate();
        TickRegen();
        TickGhost();
        TickShell();
        TickBossHeal();
        UpdateRegenGauge();
        TickHealFlow();
        TickBossSummon();
        TickShield();
        TickWander();
        TickKing();
        TickOrbit();
        TickEat();
        if (reactTime < 0f) return;

        reactTime += Time.deltaTime;
        if (breaking)
        {
            transform.localScale = restScale * HitScale;
            flash = 1f;
            InvalidateFill();
            PushFill();
            if (reactTime < HitHold) return;

            reactTime = -1f;
            Destroy(gameObject);
            return;
        }

        float returnEnd = HitHold + HitReturn;
        float amount = 1f;
        if (reactTime >= returnEnd)
            amount = 0f;
        else if (reactTime > HitHold)
        {
            float t = (reactTime - HitHold) / HitReturn;
            amount = 1f - t * t;
        }

        transform.localScale = Vector3.LerpUnclamped(restScale, restScale * HitScale, amount);

        float fadeEnd = HitHold + FlashFade;
        if (reactTime <= HitHold)
            flash = 1f;
        else if (reactTime >= fadeEnd)
            flash = 0f;
        else
            flash = 1f - (reactTime - HitHold) / FlashFade;

        InvalidateFill();
        PushFill();

        if (reactTime < Mathf.Max(returnEnd, fadeEnd)) return;

        reactTime = -1f;
        flash = 0f;
        transform.localScale = restScale;
        InvalidateFill();
        PushFill();
    }

    /// <summary>
    /// デッドラインに着いたブロックに印をつける。場は止まっているので、ほかの動き（再生・幽霊・殻）も止める。
    /// 手前に出し、ぽんと大きくしてから、赤く点滅しながら小さく揺れる。
    /// </summary>
    public void MarkFail(int sortingOrder)
    {
        if (failTime >= 0f) return;
        failTime = 0f;
        reactTime = -1f;
        flash = 0f;
        flinchLeft = 0f;
        ghostFade = 0f;
        SetOrder(sortingOrder);
        TickFail();
    }

    /// <summary>本体の表示順を変える。殻や板などの子も、本体との前後を保ったまま一緒に動かす。</summary>
    void SetOrder(int order)
    {
        int shift = order - (sprite != null ? sprite.sortingOrder : 0);
        if (shift == 0) return;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.sortingOrder += shift;
    }

    float FailPulse()
    {
        if (failTime < 0f) return 0f;
        return 0.5f + 0.5f * Mathf.Cos(failTime * FailPulseSpeed * Mathf.PI * 2f);
    }

    void TickFail()
    {
        failTime += Time.unscaledDeltaTime;
        float scale;
        if (failTime < FailPopTime)
        {
            float t = failTime / FailPopTime;
            scale = Mathf.Lerp(1f, FailPopScale, Mathf.Sin(t * Mathf.PI * 0.5f));
        }
        else
        {
            float t = Mathf.Clamp01((failTime - FailPopTime) / FailPopTime);
            float settle = Mathf.Lerp(FailPopScale, 1f + FailBobScale, t * t);
            scale = settle + FailBobScale * Mathf.Sin((failTime - FailPopTime) * FailPulseSpeed * Mathf.PI * 2f) * t;
        }
        transform.localScale = restScale * scale;

        if (!HasLevelFill() && sprite != null)
            sprite.color = Color.Lerp(Color.white, FailRed, FailPulse());
        InvalidateFill();
        PushFill();
    }

    void OnWillRenderObject()
    {
        PushFill();
    }

    /// <summary>本体の表示順。殻（+1）より手前の -3〜-1 は、落ちた資源が使う（LevelDesign/README.md の「インゲームの表示順」）。</summary>
    const int BodyOrder = -5;

    public void Spawn(BlockSession owner, Vector2 worldSize, int startLevel, int hp, int bar, int step, int spanX, int spanY)
    {
        session = owner;
        placedX = Mathf.Max(1, spanX);
        placedY = Mathf.Max(1, spanY);
        rewardCells = chest ? 1 : placedX * placedY;
        level = solid ? 1 : Mathf.Max(1, startLevel);
        barMax = solid ? 1 : Mathf.Max(1, bar);
        stepHp = solid ? 1 : Mathf.Max(1, step);
        currentHp = solid ? 1 : Mathf.Clamp(hp, 0, barMax);
        spawnLevel = level;
        spawnHp = currentHp;
        spawnBar = barMax;
        Unhurt = !solid;
        regenTimer = 0f;
        healTime = 0f;
        healPulse = 0f;
        // 幽霊は出現ごとに周期をずらし、全員が同時に消えないようにする。
        ghostClock = Ghosts ? Random.Range(0f, GhostSolidTime) : 0f;
        ghostFade = 0f;
        phased = false;
        // せっかちとくるりも、出現ごとに周期をずらす。
        stepClock = StepsDown ? Random.Range(0f, Mathf.Max(0f, StepWait - MoveWarnTime)) : 0f;
        stepOffset = 0f;
        stepsLeft = Mathf.Max(0, stepMax);
        spinClock = Spins ? Random.Range(0f, Mathf.Max(0f, SpinWait - MoveWarnTime)) : 0f;
        spinAngle = 0f;
        shellOpen = 0;
        shellClock = 0f;
        bossHealClock = 0f;
        bossHealDamage = 0f;
        bossHealStunLeft = 0f;
        kingPhase = 1;
        half = worldSize.y * 0.5f;
        restScale = transform.localScale;
        slotLocal = transform.localPosition;
        stumblePeriod = Random.Range(0.95f, 1.55f);
        faceSeed = Random.value;
        spawnedAt = Time.time;
        // 倒せない石は、画面に出たときに図鑑で発見とする。
        if (solid)
            BestiaryRuntime.NotifySeen(BestiaryId);
        stumbleClock = Random.Range(0f, stumblePeriod);
        hold = 0f;
        stumblePhase = StumbleWalk;
        lastParentY = transform.parent != null ? transform.parent.position.y : transform.position.y;
        // 宝箱と壊せないブロックは揺れずに下りてくる。
        stumbleReady = !chest && !solid;
        PlaySpawnPop();
        reactTime = -1f;
        breaking = false;
        flash = 0f;
        IsAlive = true;

        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();
        if (sprite == null)
        {
            Debug.LogWarning("BlockPiece に SpriteRenderer がありません。", this);
            sprite = gameObject.AddComponent<SpriteRenderer>();
        }
        if (sprite.sprite == null)
            sprite.sprite = BlockSession.SquareSprite;
        sprite.color = Color.white;
        SetOrder(BodyOrder);

        if (!solid && !HasLevelFill())
        {
            var material = SharedFill();
            if (material != null)
                sprite.sharedMaterial = material;
        }

        // 当たり判定はプレハブのものを使う。丸い敵は CircleCollider2D、それ以外は四角。
        var collider = GetComponent<Collider2D>();
        if (collider == null)
            collider = gameObject.AddComponent<BoxCollider2D>();
        if (collider is BoxCollider2D box)
            box.size = Vector2.one;
        else if (collider is CircleCollider2D circle)
            circle.radius = 0.5f;
        collider.enabled = true;
        if (Spins)
        {
            SetSpinSide(Random.Range(-1, 2));
            spinTurn = Random.value < 0.5f ? 1 : -1;
        }
        gameObject.layer = BlockSession.BlockLayer;
        CacheOutline();
        RefreshColor();
        ChooseArmorFace();
        BindTraitMarks();
    }

    /// <summary>当たった位置。下シールドは下端、左右シールドは左右の端をダメージにしない。ballKind は BlockBallKind。不明なら -1。</summary>
    public bool HitFrom(int damage, Vector2 worldPoint, int ballKind = -1, bool critical = false, LaunchBonus bonus = LaunchBonus.None)
    {
        // ボールが直接当たった回数を、石の図鑑で数える。
        if (solid && IsAlive)
            BestiaryRuntime.NotifyHit(BestiaryId);
        // もぐもぐボス：食べている間は、口が弱点になる。
        if (Eats && eatenBall != null && InMouth(worldPoint))
            damage = Mathf.Max(1, SkillTreeBonus.RoundDamage(damage * Mathf.Max(1f, bossEatWeakRate)));
        if (RejectsArmor(worldPoint))
        {
            PlayPlateDeflect(worldPoint);
            // ゾンビ図鑑の研究：殻に当たっても、ダメージの一部が本体に通る。
            float pierce = BestiaryBonus.ArmorPierce;
            // ヘビーは装甲ゾンビと甲羅ボスの殻を貫通し、決まった割合のダメージを与える。研究の分はそれに足す。
            if (PiercesShell(ballKind) && SOLoader.BlockSession != null)
                pierce = Mathf.Clamp01(pierce + SOLoader.BlockSession.heavyShellDamageRate);
            if (pierce > 0f)
                ApplyHit(Mathf.Max(1, Mathf.RoundToInt(damage * pierce)), ballKind, critical, worldPoint, bonus);
            return false;
        }

        ApplyHit(damage, ballKind, critical, worldPoint, bonus);
        return true;
    }

    /// <summary>このボールが殻（装甲ゾンビ・甲羅ボス）に当たっても、跳ね返らずに通り抜けるか。ヘビーだけ。</summary>
    public static bool PiercesShell(int ballKind)
    {
        return ballKind == (int)BlockBallKind.Heavy;
    }

    public void Hit(int damage, int ballKind = -1, bool critical = false, LaunchBonus bonus = LaunchBonus.None)
    {
        ApplyHit(damage, ballKind, critical, Center, bonus);
    }

    void ApplyHit(int damage, int ballKind, bool critical, Vector2 popupPoint, LaunchBonus bonus)
    {
        if (!IsAlive || solid) return;
        if (session != null && !session.IsOnCamera(this)) return;
        // すり抜けている幽霊には、レーザーしか当たらない。
        if (phased && !HitsGhost(ballKind)) return;
        // シールドボス：光ブロックが残っている間は、ダメージが減る（全部残っていれば弾く）。爆発・レーザー・毒も同じ。
        if (Shields)
        {
            float pass = ShieldPass;
            if (pass <= 0f)
            {
                PlayShieldDeflect(popupPoint);
                return;
            }
            if (pass < 1f)
                damage = Mathf.Max(1, Mathf.RoundToInt(damage * pass));
        }

        regenTimer = 0f;
        float scale = SkillTreeBonus.StrikeScale(this, bonus);
        // アジト（段 14）：ワクチン①までは、ほとんど削れない。裏のスキルツリーの攻撃力もここで掛ける。
        if (EndingRuntime.InRevengeStage)
            scale *= EndingRuntime.StrikeScale(BossIndex >= 0);
        Unhurt = false;
        int applied = Mathf.Max(1, SkillTreeBonus.RoundDamage(Mathf.Max(1, damage) * scale));
        int left = applied;
        while (left > 0 && level > 0)
        {
            int pool = Mathf.Max(0, currentHp);
            if (left < pool)
            {
                currentHp = pool - left;
                break;
            }

            left -= pool;
            level--;
            if (level <= 0)
            {
                currentHp = 0;
                break;
            }

            barMax = Mathf.Max(1, stepHp);
            currentHp = barMax;
        }

        NoteBossHealDamage(applied);
        GameEvent.InGame.PublishDamageDealt(applied, ballKind);
        UI_DamageNumberPool.Show(popupPoint, applied, ballKind, critical);
        if (level > 0)
        {
            // ガラスと宝箱は専用の音。会心でも同じ音にする。
            if (ReleasesContents)
                SoundManager.SE(SEType.GlassHit);
            else if (chest)
                SoundManager.SE(SEType.ChestHit);
            else
                SoundManager.SE(critical ? SEType.BlockHitCritical : SEType.BlockHit);
            RefreshColor();
            PlayReact(false);
            StartFlinch();
            return;
        }

        // アジトのボス：ワクチン②までは、倒してもよみがえる（元の薬の「死んだ人がもどる」）。
        if (BossIndex >= 0 && EndingRuntime.BossRevives)
        {
            ReviveFull();
            return;
        }

        IsAlive = false;
        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;

        if (session != null)
            session.GrantBreakResource(this, transform.position, rewardCells);

        if (!noDrop)
            MilestoneRuntime.NotifyBlockBroken();
        // アジト（段 14）の大人は町のゾンビではないので、図鑑には数えない。
        if (AdultMode == 0)
            BestiaryRuntime.NotifyKill(this);
        session.NotifyBroken(this);
        if (BossIndex >= 0 && session != null && session.BeginBossDefeat(this))
            return;

        // ガラスは壊れたときもガラスの音。宝箱は専用の音。
        SoundManager.SE(ReleasesContents ? SEType.GlassHit : chest ? SEType.ChestBreak : SEType.BlockBreak);
        if (Bursts && session != null)
            session.QueueBurst(this);
        if (Splits && session != null)
            session.SpawnSplit(this);
        if (ReleasesContents && session != null)
            session.ReleaseContents(this);
        if (EffectManager.Inst != null)
        {
            EffectManager.Inst.Rent(EffectType.BlockBreak, transform.position);
            // ガラスと宝箱は血を残さない。
            if (!ReleasesContents && !chest)
                EffectManager.Inst.Rent(EffectType.BloodStain, transform.position);
        }
        if (CameraManager.Inst != null)
            CameraManager.Inst.Shake(CameraShakeLevel.Small);
        PlayReact(true);
    }

    /// <summary>
    /// クリアの締めで、残ったブロックを倒す。資源は落とさず、図鑑・マイルストーンにも数えない。
    /// 壊せないブロック（石）も倒す。血は残さず、画面も揺らさない。
    /// </summary>
    public void ClearOut()
    {
        if (!IsAlive) return;
        IsAlive = false;
        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;
        flinchLeft = 0f;
        session?.NotifyBroken(this);
        SoundManager.SE(ReleasesContents ? SEType.GlassHit : chest ? SEType.ChestBreak : SEType.BlockBreak);
        if (EffectManager.Inst != null)
            EffectManager.Inst.Rent(EffectType.BlockBreak, transform.position);
        PlayReact(true);
    }

    /// <summary>破壊直前の見た目で止める。時間はセッション側が止める。</summary>
    public void HoldBreak()
    {
        reactTime = -1f;
        breaking = false;
        flash = 1f;
        transform.DOKill();
        transform.localScale = restScale * HitScale;
        InvalidateFill();
        PushFill();
    }

    public void FinishBreak()
    {
        if (EffectManager.Inst != null)
        {
            EffectManager.Inst.Rent(EffectType.BlockBreak, transform.position);
            EffectManager.Inst.Rent(EffectType.BloodStain, transform.position);
        }
        PlayReact(true);
    }

    /// <summary>
    /// 当たったときのびくっ（倒れなかったときだけ）。顔だけ（シェーダーの _Flinch で、目を見開いて口を開ける）。
    /// 続けて当たっても数え直さず、終わってから hitFlinchCooldown 秒はしない。SO_BlockSession.hitFlinch で切れる。
    /// </summary>
    void StartFlinch()
    {
        if (flinchLeft > 0f || flinchCooldown > 0f) return;
        var props = SOLoader.BlockSession;
        if (props == null || !props.hitFlinch || props.hitFlinchTime <= 0f) return;
        flinchLeft = props.hitFlinchTime;
        InvalidateFill();
        PushFill();
    }

    void TickFlinch()
    {
        if (flinchCooldown > 0f)
            flinchCooldown -= Time.deltaTime;
        if (flinchLeft <= 0f) return;
        flinchLeft -= Time.deltaTime;
        if (flinchLeft > 0f && IsAlive) return;

        flinchLeft = 0f;
        var props = SOLoader.BlockSession;
        flinchCooldown = props != null ? props.hitFlinchCooldown : 0f;
        InvalidateFill();
        PushFill();
    }

    /// <summary>顔に渡す値。びくっの間だけ 1。</summary>
    float FlinchFace()
    {
        return flinchLeft > 0f ? 1f : 0f;
    }

    void PlayReact(bool willBreak)
    {
        if (willBreak)
            breaking = true;

        reactTime = 0f;
        flash = 1f;
        transform.DOKill();
        transform.localScale = restScale * HitScale;
        InvalidateFill();
        PushFill();
    }

    void RefreshColor()
    {
        if (sprite == null) return;

        // 色は敵ごとに固定。塗る量は、出現したときの総 HP に対する残りの総 HP の割合。
        float ratio = solid ? 1f : HpRatio;
        sprite.color = new Color(1f, 1f, 1f, ratio);

        var nextFill = AdultMode switch
        {
            1 => AdultBlack * Mathf.Lerp(0.85f, 1.15f, faceSeed),
            2 => AdultSkins[Mathf.Clamp((int)(faceSeed * AdultSkins.Length), 0, AdultSkins.Length - 1)],
            _ => bodyColor,
        };
        nextFill.a = 1f;
        var nextUnder = new Color(0f, 0f, 0f, 0f);
        if (nextFill != fillColor || nextUnder != underColor)
        {
            fillColor = nextFill;
            underColor = nextUnder;
            InvalidateFill();
        }
        PushFill();
    }

    bool HasLevelFill()
    {
        var material = sprite != null ? sprite.sharedMaterial : null;
        var shader = material != null ? material.shader : null;
        if (shader == null) return false;
        var name = shader.name;
        return name == LevelShader || name == BossShader || name == StoneShader;
    }

    void PushFill()
    {
        if (sprite == null || !HasLevelFill()) return;

        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        int spanX = Mathf.Max(1, Application.isPlaying ? placedX : CellsX);
        int spanY = Mathf.Max(1, Application.isPlaying ? placedY : CellsY);
        if (!outlineReady)
            CacheOutline();

        float width = Mathf.Max(0.0001f, sprite.sharedMaterial.GetFloat(OutlineWidthId));
        bool liveOutline = ((regenDelay > 0f || Ghosts || Shelled || BossHeals || StepsDown || Spins) && IsAlive) || failTime >= 0f;
        if (!liveOutline && propertyBlock != null && width == pushedWidth && spanX == pushedX && spanY == pushedY
            && flash == pushedFlash && fillColor == pushedFill && underColor == pushedUnder && faceSeed == pushedSeed
            && plateWhite == pushedPlate && ArmorSide() == pushedArmor && FlinchFace() == pushedFlinch && AdultMode == pushedAdult
            && CuredFace == pushedCured)
            return;

        pushedWidth = width;
        pushedFlash = flash;
        pushedFill = fillColor;
        pushedUnder = underColor;
        pushedX = spanX;
        pushedY = spanY;
        pushedSeed = faceSeed;
        pushedPlate = plateWhite;
        pushedArmor = ArmorSide();
        pushedFlinch = FlinchFace();
        pushedAdult = AdultMode;
        pushedCured = CuredFace;
        propertyBlock.Clear();
        propertyBlock.SetFloat(OutlineWidthId, width);
        // 小さいゾンビは 1 マスより小さいので、ドットの格子もその大きさに合わせる。
        float cellsWide = spanX * SizeScale;
        float cellsHigh = spanY * SizeScale;
        propertyBlock.SetVector(OutlineWidthXYId, new Vector4(width / cellsWide, width / cellsHigh, 0f, 0f));
        propertyBlock.SetVector(CellSpanId, new Vector4(cellsWide, cellsHigh, 0f, 0f));
        // 壊せないブロックはレベルの色を使わず、マテリアルの色のままにする。
        float failPulse = FailPulse();
        if (!solid)
        {
            propertyBlock.SetColor(FillColorId, failTime >= 0f ? Color.Lerp(fillColor, FailRed, 0.25f + 0.5f * failPulse) : fillColor);
            propertyBlock.SetColor(UnderColorId, failTime >= 0f ? Color.Lerp(underColor, FailRed, 0.25f + 0.5f * failPulse) : underColor);
        }
        propertyBlock.SetColor(OutlineColorId, failTime >= 0f ? Color.Lerp(FailRed, Color.white, failPulse) : TraitOutline());
        propertyBlock.SetFloat(FlashId, flash);
        // 壊せないブロックと宝箱には顔を描かない。
        propertyBlock.SetFloat(ZombieId, solid || chest || shieldPylonPart ? 0f : 1f);
        propertyBlock.SetFloat(SeedId, faceSeed);
        propertyBlock.SetFloat(FlinchId, pushedFlinch);
        propertyBlock.SetFloat(AdultId, pushedAdult);
        if (pushedAdult > 0)
        {
            bool human = pushedAdult == 2;
            propertyBlock.SetColor(EyeColorId, human ? AdultHumanEye : AdultSmile);
            propertyBlock.SetColor(MouthColorId, human ? AdultHumanMouth : AdultSmile);
            // ボスの黒い侵食と、光る血管は描かない（ふちの光は枠と同じ色にする）。
            propertyBlock.SetFloat(CorruptionId, 0f);
            propertyBlock.SetFloat(VeinStrengthId, 0f);
            propertyBlock.SetColor(VeinColorId, human ? AdultHumanOutline : AdultBlackOutline);
        }
        if (pushedCured)
            propertyBlock.SetFloat(CuredId, 1f);
        if (armorBottom)
            propertyBlock.SetFloat(ArmorSideId, ArmorSide());
        if (Spins)
            propertyBlock.SetVector(FaceRectId, SpinFaceRect());
        if (StepsDown || Spins)
            propertyBlock.SetFloat(TurnAngleId, TurnAngle() * Mathf.Deg2Rad);
        if (splitSide != 0f)
            propertyBlock.SetFloat(SplitSideId, splitSide);
        if (Ghosts)
            propertyBlock.SetFloat(GhostFadeId, ghostFade);
        if (Shelled)
        {
            propertyBlock.SetFloat(ShellOpenId, shellOpen);
            propertyBlock.SetFloat(ShellWarnId, ShellWarn());
            propertyBlock.SetFloat(ShellHitId, plateWhite);
        }
        if (BossHeals)
            propertyBlock.SetFloat(PodCrackId, PodCrack());
        if (ReleasesContents)
            propertyBlock.SetFloat(GlassCrackId, 1f - HpRatio);
        if (chest)
            propertyBlock.SetFloat(ChestDamageId, 1f - HpRatio);
        if (regenDelay > 0f || BossHeals)
        {
            propertyBlock.SetFloat(RegenGlowId, RegenGlow());
            propertyBlock.SetFloat(RegenChargeId, RegenCharge());
            propertyBlock.SetFloat(HealPulseId, healPulse);
        }
        sprite.SetPropertyBlock(propertyBlock);
        if (armorBottom)
            PushShells(spanX, spanY);
    }

    /// <summary>
    /// 殻をドットの格子に合わせて置き、形と光をシェーダーに渡す。
    /// 殻のドットは本体の 1/ShellDetail の大きさ。数えるのは殻のドット。
    /// 下の殻は左右に 1 ドット、下に 2 ドットはみ出す。左右の殻は外へ 1 ドット、内側へ ShellInnerCols ドット。
    /// </summary>
    void PushShells(int spanX, int spanY)
    {
        if (shellParts == null)
            shellParts = FindShells();
        if (shellParts.Length == 0) return;
        if (shellBlock == null)
            shellBlock = new MaterialPropertyBlock();

        float dot = sprite.sharedMaterial.HasProperty(DotScaleId) ? sprite.sharedMaterial.GetFloat(DotScaleId) : 8f;
        dot *= ShellDetail;
        int tx = Mathf.Max(1, Mathf.RoundToInt(spanX * dot));
        int ty = Mathf.Max(1, Mathf.RoundToInt(spanY * dot));
        float ux = 1f / tx;
        float uy = 1f / ty;
        float white = Mathf.Max(plateWhite, flash);

        for (int i = 0; i < shellParts.Length; i++)
        {
            var part = shellParts[i];
            if (part == null) continue;

            float mode;
            int dotsX;
            int dotsY;
            float th = 0f;
            float left;
            float bottom;
            if (part.name == "Shell")
            {
                mode = 1f;
                th = Mathf.Ceil(ty * 0.3f) + 2f;
                dotsX = tx + 2;
                dotsY = (int)th + 1;
                left = -0.5f - ux;
                bottom = -0.5f - 2f * uy;
            }
            else
            {
                bool isLeft = part.name == "ShellLeft";
                mode = isLeft ? 2f : 3f;
                dotsX = ShellInnerCols(tx) + 1;
                dotsY = ty;
                left = isLeft ? -0.5f - ux : 0.5f + ux - dotsX * ux;
                bottom = -0.5f;
            }

            float w = dotsX * ux;
            float h = dotsY * uy;
            // 弾いた瞬間は、殻を内側へ 1 ドット押し込む。
            Vector2 recoil = mode < 1.5f ? new Vector2(0f, uy) : new Vector2(mode < 2.5f ? ux : -ux, 0f);
            recoil *= plateWhite;
            var t = part.transform;
            t.localPosition = new Vector3(left + w * 0.5f + recoil.x, bottom + h * 0.5f + recoil.y, 0f);
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(w, h, 1f);

            shellBlock.Clear();
            shellBlock.SetVector(ShellDotsId, new Vector4(dotsX, dotsY, 0f, 0f));
            shellBlock.SetFloat(ShellThId, th);
            shellBlock.SetFloat(ShellModeId, mode);
            shellBlock.SetFloat(ShellFlashId, white);
            part.SetPropertyBlock(shellBlock);
        }
    }

    /// <summary>左右の殻がブロックの内側に入り込む列数（殻のドット）。本体のドットに直すと、シェーダーの ShellInnerCols と同じになる。</summary>
    static int ShellInnerCols(int totalX)
    {
        return Mathf.Max(2, Mathf.FloorToInt(totalX * 0.3f));
    }

    SpriteRenderer[] FindShells()
    {
        var found = GetComponentsInChildren<SpriteRenderer>(true);
        var list = new System.Collections.Generic.List<SpriteRenderer>();
        for (int i = 0; i < found.Length; i++)
        {
            var name = found[i].name;
            if (name == "Shell" || name == "ShellLeft" || name == "ShellRight")
                list.Add(found[i]);
        }
        return list.ToArray();
    }

    void InvalidateFill()
    {
        pushedWidth = -1f;
        pushedFlash = -1f;
        pushedFill = new Color(-1f, -1f, -1f, -1f);
        pushedUnder = new Color(-1f, -1f, -1f, -1f);
    }

    void CacheOutline()
    {
        baseOutline = Color.white;
        if (sprite != null && sprite.sharedMaterial != null && sprite.sharedMaterial.HasProperty(OutlineColorId))
            baseOutline = sprite.sharedMaterial.GetColor(OutlineColorId);
        outlineReady = true;
    }

    /// <summary>段 14 の大人の見た目。0 ふつうのゾンビ、1 ワクチン②の前（黒い笑い顔）、2 ②のあと（人の顔）。</summary>
    int AdultMode
    {
        get
        {
#if UNITY_EDITOR
            if (previewAdult > 0) return previewAdult;
#endif
            return !EndingRuntime.RevengeStageSelected || solid || chest ? 0 : EndingRuntime.Mortal ? 2 : 1;
        }
    }

    /// <summary>ワクチンを撒いたあとの顔（傷とくまが消え、口の端が上がる）にするか。アジトの大人とボスは変えない（撒いたあとの町にボスは出ない）。</summary>
    bool CuredFace
    {
        get
        {
            if (AdultMode != 0 || BossIndex >= 0) return false;
#if UNITY_EDITOR
            if (previewCured) return true;
#endif
            return VaccineRuntime.Cleared;
        }
    }

#if UNITY_EDITOR
    int previewAdult;
    bool previewCured;

    /// <summary>見た目の確認用に、撒く前と撒いたあとの顔を切り替える。flinch は当たったときの顔。</summary>
    public void PreviewCured(bool cured, float seed, bool flinch)
    {
        previewCured = cured;
        faceSeed = seed;
        flinchLeft = flinch ? 1f : 0f;
        InvalidateFill();
        RefreshColor();
    }

    /// <summary>絵の書き出し用に、段 14 の大人の見た目にする（BestiaryPortraitExport）。mode は AdultMode と同じ番号。seed で肌の色が決まる。</summary>
    public void PreviewAdult(int mode, float seed)
    {
        previewAdult = mode;
        faceSeed = seed;
        RefreshColor();
    }
#endif

    Color TraitOutline()
    {
        int adult = AdultMode;
        Color frame = adult == 1 ? AdultBlackOutline : adult == 2 ? AdultHumanOutline : baseOutline;
        Color outline = Color.Lerp(frame, Color.white, flash);
        float warn = MoveWarn();
        if (warn > 0f)
            return Color.Lerp(outline, MoveHot, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f * Mathf.PI * 2f));
        if (regenDelay <= 0f && !BossHeals) return outline;

        float charge = RegenCharge();
        float speed = MissingDurability() ? Mathf.Lerp(2.4f, 9f, charge) : 1.6f;
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI * 2f);
        float amount = MissingDurability() ? Mathf.Lerp(0.25f, 1f, charge) * wave : 0.3f * wave;
        return Color.Lerp(outline, RegenHot, Mathf.Max(amount, healPulse));
    }

    /// <summary>額の種の明るさ。満タンのときはゆっくり、回復を溜めている間は速く強く脈打つ。</summary>
    float RegenGlow()
    {
        if ((regenDelay <= 0f && !BossHeals) || !IsAlive) return 0f;

        float charge = RegenCharge();
        bool missing = MissingDurability();
        float speed = missing ? Mathf.Lerp(2.4f, 9f, charge) : 1.6f;
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI * 2f);
        if (!missing) return 0.2f + 0.2f * wave;
        return Mathf.Lerp(0.35f, 1f, charge) * Mathf.Lerp(0.7f, 1f, wave);
    }

    /// <summary>シェーダーに渡す殻の向き。装甲なし 0、下 1、左右 2。</summary>
    float ArmorSide()
    {
        if (!armorBottom || solid) return 0f;
        return armorSides ? 2f : 1f;
    }

    bool RejectsArmor(Vector2 worldPoint)
    {
        if (Shelled && IsAlive)
            return ShellFace(worldPoint) != shellOpen;
        if (!armorBottom || !IsAlive || solid) return false;

        Vector2 local = transform.InverseTransformPoint(worldPoint);
        if (armorSides)
            return local.x < -0.2f || local.x > 0.2f;
        return local.y < -0.2f;
    }

    void ChooseArmorFace()
    {
        armorSides = false;
        if (!armorBottom) return;

        var under = FindChild("obj_under");
        var side = FindChild("obj_side");
        armorSides = !armorBottomOnly && side != null && Random.value < 0.5f;
        if (under != null)
            under.gameObject.SetActive(!armorSides);
        if (side != null)
            side.gameObject.SetActive(armorSides);

        var active = armorSides ? side : under;
        if (active == null) return;

        plateMarks = active.GetComponentsInChildren<SpriteRenderer>(true);
    }

    void PlayPlateDeflect(Vector2 worldPoint)
    {
        plateFlash = 0.16f;
        SoundManager.SE(SEType.ArmorDeflect);
        if (EffectManager.Inst == null) return;

        // 殻の外向きに火花を散らす。下の殻は下へ、左右の殻は当たった側へ。
        Vector2 local = transform.InverseTransformPoint(worldPoint);
        Vector3 outward = armorSides
            ? transform.right * (local.x < 0f ? -1f : 1f)
            : -transform.up;
        if (Shelled)
            outward = ((Vector3)worldPoint - transform.position).normalized;
        var rotation = Quaternion.FromToRotation(Vector3.up, outward);
        EffectManager.Inst.Rent(EffectType.ShellSpark, worldPoint, rotation);
    }

    void TickPlate()
    {
        if (plateFlash < 0f) return;

        plateFlash -= Time.deltaTime;
        float white = plateFlash <= 0f ? 0f : Mathf.Clamp01(plateFlash / 0.1f);
        plateWhite = white;
        // 殻の光はシェーダーで出す。板のスプライトが残っていれば、そちらも光らせる。
        int count = plateMarks != null && plateColors != null ? Mathf.Min(plateMarks.Length, plateColors.Length) : 0;
        for (int i = 0; i < count; i++)
        {
            if (plateMarks[i] == null) continue;
            plateMarks[i].color = Color.Lerp(plateColors[i], Color.white, white);
        }
        if (plateFlash <= 0f)
            plateFlash = -1f;
    }

    void TickRegen()
    {
        if (healTime > 0f)
        {
            healTime -= Time.deltaTime;
            healPulse = Mathf.Clamp01(healTime / HealPop);
            if (reactTime < 0f && !DOTween.IsTweening(transform))
                transform.localScale = restScale * (1f + 0.08f * healPulse);
            if (healTime <= 0f)
            {
                healTime = 0f;
                healPulse = 0f;
                if (reactTime < 0f && !DOTween.IsTweening(transform))
                    transform.localScale = restScale;
            }
            InvalidateFill();
        }

        PulseRegenMark();
        if (regenDelay <= 0f || !IsAlive || solid || breaking) return;
        // 場が止まっている間（画面の幕・デッドラインに着いたあとの止め・片付け）は、時計を進めない。
        if (session != null && !session.FieldMoving) return;
        if (!MissingDurability())
        {
            regenTimer = 0f;
            return;
        }

        regenTimer += Time.deltaTime;
        if (regenTimer < RegenWait) return;

        regenTimer = 0f;
        RestoreStep();
    }

    float RegenCharge()
    {
        if (BossHeals)
            return MissingDurability() ? Mathf.Clamp01(bossHealClock / bossHealTime) : 0f;
        if (regenDelay <= 0f || !MissingDurability()) return 0f;
        return Mathf.Clamp01(regenTimer / RegenWait);
    }

    /// <summary>生まれたときの HP まで一度に戻す（アジトのボスがよみがえるとき）。</summary>
    void ReviveFull()
    {
        level = spawnLevel;
        barMax = spawnBar;
        currentHp = spawnHp;
        regenTimer = 0f;
        RefreshColor();
        healTime = HealPop;
        healPulse = 1f;
        SoundManager.SE(SEType.RegenHeal);
        InvalidateFill();
        PushFill();
        PlayReact(false);
    }

    bool MissingDurability()
    {
        return level < spawnLevel || currentHp < spawnHp;
    }

    void RestoreStep()
    {
        if (level < spawnLevel)
        {
            level++;
            if (level >= spawnLevel)
            {
                level = spawnLevel;
                barMax = spawnBar;
                currentHp = spawnHp;
            }
            else
            {
                barMax = Mathf.Max(1, stepHp);
                currentHp = barMax;
            }
        }
        else if (currentHp < spawnHp)
        {
            currentHp = spawnHp;
            barMax = spawnBar;
        }
        else
            return;

        RefreshColor();
        healTime = HealPop;
        healPulse = 1f;
        SoundManager.SE(SEType.RegenHeal);
        InvalidateFill();
        PushFill();
    }

    void PulseRegenMark()
    {
        if (regenMark == null) return;

        float charge = RegenCharge();
        float speed = MissingDurability() ? Mathf.Lerp(2.4f, 9f, charge) : 1.6f;
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI * 2f);
        float pop = healPulse * 0.55f;
        float scale = (Mathf.Lerp(0.92f, 1.22f, charge) * Mathf.Lerp(0.94f, 1.08f, wave)) + pop;
        regenMark.localScale = regenMarkScale * scale;
        if (regenDelay > 0f && IsAlive)
            InvalidateFill();
    }

    /// <summary>
    /// 幽霊の周期。実体 → すり抜け → 実体 をくり返す。すり抜けの間は当たり判定を切る。
    /// 実体に戻るとき、ボールが中にいたら、抜けるまで待つ（ボールが埋まらないように）。
    /// </summary>
    void TickGhost()
    {
        if (!Ghosts || !IsAlive || breaking) return;
        // 場が止まっている間（画面の幕・デッドラインに着いたあとの止め・片付け）は、時計を進めない。
        if (session != null && !session.FieldMoving) return;

        float dt = Time.deltaTime;
        float cycle = GhostCycle;
        ghostClock += dt;
        if (ghostClock >= cycle)
        {
            if (phased && BallInside())
                ghostClock = cycle;
            else
            {
                ghostClock -= cycle;
                if (phased)
                    SetPhased(false);
            }
        }
        else if (!phased && ghostClock >= GhostSolidTime)
            SetPhased(true);

        bool fading = ghostClock >= GhostSolidTime - GhostLead && ghostClock < cycle - GhostLead;
        float target = phased && ghostClock >= cycle ? 1f : (fading ? 1f : 0f);
        ghostFade = Mathf.MoveTowards(ghostFade, target, dt / GhostLead);
        InvalidateFill();
    }

    void SetPhased(bool value)
    {
        phased = value;
        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = !value;
    }

    bool BallInside()
    {
        if (sprite == null) return false;
        var bounds = sprite.bounds;
        return Physics2D.OverlapBox(bounds.center, bounds.size, 0f, 1 << BlockSession.BallLayer) != null;
    }

    static bool HitsGhost(int ballKind)
    {
        return ballKind == (int)BlockBallKind.Laser || ballKind == (int)BlockBallKind.LaserRow
            || ballKind == (int)BlockBallKind.Cross || ballKind == (int)BlockBallKind.AutoBeam;
    }

    /// <summary>
    /// せっかち。すぐ下が空いていると、震えて知らせてから 1 マス下りる。下がふさがっている間は、予告の手前で待つ。
    /// 下りる先にボールがいたら、いなくなるまで待つ（ボールをほかのブロックとの間に挟まないように）。
    /// </summary>
    void TickStep()
    {
        if (!StepsDown || !IsAlive || breaking || session == null) return;
        // 場が止まっている間（画面の幕・デッドラインに着いたあとの止め・片付け）は、時計を進めない。
        if (!session.FieldMoving) return;

        if (stepOffset > 0f)
        {
            float next = Mathf.Max(0f, stepOffset - session.CellSize / StepMoveTime * Time.deltaTime);
            if (!BallBelow(stepOffset - next))
                stepOffset = next;
            return;
        }
        if (stepsLeft <= 0) return;

        float wait = StepWait;
        stepClock += Time.deltaTime;
        InvalidateFill();
        if (stepClock <= wait - MoveWarnTime) return;
        if (!session.CanStepDown(this))
        {
            stepClock = wait - MoveWarnTime;
            return;
        }
        if (stepClock < wait) return;
        if (BallBelow(session.CellSize))
        {
            stepClock = wait;
            return;
        }

        // 行き先のマスを先に取り、見た目と当たり判定を上から追いつかせる。
        stepClock = 0f;
        stepsLeft--;
        slotLocal.y -= session.CellSize;
        stepOffset = session.CellSize;
    }

    /// <summary>下端から distance だけ下までの間に、ボールがいる。</summary>
    bool BallBelow(float distance)
    {
        const float pad = 0.04f;
        float width = Mathf.Abs(restScale.x);
        float bottom = transform.position.y - Mathf.Abs(restScale.y) * 0.5f;
        float height = Mathf.Max(0f, distance) + pad;
        var center = new Vector2(transform.position.x, bottom - height * 0.5f);
        return Physics2D.OverlapBox(center, new Vector2(width, height), 0f, 1 << BlockSession.BallLayer) != null;
    }

    /// <summary>
    /// くるり。震えて知らせてから 90° 向きを変える。左・上・右を行き来し、下は通らない。当たり判定は一度に変え、絵だけを回して追いつかせる。
    /// マスの中にボールがいたら、いなくなるまで待つ（新しい形がボールに重ならないように）。
    /// </summary>
    void TickSpin()
    {
        if (!Spins || !IsAlive || breaking) return;

        InvalidateFill();
        if (spinAngle != 0f)
            spinAngle = Mathf.MoveTowards(spinAngle, 0f, 90f / SpinMoveTime * Time.deltaTime);

        spinClock += Time.deltaTime;
        if (spinClock < SpinWait) return;
        if (BallInside())
        {
            spinClock = SpinWait;
            return;
        }

        spinClock = 0f;
        // 左右の端まで来たら折り返す。
        if (spinSide != 0)
            spinTurn = -spinSide;
        spinAngle = 90f * spinTurn;
        SetSpinSide(spinSide + spinTurn);
    }

    /// <summary>くるりの向きを決めて、輪郭と当たり判定を変える。当たり判定は、プレハブの上向きの形を回して作る。</summary>
    void SetSpinSide(int side)
    {
        spinSide = side;
        int index = side + 1;
        if (spinSprites != null && index < spinSprites.Length && spinSprites[index] != null)
            sprite.sprite = spinSprites[index];

        var polygon = GetComponent<PolygonCollider2D>();
        if (polygon == null) return;
        if (spinPath == null)
            spinPath = polygon.GetPath(0);
        var path = new Vector2[spinPath.Length];
        for (int i = 0; i < path.Length; i++)
            path[i] = TurnClockwise(spinPath[i], side);
        polygon.SetPath(0, path);
    }

    /// <summary>時計回りに 90° × count 回す。負なら反時計回り。</summary>
    static Vector2 TurnClockwise(Vector2 point, int count)
    {
        count = (count % 4 + 4) % 4;
        for (int i = 0; i < count; i++)
            point = new Vector2(point.y, -point.x);
        return point;
    }

    /// <summary>くるりの顔。どの向きでも顔は立てたまま、幅の広い底辺の側へ寄せる。</summary>
    Vector4 SpinFaceRect()
    {
        Vector2 shift = TurnClockwise(new Vector2(0f, -SpinFaceShift), spinSide);
        return new Vector4(SpinFaceSize, shift.x, shift.y, 0f);
    }

    /// <summary>せっかちとくるりの予告の強さ（0〜1）。動く直前ほど大きい。</summary>
    float MoveWarn()
    {
        if (!IsAlive) return 0f;
        if (StepsDown && stepsLeft > 0 && stepOffset <= 0f)
            return Mathf.Clamp01(1f - (StepWait - stepClock) / MoveWarnTime);
        if (Spins)
            return Mathf.Clamp01(1f - (SpinWait - spinClock) / MoveWarnTime);
        return 0f;
    }

    /// <summary>絵だけを回す角度（度）。回っている途中の角度と、予告の震えを足す。</summary>
    float TurnAngle()
    {
        float warn = MoveWarn();
        float shake = warn > 0f ? Mathf.Sin(Time.time * 45f) * WarnShakeAngle * warn : 0f;
        return spinAngle + shake;
    }

    /// <summary>
    /// 当たった位置がどの面か。0 下、1 右、2 上、3 左。
    /// ブロックの中心から見て、縦横を同じ長さにならした向きで決める（シェーダーの殻の分け方と同じ）。
    /// </summary>
    int ShellFace(Vector2 worldPoint)
    {
        // 出現の弾みで拡縮していても向きがぶれないよう、置いたときの大きさで割る。
        Vector2 local = worldPoint - (Vector2)transform.position;
        local.x /= Mathf.Max(0.001f, Mathf.Abs(restScale.x));
        local.y /= Mathf.Max(0.001f, Mathf.Abs(restScale.y));
        if (Mathf.Abs(local.y) > Mathf.Abs(local.x))
            return local.y < 0f ? 0 : 2;
        return local.x > 0f ? 1 : 3;
    }

    /// <summary>甲羅ボスの殻を回す。回る直前は殻が点滅する。</summary>
    void TickShell()
    {
        if (!Shelled || !IsAlive || breaking) return;

        shellClock += Time.deltaTime;
        if (shellClock >= shellTurnTime)
        {
            shellClock -= shellTurnTime;
            shellOpen = (shellOpen + 1) % 4;
            SoundManager.SE(SEType.ArmorDeflect);
        }
        InvalidateFill();
        UpdateShellArrow();
    }

    // ---- 甲羅ボスの弱点の矢印 ----
    // 開いた面（弱点）の外に、その面を指すドットの矢印を出す。弱点の帯は細く、肌の色にまぎれるので、体の外でも知らせる。
    // 矢印は 1 ドットずつ面へ近づいては戻る。殻が回る前（ShellWarn）は点滅する。
    const int ShellArrowOrder = -4;
    const float ShellArrowGapDots = 3f;
    SpriteRenderer shellArrow;

    void UpdateShellArrow()
    {
        if (session == null) return;
        if (!IsAlive || breaking)
        {
            if (shellArrow != null) shellArrow.enabled = false;
            return;
        }
        Transform field = transform.parent;
        if (shellArrow == null)
        {
            shellArrow = MakeShieldSprite("ShellWeakArrow", ShellArrowSprite, ShellArrowOrder, field);
            var mat = sprite != null ? sprite.sharedMaterial : null;
            var c = mat != null && mat.HasProperty(VeinColorId) ? mat.GetColor(VeinColorId) : new Color(1f, 0.5f, 0.6f, 1f);
            // 弱点の帯と同じ色を、少し明るくする。
            shellArrow.color = Color.Lerp(new Color(c.r, c.g, c.b, 1f), Color.white, 0.35f);
        }

        float dot = ShieldDot();
        Vector3 center = field != null ? field.InverseTransformPoint(transform.position) : transform.position;
        float halfX = Mathf.Abs(restScale.x) * 0.5f;
        float halfY = Mathf.Abs(restScale.y) * 0.5f;
        float bob = Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f ? 0f : 1f;
        float gap = (ShellArrowGapDots + 2f - bob) * dot;

        // 矢印の絵は上向き。0 下の面なら、下に置いて上を指す。
        Vector3 at;
        float angle;
        switch (shellOpen)
        {
            case 1: at = new Vector3(center.x + halfX + gap, center.y, 0f); angle = 90f; break;
            case 2: at = new Vector3(center.x, center.y + halfY + gap, 0f); angle = 180f; break;
            case 3: at = new Vector3(center.x - halfX - gap, center.y, 0f); angle = -90f; break;
            default: at = new Vector3(center.x, center.y - halfY - gap, 0f); angle = 0f; break;
        }
        // ドットの格子にそろえる（ボスの左下が原点）。矢印は 7×4 ドット。奇数の向きは中心がドットのまん中なので、半ドットずらす。
        float left = center.x - halfX;
        float bottom = center.y - halfY;
        bool sideways = shellOpen == 1 || shellOpen == 3;
        float offX = sideways ? 0f : 0.5f;
        float offY = sideways ? 0.5f : 0f;
        at.x = left + (Mathf.Round((at.x - left) / dot - offX) + offX) * dot;
        at.y = bottom + (Mathf.Round((at.y - bottom) / dot - offY) + offY) * dot;
        at.z = center.z - 0.01f;

        float warn = ShellWarn();
        shellArrow.enabled = !(warn > 0f && Mathf.Repeat(Time.time * 7f, 1f) < 0.5f);
        shellArrow.transform.localPosition = at;
        shellArrow.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        shellArrow.transform.localScale = new Vector3(dot, dot, 1f);
    }

    static Sprite shellArrowSprite;
    /// <summary>上向きの矢印（7×4 ドットの三角）。1 テクセルが 1 ドットで、1 ワールド単位が 1 テクセル。</summary>
    static Sprite ShellArrowSprite
    {
        get
        {
            if (shellArrowSprite != null) return shellArrowSprite;
            const int w = 7, h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // 下の段から 7・5・3・1 ドット。
                    bool on = Mathf.Abs(x - 3) <= 3 - y;
                    tex.SetPixel(x, y, on ? Color.white : new Color(1f, 1f, 1f, 0f));
                }
            }
            tex.Apply();
            shellArrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
            shellArrowSprite.name = "ShellWeakArrow";
            return shellArrowSprite;
        }
    }

    float ShellWarn()
    {
        float left = shellTurnTime - shellClock;
        return left < ShellWarnTime ? 1f - left / ShellWarnTime : 0f;
    }

    // ---- おともボス ----
    // おとも（bossOrbiter）は、ふつうのブロックとして場に置き、置き場所を毎フレーム楕円の上へ動かす。
    // 楕円はボスより OrbitMargin マス外。列と重ならないように、ボスの上下にはおともが回るぶんの余白を取る（PlacedLocalTop と SpawnDueBoss）。
    readonly List<BlockPiece> orbiters = new();
    float[] orbitRespawnClock;
    float orbitAngle;
    const float OrbitMargin = 0.75f;

    /// <summary>おともボス。</summary>
    public bool Orbits => bossOrbiter != null && bossOrbitCount > 0;
    /// <summary>おともが回るぶん、ボスの上下に取る余白（マス）。</summary>
    public float OrbitReachCells => Orbits ? OrbitMargin + 0.6f : 0f;
    /// <summary>ボスの一部（おとも・光ブロック）。デッドラインで失敗にならず、図鑑に数えない。</summary>
    public bool IsBossPart => bossPart || shieldPylonPart;

    /// <summary>置き場所を動かす（おとも用）。見た目と当たり判定がついてくる。</summary>
    public void MoveSlot(Vector3 local)
    {
        slotLocal.x = local.x;
        slotLocal.y = local.y;
        if (!stumbleReady)
            transform.localPosition = new Vector3(local.x, local.y, transform.localPosition.z);
    }

    void TickOrbit()
    {
        if (!Orbits || !IsAlive || breaking || session == null) return;
        // ラスボスは、トゲが外れる（2 つ目の形態）まで、おともを出さない。
        if (bossKing && kingPhase < 2) return;
        if (orbitRespawnClock == null)
        {
            orbitRespawnClock = new float[bossOrbitCount];
            for (int i = 0; i < bossOrbitCount; i++)
                orbiters.Add(null);
        }

        bool moving = session.FieldMoving;
        if (moving)
            orbitAngle = Mathf.Repeat(orbitAngle + bossOrbitSpeed * Time.deltaTime, 360f);
        float cell = session.CellSize;
        float rx = Mathf.Abs(restScale.x) * 0.5f + OrbitMargin * cell;
        float ry = Mathf.Abs(restScale.y) * 0.5f + OrbitMargin * cell;
        for (int i = 0; i < bossOrbitCount; i++)
        {
            float a = (orbitAngle + i * 360f / bossOrbitCount) * Mathf.Deg2Rad;
            var at = new Vector3(slotLocal.x + Mathf.Cos(a) * rx, slotLocal.y + Mathf.Sin(a) * ry, slotLocal.z);
            var o = orbiters[i];
            if (o == null || !o.IsAlive)
            {
                // 倒された（壊れて消えたものも含む）ときだけ、戻るまで待つ。初めは待たずに出す。
                if (!ReferenceEquals(o, null))
                {
                    orbiters[i] = null;
                    orbitRespawnClock[i] = bossOrbitRespawn;
                }
                if (moving)
                    orbitRespawnClock[i] -= Time.deltaTime;
                if (orbitRespawnClock[i] <= 0f)
                    orbiters[i] = session.SpawnOrbiter(this, bossOrbiter, at);
                continue;
            }
            o.MoveSlot(at);
        }
    }

    // ---- ラスボス（継ぎはぎの王） ----
    // 形は最後まで王冠のまま。形態 1：おともなし。形態 2（HP 2/3）：王冠のトゲの先から、家来（おとも）3 体が分かれ出て周りを回る。
    // 形態 3（HP 1/3）：幽霊ゾンビと同じく、実体とすり抜けをくり返す（Ghosts）。レーザーはすり抜け中も当たる。
    // 頭の上に、残りの形態を 3 つの金色のドットで出す。形態が変わるときは、光って揺れ、火花を出す。
    const float KingPhase2Rate = 2f / 3f;
    const float KingPhase3Rate = 1f / 3f;
    const int KingMarkOrder = -4;
    static readonly Color KingMarkLit = new Color(1f, 0.82f, 0.3f, 1f);
    int kingPhase = 1;
    SpriteRenderer kingMarkBack;
    readonly List<SpriteRenderer> kingMarks = new();

    /// <summary>ラスボスの今の形態（1〜3）。ラスボスでなければ 0。</summary>
    public int KingPhase => bossKing ? kingPhase : 0;

    void TickKing()
    {
        if (!bossKing) return;
        if (!IsAlive || breaking)
        {
            HideKingMarks();
            return;
        }
        float ratio = ((level - 1) * stepHp + currentHp) / (float)SpawnTotalHp;
        if (kingPhase == 1 && ratio <= KingPhase2Rate)
            EnterKingPhase(2);
        else if (kingPhase == 2 && ratio <= KingPhase3Rate)
            EnterKingPhase(3);
        UpdateKingMarks();
    }

    void EnterKingPhase(int phase)
    {
        kingPhase = phase;
        float w = Mathf.Abs(transform.lossyScale.x);
        float h = Mathf.Abs(transform.lossyScale.y);
        if (phase == 2)
        {
            // 王冠のトゲの先（左右の端と真ん中）から火花を出す。家来はそこから分かれ出たように見せる。王冠の形と当たり判定はそのまま。
            for (int i = 0; i < 3; i++)
            {
                float x = (i == 0 ? 0.11f : i == 1 ? 0.5f : 0.89f) - 0.5f;
                if (EffectManager.Inst != null)
                    EffectManager.Inst.Rent(EffectType.ShellSpark, transform.position + new Vector3(x * w, 0.38f * h, 0f), Quaternion.identity);
            }
            // 1 本目の家来が真上（真ん中のトゲの上）から回り始める。
            orbitAngle = 90f;
            SoundManager.SE(SEType.ArmorDeflect);
        }
        else if (phase == 3)
        {
            ghostClock = 0f;
            ghostFade = 0f;
            if (EffectManager.Inst != null)
                EffectManager.Inst.Rent(EffectType.ShellSpark, transform.position, Quaternion.identity);
            SoundManager.SE(SEType.BossSummon);
        }
        PlayReact(false);
        if (CameraManager.Inst != null)
            CameraManager.Inst.Shake(CameraShakeLevel.Medium);
    }

    /// <summary>頭の上に、残りの形態を 3 つの金色のドット（2×2 ドット）で出す。過ぎた形態は暗くなる。</summary>
    void UpdateKingMarks()
    {
        if (session == null) return;
        Transform field = transform.parent;
        if (kingMarkBack == null)
            kingMarkBack = MakeShieldSprite("KingMarkBack", BlockSession.SquareSprite, KingMarkOrder, field);
        while (kingMarks.Count < 3)
            kingMarks.Add(MakeShieldSprite("KingMark", BlockSession.SquareSprite, KingMarkOrder + 1, field));

        float dot = ShieldDot();
        Vector3 center = field != null ? field.InverseTransformPoint(transform.position) : transform.position;
        float halfX = Mathf.Abs(restScale.x) * 0.5f;
        float halfY = Mathf.Abs(restScale.y) * 0.5f;
        float left = center.x - halfX;
        // 下地は 横 2 × 3 ドット ＋ すきま 1 ドット × 2 ＋ 左右の余白 1 ドット ＝ 10 ドット、縦 2 ＋ 上下 1 ＝ 4 ドット。
        float backW = 10f * dot;
        float backH = 4f * dot;
        float ox = left + Mathf.Round((center.x - backW * 0.5f - left) / dot) * dot;
        float oy = center.y + halfY + dot * 2f;
        float z = center.z - 0.01f;
        kingMarkBack.enabled = true;
        kingMarkBack.transform.localPosition = new Vector3(ox + backW * 0.5f, oy + backH * 0.5f, z);
        kingMarkBack.transform.localScale = new Vector3(backW, backH, 1f);
        kingMarkBack.color = new Color(0.08f, 0.08f, 0.1f, 0.7f);
        int lit = 4 - kingPhase;
        for (int i = 0; i < kingMarks.Count; i++)
        {
            var m = kingMarks[i];
            if (m == null) continue;
            m.enabled = true;
            m.transform.localPosition = new Vector3(ox + (1f + i * 3f + 1f) * dot, oy + 2f * dot, z - 0.001f);
            m.transform.localScale = new Vector3(dot * 2f, dot * 2f, 1f);
            m.color = i < lit ? KingMarkLit : new Color(0.3f, 0.3f, 0.34f, 0.6f);
        }
    }

    void HideKingMarks()
    {
        if (kingMarkBack != null) kingMarkBack.enabled = false;
        for (int i = 0; i < kingMarks.Count; i++)
            if (kingMarks[i] != null) kingMarks[i].enabled = false;
    }

    // ---- もぐもぐボス ----
    // 口に当たったボールを、飛んでいる途中のまま止めて隠す（BlockBall.BeEaten）。bossEatTime 秒たつと、口の下から下へ吐き出す。
    // 食べている間は、口に当てるとダメージが bossEatWeakRate 倍（弱点）。顔は、びくっ（口が開く）を繰り返してもぐもぐする。
    BlockBall eatenBall;
    float eatClock;
    float chewClock;
    const float ChewInterval = 0.35f;
    // 食べていることが分かるように：食べた瞬間に横へつぶれ（ぱくっ）、食べている間は横・縦に交互にふくらむ（もぐもぐ）。
    // 頭の上に、食べたボールの絵と、吐き出すまでの残り時間のドット（ChewDots 個）を出す。
    const float GulpTime = 0.15f;
    static readonly Vector2 GulpScale = new Vector2(1.16f, 0.84f);
    static readonly Vector2 ChewWide = new Vector2(1.07f, 0.94f);
    static readonly Vector2 ChewTall = new Vector2(0.96f, 1.05f);
    const int ChewDots = 5;
    const int EatSignOrder = -4;
    SpriteRenderer eatBack;
    SpriteRenderer eatIcon;
    readonly List<SpriteRenderer> eatDots = new();
    // 口の場所（ボスの絵の中の割合。まん中が 0、端が ±0.5）。
    const float MouthHalfWidth = 0.28f;
    const float MouthTop = -0.12f;

    /// <summary>もぐもぐボス。</summary>
    public bool Eats => bossEatTime > 0f;
    /// <summary>今、ボールを食べている。</summary>
    public bool Chewing => eatenBall != null;

    bool InMouth(Vector2 worldPoint)
    {
        Vector2 local = transform.InverseTransformPoint(worldPoint);
        return Mathf.Abs(local.x) <= MouthHalfWidth && local.y <= MouthTop;
    }

    /// <summary>口に当たったボールを食べる。食べたら true（ボールはダメージを与えずに止まる）。</summary>
    public bool TryEat(BlockBall ball, Vector2 worldPoint)
    {
        if (!Eats || ball == null || eatenBall != null || !IsAlive || breaking) return false;
        if (session != null && !session.IsOnCamera(this)) return false;
        if (!InMouth(worldPoint)) return false;
        eatenBall = ball;
        eatClock = 0f;
        chewClock = 0f;
        var ballSprite = ball.GetComponentInChildren<SpriteRenderer>(true);
        ShowEatSign(ballSprite != null ? ballSprite.color : Color.white);
        ball.BeEaten(transform.position);
        SoundManager.SE(SEType.BossEat);
        StartFlinch();
        return true;
    }

    void TickEat()
    {
        if (!Eats || eatenBall == null) return;
        if (!eatenBall.IsEaten)
        {
            // 手持ちに戻された（ステージの終わりなど）。
            eatenBall = null;
            HideEatSign();
            if (reactTime < 0f && !breaking)
                transform.localScale = restScale;
            return;
        }
        if (!IsAlive || breaking)
        {
            SpitBall();
            return;
        }
        if (session != null && !session.FieldMoving) return;

        eatClock += Time.deltaTime;
        chewClock += Time.deltaTime;
        if (chewClock >= ChewInterval)
        {
            chewClock = 0f;
            StartFlinch();
        }
        ApplyChewScale();
        UpdateEatSign();
        if (eatClock >= bossEatTime)
            SpitBall();
    }

    /// <summary>ぱくっ・もぐもぐの大きさ。当たったときの縮み（reactTime）の間は、そちらに任せる。</summary>
    void ApplyChewScale()
    {
        if (reactTime >= 0f) return;
        Vector2 k;
        if (eatClock < GulpTime)
            k = Vector2.Lerp(GulpScale, ChewWide, eatClock / GulpTime);
        else
            k = Mathf.FloorToInt((eatClock - GulpTime) / ChewInterval) % 2 == 0 ? ChewWide : ChewTall;
        transform.localScale = new Vector3(restScale.x * k.x, restScale.y * k.y, restScale.z);
    }

    void ShowEatSign(Color ballColor)
    {
        Transform field = transform.parent;
        if (eatBack == null)
        {
            eatBack = MakeShieldSprite("EatSignBack", BlockSession.SquareSprite, EatSignOrder, field);
            eatIcon = MakeShieldSprite("EatSignBall", DotBallSprite, EatSignOrder + 1, field);
        }
        if (eatIcon != null)
            eatIcon.color = new Color(ballColor.r, ballColor.g, ballColor.b, 1f);
        UpdateEatSign();
    }

    static Sprite dotBallSprite;
    /// <summary>5×5 ドットの丸（角の 4 ドットを抜いた四角）。1 テクセルが 1 ドット。</summary>
    static Sprite DotBallSprite
    {
        get
        {
            if (dotBallSprite != null) return dotBallSprite;
            const int n = 5;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                    // 左上に 1 ドットの光。
                    bool shine = x == 1 && y == 3;
                    var c = corner ? new Color(1f, 1f, 1f, 0f) : shine ? new Color(1f, 1f, 1f, 1f) : new Color(0.85f, 0.85f, 0.85f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            dotBallSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            dotBallSprite.name = "DotBall";
            return dotBallSprite;
        }
    }

    /// <summary>頭の上の印：暗い四角の上に、食べたボールの絵。その上に、残り時間のドットが右から消えていく。</summary>
    void UpdateEatSign()
    {
        if (eatBack == null || session == null) return;
        Transform field = transform.parent;
        Vector3 center = field != null ? field.InverseTransformPoint(transform.position) : transform.position;
        float cell = session.CellSize;
        float dot = ShieldDot();
        float top = center.y + Mathf.Abs(restScale.y) * 0.5f;
        var at = new Vector3(center.x, top + cell * 0.6f, center.z - 0.01f);

        // ドットの格子にそろえる（ボスの左下が原点）。
        float left = center.x - Mathf.Abs(restScale.x) * 0.5f;
        at.x = left + Mathf.Round((at.x - left) / dot) * dot;
        at.y = top + Mathf.Round((at.y - top) / dot) * dot;

        float back = dot * 7f;
        eatBack.enabled = true;
        eatBack.transform.localPosition = at;
        eatBack.transform.localScale = new Vector3(back, back, 1f);
        eatBack.color = new Color(0.08f, 0.08f, 0.1f, 0.7f);

        if (eatIcon != null && eatIcon.sprite != null)
        {
            eatIcon.enabled = true;
            eatIcon.transform.localPosition = at + new Vector3(0f, 0f, -0.001f);
            var size = eatIcon.sprite.bounds.size;
            float icon = dot * 5f;
            // 吐き出す直前は、ボールの絵が小刻みに揺れる。
            float shake = eatClock > bossEatTime - 0.5f ? (Mathf.Repeat(Time.time * 20f, 1f) < 0.5f ? dot : -dot) : 0f;
            eatIcon.transform.localPosition += new Vector3(shake, 0f, 0f);
            eatIcon.transform.localScale = new Vector3(icon / Mathf.Max(0.001f, size.x), icon / Mathf.Max(0.001f, size.y), 1f);
        }

        int lit = Mathf.CeilToInt(Mathf.Clamp01(1f - eatClock / Mathf.Max(0.01f, bossEatTime)) * ChewDots);
        float rowY = at.y + back * 0.5f + dot * 2f;
        float startX = at.x - (ChewDots - 1) * dot * 1.5f;
        for (int i = 0; i < ChewDots; i++)
        {
            if (eatDots.Count <= i)
                eatDots.Add(MakeShieldSprite("EatSignDot", BlockSession.SquareSprite, EatSignOrder + 1, field));
            var d = eatDots[i];
            if (d == null) continue;
            d.enabled = true;
            d.transform.localPosition = new Vector3(startX + i * dot * 3f, rowY, at.z);
            d.transform.localScale = new Vector3(dot * 2f, dot * 2f, 1f);
            d.color = i < lit ? new Color(1f, 0.6f, 0.5f, 1f) : new Color(0.08f, 0.08f, 0.1f, 0.55f);
        }
    }

    void HideEatSign()
    {
        if (eatBack != null) eatBack.enabled = false;
        if (eatIcon != null) eatIcon.enabled = false;
        for (int i = 0; i < eatDots.Count; i++)
        {
            if (eatDots[i] != null)
                eatDots[i].enabled = false;
        }
    }

    void SpitBall()
    {
        var ball = eatenBall;
        eatenBall = null;
        HideEatSign();
        if (reactTime < 0f && !breaking)
            transform.localScale = restScale;
        if (ball == null || !ball.IsEaten) return;
        // 口の下（ボスの下端より少し下）から、真下から少しずれた向きへ吐き出す。
        Vector3 mouth = transform.TransformPoint(new Vector3(0f, -0.5f, 0f));
        float pad = session != null ? session.CellSize * 0.3f : 0.3f;
        var at = new Vector2(mouth.x, mouth.y - pad);
        var dir = new Vector2(Random.Range(-0.45f, 0.45f), -1f);
        ball.Spit(at, dir);
        SoundManager.SE(SEType.BossSpit);
    }

    // ---- うろうろボス ----
    // 置き場所（slotLocal）の横の位置を少しずつ動かす。見た目と当たり判定は置き場所についてくる。
    // 壁かほかのブロックに着いたら、WanderTurnPause 秒止まって、顔をびくっとさせてから向きを変える。
    int wanderDir;
    float wanderPause;
    const float WanderTurnPause = 0.5f;

    /// <summary>うろうろボス。</summary>
    public bool Wanders => bossWanderSpeed > 0f;

    void TickWander()
    {
        if (!Wanders || !IsAlive || breaking || session == null || !session.FieldMoving) return;
        if (wanderDir == 0)
            wanderDir = Random.value < 0.5f ? -1 : 1;
        if (wanderPause > 0f)
        {
            wanderPause -= Time.deltaTime;
            return;
        }

        float half = Mathf.Abs(restScale.x) * 0.5f;
        float limit = session.FieldHalfWidth - half;
        float next = slotLocal.x + wanderDir * bossWanderSpeed * session.CellSize * Time.deltaTime;
        bool turn = false;
        if (next > limit || next < -limit)
        {
            next = Mathf.Clamp(next, -limit, limit);
            turn = true;
        }
        if (session.WanderBlocked(this, next))
        {
            next = slotLocal.x;
            turn = true;
        }

        slotLocal.x = next;
        if (!stumbleReady)
        {
            var pos = transform.localPosition;
            pos.x = next;
            transform.localPosition = pos;
        }
        if (turn)
        {
            wanderDir = -wanderDir;
            wanderPause = WanderTurnPause;
            StartFlinch();
        }
    }

    // ---- シールドボス ----
    // 左右の壁ぎわに光ブロック（shieldPylon）を出し、光の線でつなぐ。光ブロックが残っている割合だけ、シールドがダメージを止める。
    // 全部壊すと、シールドが消える。shieldRespawnTime 秒たつと、光ブロックとシールドが戻る。
    readonly List<BlockPiece> pylons = new();
    bool pylonsSpawned;
    float shieldDownClock;
    SpriteRenderer shieldBubble;
    // 光の線は、ドットの格子にそろえた四角の並び。線の上を明るいドットのかたまりが、光ブロックからボスへ流れる。
    readonly List<SpriteRenderer> shieldDots = new();
    static readonly Color ShieldColor = new Color(1f, 0.95f, 0.45f, 1f);
    static readonly Color ShieldFlowColor = new Color(1f, 1f, 0.85f, 1f);
    const float ShieldBubbleAlpha = 0.55f;
    const int ShieldBubbleMargin = 4;
    const float ShieldLineAlpha = 0.4f;
    const float ShieldFlowSpeed = 22f;
    const int ShieldFlowPeriod = 7;
    const int ShieldFlowLength = 3;
    const int ShieldBubbleOrder = -6;
    const int ShieldBeamOrder = -6;

    /// <summary>シールドボス。</summary>
    public bool Shields => shieldPylon != null;
    /// <summary>シールドボスの光ブロックのプレハブ。</summary>
    public BlockPiece ShieldPylonPrefab => shieldPylon;
    /// <summary>光ブロック自身。</summary>
    public bool IsShieldPylon => shieldPylonPart;
    /// <summary>シールドボスの光ブロックの数（1 か 2）。</summary>
    public int ShieldPylonCount => Mathf.Clamp(shieldPylonCount, 1, 2);

    int AlivePylons()
    {
        int alive = 0;
        for (int i = 0; i < pylons.Count; i++)
        {
            if (pylons[i] != null && pylons[i].IsAlive)
                alive++;
        }
        return alive;
    }

    /// <summary>シールドを通るダメージの割合。光ブロックが全部残っていれば 0、半分なら 0.5、なければ 1。</summary>
    public float ShieldPass
    {
        get
        {
            if (!Shields || pylons.Count == 0) return 1f;
            return 1f - (float)AlivePylons() / pylons.Count;
        }
    }

    /// <summary>セッションが出した光ブロックを受け取る（前のものは入れ替える）。</summary>
    public void SetPylons(List<BlockPiece> list)
    {
        pylons.Clear();
        pylons.AddRange(list);
        pylonsSpawned = true;
        shieldDownClock = 0f;
    }

    void TickShield()
    {
        if (!Shields) return;
        if (!IsAlive || breaking || session == null)
        {
            HideShieldVisuals();
            return;
        }
        if (!pylonsSpawned)
        {
            // 出現した次のフレームで、左右に光ブロックを出す（ボスの位置が決まってから）。
            pylonsSpawned = true;
            session.SpawnShieldPylons(this);
        }

        int alive = AlivePylons();
        if (alive == 0 && session.FieldMoving)
        {
            shieldDownClock += Time.deltaTime;
            if (shieldDownClock >= shieldRespawnTime)
            {
                shieldDownClock = 0f;
                session.SpawnShieldPylons(this);
                alive = AlivePylons();
            }
        }
        UpdateShieldVisuals(alive);
    }

    /// <summary>ゾンビの絵の 1 ドットの大きさ（場の座標）。</summary>
    float ShieldDot()
    {
        float perCell = sprite != null && sprite.sharedMaterial != null && sprite.sharedMaterial.HasProperty(DotScaleId)
            ? sprite.sharedMaterial.GetFloat(DotScaleId)
            : 8f;
        float cell = session != null ? session.CellSize : 1f;
        return cell / Mathf.Max(1f, perCell);
    }

    void UpdateShieldVisuals(int alive)
    {
        float pass = ShieldPass;
        float dot = ShieldDot();
        Transform field = transform.parent;
        Vector3 center = field != null ? field.InverseTransformPoint(transform.position) : transform.position;
        int dotsX = Mathf.RoundToInt(PlacedCellsX * Mathf.Max(1f, (session != null ? session.CellSize : 1f) / dot));
        int dotsY = Mathf.RoundToInt(PlacedCellsY * Mathf.Max(1f, (session != null ? session.CellSize : 1f) / dot));
        // ドットの格子の原点は、ボスの左下（ボスはマスにそろって置かれる）。
        Vector2 origin = new Vector2(center.x - dotsX * dot * 0.5f, center.y - dotsY * dot * 0.5f);

        if (shieldBubble == null)
            shieldBubble = MakeShieldSprite("ShieldBubble", ShieldBubbleSprite(dotsX, dotsY, dot), ShieldBubbleOrder, field);
        if (shieldBubble != null)
        {
            bool on = pass < 1f;
            shieldBubble.enabled = on;
            if (on)
            {
                shieldBubble.transform.localPosition = new Vector3(center.x, center.y, center.z);
                // 明るさは 3 段で脈打つ。半分通るときは、ときどき暗くなる。
                float wave = Mathf.Floor((Mathf.Sin(Time.time * 3f) * 0.5f + 0.5f) * 3f) / 3f;
                float a = ShieldBubbleAlpha * (1f - pass) * (0.75f + 0.25f * wave);
                if (pass > 0f)
                    a *= Mathf.Repeat(Time.time * 6f, 1f) < 0.8f ? 1f : 0.4f;
                shieldBubble.color = new Color(ShieldColor.r, ShieldColor.g, ShieldColor.b, a);
            }
        }

        // 光ブロックからボスへの線。ドットの格子に沿って 1 ドットずつ置く。
        int used = 0;
        for (int i = 0; i < pylons.Count; i++)
        {
            var p = pylons[i];
            if (p == null || !p.IsAlive) continue;
            Vector3 from = field != null ? field.InverseTransformPoint(p.transform.position) : p.transform.position;
            Vector2 d = (Vector2)(center - from);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) / dot));
            bool across = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            float head = Time.time * ShieldFlowSpeed + i * 3f;
            for (int k = 0; k <= steps; k++)
            {
                Vector2 at = (Vector2)from + d * ((float)k / steps);
                at.x = origin.x + (Mathf.Floor((at.x - origin.x) / dot) + 0.5f) * dot;
                at.y = origin.y + (Mathf.Floor((at.y - origin.y) / dot) + 0.5f) * dot;
                // 流れ：光ブロック側からボス側へ進む、明るいドットのかたまり。先頭ほど明るく、線の幅も 3 ドットになる。
                float phase = Mathf.Repeat(head - k, ShieldFlowPeriod);
                bool lit = phase < ShieldFlowLength;
                var sr = ShieldDotAt(used++, field);
                sr.enabled = true;
                sr.transform.localPosition = new Vector3(at.x, at.y, center.z - 0.01f);
                if (lit)
                {
                    sr.transform.localScale = across ? new Vector3(dot, dot * 3f, 1f) : new Vector3(dot * 3f, dot, 1f);
                    float bright = 1f - Mathf.Floor(phase) / ShieldFlowLength * 0.5f;
                    sr.color = new Color(ShieldFlowColor.r, ShieldFlowColor.g, ShieldFlowColor.b, bright);
                }
                else
                {
                    sr.transform.localScale = new Vector3(dot, dot, 1f);
                    sr.color = new Color(ShieldColor.r, ShieldColor.g, ShieldColor.b, ShieldLineAlpha);
                }
            }
        }
        for (int i = used; i < shieldDots.Count; i++)
        {
            if (shieldDots[i] != null)
                shieldDots[i].enabled = false;
        }
    }

    SpriteRenderer ShieldDotAt(int index, Transform field)
    {
        while (shieldDots.Count <= index)
            shieldDots.Add(MakeShieldSprite("ShieldDot", BlockSession.SquareSprite, ShieldBeamOrder, field));
        if (shieldDots[index] == null)
            shieldDots[index] = MakeShieldSprite("ShieldDot", BlockSession.SquareSprite, ShieldBeamOrder, field);
        return shieldDots[index];
    }

    /// <summary>
    /// シールドの光の絵。1 テクセルが 1 ドット。ボスより ShieldBubbleMargin ドット大きい楕円で、外へ向かって 3 段に薄くなる。
    /// </summary>
    static Sprite ShieldBubbleSprite(int dotsX, int dotsY, float dot)
    {
        int w = dotsX + ShieldBubbleMargin * 2;
        int h = dotsY + ShieldBubbleMargin * 2;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        float rx = w * 0.5f;
        float ry = h * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f - rx) / rx;
                float ny = (y + 0.5f - ry) / ry;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = r <= 0.8f ? 1f : r <= 0.9f ? 0.55f : r <= 1f ? 0.25f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        var made = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f / Mathf.Max(0.0001f, dot));
        made.name = "ShieldBubble";
        return made;
    }

    void HideShieldVisuals()
    {
        if (shieldBubble != null) shieldBubble.enabled = false;
        for (int i = 0; i < shieldDots.Count; i++)
        {
            if (shieldDots[i] != null)
                shieldDots[i].enabled = false;
        }
    }

    static SpriteRenderer MakeShieldSprite(string name, Sprite sprite, int order, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.enabled = false;
        return sr;
    }

    void OnDestroy()
    {
        // 食べたまま消えるときは、ボールを返す。
        if (eatenBall != null)
            SpitBall();
        // 光と線と、もぐもぐの印と、甲羅の矢印と、再生のゲージはボスの外（場）に置いているので、ボスと一緒に消す。
        if (regenGaugeBack != null) Destroy(regenGaugeBack.gameObject);
        if (kingMarkBack != null) Destroy(kingMarkBack.gameObject);
        foreach (var list in new[] { regenChargeDots, regenBreakDots, healFlowDots, kingMarks })
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) Destroy(list[i].gameObject);
        }
        if (shellArrow != null) Destroy(shellArrow.gameObject);
        if (eatBack != null) Destroy(eatBack.gameObject);
        if (eatIcon != null) Destroy(eatIcon.gameObject);
        for (int i = 0; i < eatDots.Count; i++)
        {
            if (eatDots[i] != null)
                Destroy(eatDots[i].gameObject);
        }
        if (shieldBubble != null)
        {
            if (shieldBubble.sprite != null)
                Destroy(shieldBubble.sprite.texture);
            Destroy(shieldBubble.gameObject);
        }
        for (int i = 0; i < shieldDots.Count; i++)
        {
            if (shieldDots[i] != null)
                Destroy(shieldDots[i].gameObject);
        }
    }

    /// <summary>シールドに弾かれた。光の火花を散らす。</summary>
    void PlayShieldDeflect(Vector2 worldPoint)
    {
        SoundManager.SE(SEType.ArmorDeflect);
        if (EffectManager.Inst == null) return;
        Vector3 outward = ((Vector3)worldPoint - transform.position).normalized;
        if (outward.sqrMagnitude < 0.0001f) outward = Vector3.up;
        EffectManager.Inst.Rent(EffectType.ShellSpark, worldPoint, Quaternion.FromToRotation(Vector3.up, outward));
    }

    // ---- 召喚ボス ----
    float bossSummonClock;
    /// <summary>召喚ボス。</summary>
    public bool BossSummons => bossSummonTime > 0f;
    /// <summary>召喚ボスが呼んだ雑魚の上限。</summary>
    public int BossSummonMax => Mathf.Max(1, bossSummonMax);
    /// <summary>召喚ボスに呼ばれた雑魚。呼んだボス（召喚の上限を数える）。</summary>
    public BlockPiece SummonedBy { get; set; }

    /// <summary>
    /// 召喚ボス。場が動いている間（幕・失敗・クリアの締めの間は止まる）、bossSummonTime 秒ごとに周りへ雑魚を呼ぶ。
    /// 呼ぶ直前の 0.4 秒は体を少しふくらませて、合図にする。呼べる空きがないときは、次の機会まで待つ。
    /// </summary>
    void TickBossSummon()
    {
        if (!BossSummons || !IsAlive || breaking || session == null || !session.FieldMoving) return;

        bossSummonClock += Time.deltaTime;
        float left = bossSummonTime - bossSummonClock;
        if (left > 0f)
        {
            // 合図：呼ぶ前に、顔がびくっとする。
            if (left <= SummonCueTime && left + Time.deltaTime > SummonCueTime)
                StartFlinch();
            return;
        }
        bossSummonClock = 0f;
        session.SummonAround(this);
    }

    const float SummonCueTime = 0.35f;

    /// 再生ボスの種。HP が減っていると溜まり、溜まりきると出現時の総 HP × bossHealRate を回復する。
    /// 溜まる間に一定のダメージを受けると種が割れ、しばらく溜めない。
    /// </summary>
    void TickBossHeal()
    {
        if (!BossHeals || !IsAlive || breaking) return;
        // 場が止まっている間（画面の幕・デッドラインに着いたあとの止め・片付け）は、時計を進めない。
        if (session != null && !session.FieldMoving) return;

        InvalidateFill();
        if (bossHealStunLeft > 0f)
        {
            bossHealStunLeft -= Time.deltaTime;
            return;
        }
        if (!MissingDurability())
        {
            bossHealClock = 0f;
            bossHealDamage = 0f;
            return;
        }

        bossHealClock += Time.deltaTime;
        if (bossHealClock < bossHealTime) return;

        bossHealClock = 0f;
        bossHealDamage = 0f;
        StartHealFlow();
        int total = (level - 1) * stepHp + currentHp;
        SetTotalHp(total + Mathf.RoundToInt(SpawnTotalHp * Mathf.Max(0f, bossHealRate)));
        RefreshColor();
        healTime = HealPop;
        healPulse = 1f;
        SoundManager.SE(SEType.RegenHeal);
        if (CameraManager.Inst != null)
            CameraManager.Inst.Shake(CameraShakeLevel.Small);
        PushFill();
    }

    void NoteBossHealDamage(int applied)
    {
        if (!BossHeals || bossHealStunLeft > 0f || bossHealClock <= 0f) return;

        bossHealDamage += applied;
        if (bossHealDamage < SpawnTotalHp * Mathf.Max(0.001f, bossHealBreakRate)) return;

        // 種が割れた。回復の溜めを捨てて、しばらく溜めない。
        bossHealClock = 0f;
        bossHealDamage = 0f;
        bossHealStunLeft = Mathf.Max(0f, bossHealStun);
        plateFlash = 0.16f;
        regenGaugeFlash = RegenGaugeFlashTime;
        SoundManager.SE(SEType.ArmorDeflect);
        if (CameraManager.Inst != null)
            CameraManager.Inst.Shake(CameraShakeLevel.Small);
        if (EffectManager.Inst != null)
            EffectManager.Inst.Rent(EffectType.ShellSpark, transform.position + transform.up * Mathf.Abs(transform.lossyScale.y) * 0.2f, Quaternion.identity);
    }

    // ---- 再生ボスのゲージ ----
    // 頭の上に、ドットのゲージを 2 段出す。上の太い段は回復が溜まるまで（水色）、下の細い段は種が割れるまで（クリーム色）。
    // 種が割れると、ゲージの下地が白く光り、下の段がオレンジになって、溜め直すまでの時間だけ減っていく。
    // 回復すると、上の段の水色のドットがボスの体へ流れ込む。HP が満タンで何も溜めていないときは出さない。
    const int RegenGaugeCells = 10;
    const int RegenGaugeOrder = -4;
    const float RegenGaugeFlashTime = 0.3f;
    const float HealFlowTime = 0.4f;
    static readonly Color RegenGaugeBack = new Color(0.08f, 0.08f, 0.1f, 0.7f);
    static readonly Color RegenGaugeEmpty = new Color(0.3f, 0.36f, 0.42f, 0.6f);
    static readonly Color RegenBreakColor = new Color(1f, 0.95f, 0.8f, 1f);
    static readonly Color RegenStunColor = new Color(1f, 0.6f, 0.3f, 1f);
    SpriteRenderer regenGaugeBack;
    readonly List<SpriteRenderer> regenChargeDots = new();
    readonly List<SpriteRenderer> regenBreakDots = new();
    float regenGaugeFlash;
    readonly List<SpriteRenderer> healFlowDots = new();
    readonly List<Vector3> healFlowFrom = new();
    readonly List<Vector3> healFlowTo = new();
    float healFlowClock = -1f;

    /// <summary>ゲージの横幅（ドット）。1 ドットのマスを 1 ドットあけて並べ、左右に 1 ドットの余白。</summary>
    const float RegenGaugeWidthDots = RegenGaugeCells * 2f + 1f;

    /// <summary>ゲージの i 番目のマスの中心の x。</summary>
    static float RegenGaugeCellX(Vector3 origin, int i, float dot) => origin.x + (1f + i * 2f + 0.5f) * dot;

    /// <summary>ゲージの左下（場のローカル座標、ドットの格子にそろえる）。</summary>
    Vector3 RegenGaugeOrigin(float dot, out Vector3 center)
    {
        Transform field = transform.parent;
        center = field != null ? field.InverseTransformPoint(transform.position) : transform.position;
        float halfX = Mathf.Abs(restScale.x) * 0.5f;
        float halfY = Mathf.Abs(restScale.y) * 0.5f;
        float left = center.x - halfX;
        float width = RegenGaugeWidthDots * dot;
        float x = left + Mathf.Round((center.x - width * 0.5f - left) / dot) * dot;
        float y = center.y + halfY + dot * 2f;
        return new Vector3(x, y, center.z - 0.01f);
    }

    void UpdateRegenGauge()
    {
        if (!BossHeals || session == null) return;
        bool show = IsAlive && !breaking && (MissingDurability() || bossHealStunLeft > 0f);
        if (!show)
        {
            HideRegenGauge();
            return;
        }

        Transform field = transform.parent;
        if (regenGaugeBack == null)
            regenGaugeBack = MakeShieldSprite("RegenGaugeBack", BlockSession.SquareSprite, RegenGaugeOrder, field);
        while (regenChargeDots.Count < RegenGaugeCells)
            regenChargeDots.Add(MakeShieldSprite("RegenGaugeCharge", BlockSession.SquareSprite, RegenGaugeOrder + 1, field));
        while (regenBreakDots.Count < RegenGaugeCells)
            regenBreakDots.Add(MakeShieldSprite("RegenGaugeBreak", BlockSession.SquareSprite, RegenGaugeOrder + 1, field));

        float dot = ShieldDot();
        Vector3 o = RegenGaugeOrigin(dot, out _);
        // 下地：横は 1 ドットのマスを 1 ドットあけて並べ、左右に 1 ドットの余白。縦は 下の余白 1・割れる段 1・すきま 1・溜まる段 2・上の余白 1。
        float backW = RegenGaugeWidthDots * dot;
        float backH = 6f * dot;
        if (regenGaugeFlash > 0f)
            regenGaugeFlash -= Time.deltaTime;
        float white = Mathf.Clamp01(regenGaugeFlash / RegenGaugeFlashTime);
        regenGaugeBack.enabled = true;
        regenGaugeBack.transform.localPosition = o + new Vector3(backW * 0.5f, backH * 0.5f, 0f);
        regenGaugeBack.transform.localScale = new Vector3(backW, backH, 1f);
        regenGaugeBack.color = Color.Lerp(RegenGaugeBack, new Color(1f, 1f, 1f, 0.9f), white);

        bool stunned = bossHealStunLeft > 0f;
        float charge = stunned ? 0f : RegenCharge();
        int chargeLit = Mathf.FloorToInt(charge * RegenGaugeCells + 0.0001f);
        // もうすぐ回復するときは、溜まった段が白く点滅する。
        bool soon = charge > 0.8f && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
        float crack = PodCrack();
        int breakLit = Mathf.CeilToInt(crack * RegenGaugeCells - 0.0001f);

        for (int i = 0; i < RegenGaugeCells; i++)
        {
            float x = RegenGaugeCellX(o, i, dot);
            var c = regenChargeDots[i];
            if (c != null)
            {
                c.enabled = true;
                c.transform.localPosition = new Vector3(x, o.y + 4f * dot, o.z - 0.001f);
                c.transform.localScale = new Vector3(dot, dot * 2f, 1f);
                c.color = i < chargeLit ? (soon ? Color.white : RegenHot) : RegenGaugeEmpty;
            }
            var b = regenBreakDots[i];
            if (b != null)
            {
                b.enabled = true;
                b.transform.localPosition = new Vector3(x, o.y + 1.5f * dot, o.z - 0.001f);
                b.transform.localScale = new Vector3(dot, dot, 1f);
                b.color = i < breakLit ? (stunned ? RegenStunColor : RegenBreakColor) : RegenGaugeEmpty;
            }
        }
    }

    void HideRegenGauge()
    {
        if (regenGaugeBack != null) regenGaugeBack.enabled = false;
        for (int i = 0; i < regenChargeDots.Count; i++)
            if (regenChargeDots[i] != null) regenChargeDots[i].enabled = false;
        for (int i = 0; i < regenBreakDots.Count; i++)
            if (regenBreakDots[i] != null) regenBreakDots[i].enabled = false;
    }

    /// <summary>回復した瞬間に、ゲージの溜まる段から、水色のドットをボスの体へ流す。</summary>
    void StartHealFlow()
    {
        if (session == null) return;
        Transform field = transform.parent;
        float dot = ShieldDot();
        Vector3 o = RegenGaugeOrigin(dot, out Vector3 center);
        float halfX = Mathf.Abs(restScale.x) * 0.5f;
        float halfY = Mathf.Abs(restScale.y) * 0.5f;
        healFlowFrom.Clear();
        healFlowTo.Clear();
        for (int i = 0; i < RegenGaugeCells; i++)
        {
            if (healFlowDots.Count <= i)
                healFlowDots.Add(MakeShieldSprite("RegenHealFlow", BlockSession.SquareSprite, RegenGaugeOrder + 1, field));
            healFlowFrom.Add(new Vector3(RegenGaugeCellX(o, i, dot), o.y + 4f * dot, o.z - 0.002f));
            healFlowTo.Add(new Vector3(
                center.x + Random.Range(-0.55f, 0.55f) * halfX,
                center.y + Random.Range(-0.5f, 0.3f) * halfY,
                o.z - 0.002f));
        }
        healFlowClock = 0f;
        HideRegenGauge();
    }

    void TickHealFlow()
    {
        if (healFlowClock < 0f) return;
        healFlowClock += Time.deltaTime;
        float t = Mathf.Clamp01(healFlowClock / HealFlowTime);
        bool done = t >= 1f || !IsAlive;
        float dot = ShieldDot();
        Vector3 o = RegenGaugeOrigin(dot, out _);
        for (int i = 0; i < healFlowDots.Count && i < healFlowFrom.Count; i++)
        {
            var d = healFlowDots[i];
            if (d == null) continue;
            if (done)
            {
                d.enabled = false;
                continue;
            }
            // 少しずつずらして出し、はじめはゆっくり、体に近づくほど速く落ちる。
            float local = Mathf.Clamp01((t - i * 0.03f) / 0.7f);
            float e = local * local;
            Vector3 p = Vector3.Lerp(healFlowFrom[i], healFlowTo[i], e);
            // ドットは場の子なので、場が下りても一緒に動く。位置はゲージを原点にしたドットの格子にそろえる。
            // 横は 1 ドット幅なので、中心はドットのまん中（半ドットずらす）。縦は 2 ドットなので、格子の線の上。
            p.x = o.x + (Mathf.Round((p.x - o.x) / dot - 0.5f) + 0.5f) * dot;
            p.y = o.y + Mathf.Round((p.y - o.y) / dot) * dot;
            d.enabled = local < 1f;
            d.transform.localPosition = p;
            d.transform.localScale = new Vector3(dot, dot * 2f, 1f);
            d.color = RegenHot;
        }
        if (done)
            healFlowClock = -1f;
    }

    /// <summary>種のひび。割れるまでに与えたダメージの割合。割れた直後は 1 から消えていく。</summary>
    float PodCrack()
    {
        if (bossHealStunLeft > 0f)
            return Mathf.Clamp01(bossHealStunLeft / Mathf.Max(0.01f, bossHealStun));
        float need = SpawnTotalHp * Mathf.Max(0.001f, bossHealBreakRate);
        return Mathf.Clamp01(bossHealDamage / need);
    }

    /// <summary>残りの総 HP を決め直す。出現したときの総 HP を超えない。</summary>
    void SetTotalHp(int total)
    {
        int spawnTotal = SpawnTotalHp;
        total = Mathf.Clamp(total, 1, spawnTotal);
        int below = (spawnLevel - 1) * stepHp;
        if (total > below)
        {
            level = spawnLevel;
            barMax = spawnBar;
            currentHp = total - below;
            return;
        }

        level = Mathf.Max(1, Mathf.CeilToInt(total / (float)stepHp));
        barMax = Mathf.Max(1, stepHp);
        currentHp = total - (level - 1) * stepHp;
    }

    void BindTraitMarks()
    {
        if (armorBottom && !HasLiveMarks(plateMarks))
            plateMarks = ChildMarks();

        if (HasLiveMarks(plateMarks))
        {
            plateColors = new Color[plateMarks.Length];
            for (int i = 0; i < plateMarks.Length; i++)
                plateColors[i] = plateMarks[i] != null ? plateMarks[i].color : Color.white;
        }

        if (regenMark == null && regenDelay > 0f)
            regenMark = FindChild("Regen");

        if (regenMark != null)
            regenMarkScale = regenMark.localScale;
    }

    static bool HasLiveMarks(SpriteRenderer[] marks)
    {
        if (marks == null) return false;
        for (int i = 0; i < marks.Length; i++)
            if (marks[i] != null) return true;
        return false;
    }

    SpriteRenderer[] ChildMarks()
    {
        var found = GetComponentsInChildren<SpriteRenderer>(true);
        int count = 0;
        for (int i = 0; i < found.Length; i++)
            if (found[i] != null && found[i] != sprite)
                count++;
        if (count == 0) return null;

        var marks = new SpriteRenderer[count];
        int n = 0;
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] == null || found[i] == sprite) continue;
            marks[n++] = found[i];
        }
        return marks;
    }

    Transform FindChild(string childName)
    {
        var children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            var child = children[i];
            if (child != null && child != transform && child.name == childName)
                return child;
        }
        return null;
    }

    static Material SharedFill()
    {
        if (sharedFill != null) return sharedFill;

        var shader = Shader.Find(LevelShader);
        if (shader == null)
        {
            Debug.LogWarning("BlockLevelFill が見つかりません。");
            return null;
        }

        sharedFill = new Material(shader) { name = "BlockLevelFill" };
        return sharedFill;
    }
}
