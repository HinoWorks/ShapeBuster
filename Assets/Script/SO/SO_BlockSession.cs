using UnityEngine;

/// <summary>ブロックの形 1 つと、出始める段。石・装甲・再生で使う。</summary>
[System.Serializable]
public class BlockShape
{
    public BlockPiece prefab;
    [Tooltip("出始める段（stageIndex）。6 なら段 6 以降に出る。0 なら最初から")]
    [Min(0)] public int fromStage;
}

/// <summary>
/// ブロック崩しで使うプレハブ。パスではなく参照で持つ。
/// </summary>
[CreateAssetMenu(menuName = "SO/BlockSession", fileName = "SO_BlockSession")]
public class SO_BlockSession : ScriptableObject
{
    [Header("フィールド")]
    public GameObject leftWall;
    public GameObject rightWall;
    public GameObject deadline;
    public GameObject launchLimit;
    public GameObject laserBeam;
    public GameObject laserBeamCross;
    public GameObject poisonPool;
    [Tooltip("ボムボールの爆発。攻撃範囲の円の中にだけ出る（BlockBombBlast）")]
    public GameObject bombBlast;
    [Tooltip("膨張ゾンビの爆発。ボムボールと同じ作りの色違い（BlockBombBlast）")]
    public GameObject bloatBlast;
    [Tooltip("自動回収機。スキル（CollectorUnlock）を取ると 1 体出て、落ちている資源を拾う。速さや拾う範囲はプレハブで決める")]
    public BlockCollector collector;
    [Tooltip("パワーアップエリア。スキル（PowerAreaUnlock）を取ると 1 つ出て、中から撃ったボールの攻撃力が上がる。大きさや移る間隔はプレハブで決める")]
    public BlockPowerArea powerArea;

    [Space(10)]
    [Header("ブロック")]
    public BlockPiece square;
    public BlockPiece wide;
    public BlockPiece tall;
    public BlockPiece solid;
    [Tooltip("石の形（四角も含めて全部並べる）。石を出すときに、その段で出られる形から、各プレハブの weight で選ぶ。増やしても石の出やすさは変わらない。出られる形がなければ solid を出す")]
    public BlockShape[] solidShapes;
    public BlockPiece armor;
    [Tooltip("装甲の形（1×1 も含めて全部並べる）。選び方は石の形と同じ。増やしても装甲の出やすさは変わらない。出られる形がなければ armor を出す")]
    public BlockShape[] armorShapes;
    public BlockPiece regen;
    [Tooltip("再生の形（1×1 も含めて全部並べる）。選び方は石の形と同じ。増やしても再生の出やすさは変わらない。出られる形がなければ regen を出す")]
    public BlockShape[] regenShapes;
    [Tooltip("膨張。倒すと周りを巻き込んで爆発する")]
    public BlockPiece bloat;
    [Tooltip("分裂。倒すと小さいゾンビ 2 体に分かれる。小さいゾンビはこのプレハブの splitInto")]
    public BlockPiece split;
    [Tooltip("幽霊。ときどき半透明になり、その間はボールがすり抜ける。レーザーだけが当たる")]
    public BlockPiece ghost;
    [Tooltip("せっかち。下がとがった五角形。すぐ下が空いていると、予告してから 1 マス下りる")]
    public BlockPiece hasty;
    [Tooltip("くるり。三角。予告してから 90° ずつ向きを変える（左・上・右を行き来する）")]
    public BlockPiece spin;
    [Tooltip("ガラス。2×2 マスで、割れると中のゾンビが出る。資源は落とさない")]
    public BlockPiece glass;
    [Tooltip("宝箱。HP が高く、壊すと AA を多く落とす")]
    public BlockPiece chest;
    public BlockPiece boss;
    [Tooltip("2 体目以降のボス。ステージの bossIndex と、プレハブの bossIndex が一致したものを出す")]
    public BlockPiece[] bosses;

    [Space(10)]
    [Header("配置")]
    [Tooltip("開始時にブロックで埋める割合。0.7 なら 70%。")]
    public float baseFill = 0.7f;
    [Tooltip("ボス出現後の配置率に掛ける倍率。出現自体は続く。")]
    public float bossFillScale = 0.7f;
    [Tooltip("時間で増える配置率の上限。")]
    public float maxFill = 0.85f;
    [Tooltip("1秒ごとに足す配置率。")]
    public float fillPerSecond = 0.002f;

    [Space(10)]
    [Header("下降")]
    [Tooltip("開始時の下降速度。ワールド単位/秒。ステージの blockSpeedRate をさらに掛ける。")]
    public float baseSpeed = 0.1f;
    [Tooltip("1秒ごとに足す下降速度。")]
    public float speedPerSecond = 0.005f;

    [Space(10)]
    [Header("HP")]
    [Tooltip("1マスの開始HP。ステージの blockHpRate をさらに掛ける。")]
    public int baseHp = 2;
    [Tooltip("この秒数に達したら、HPに hpStepRate を掛ける（1段階上がる）。ボスはこの後に出るので、上がった状態で出る。")]
    public float hpStepTime = 25f;
    [Tooltip("hpStepTime 秒からHPに掛ける倍率。")]
    public float hpStepRate = 1.5f;
    [Tooltip("エンドレス（クリア済みのステージ）で、ボスの出現時間（stageTime）から何秒ごとにHPを上げるか。")]
    public float endlessHpInterval = 10f;
    [Tooltip("エンドレスで、endlessHpInterval 秒ごとにHPへ掛けていく倍率。stageTime ちょうどで1回目を掛ける。")]
    public float endlessHpRate = 1.2f;
    [Tooltip("1マス増えるごとに足すHP倍率。各ブロックプレハブの hpScale もさらに掛ける。")]
    public float sizeHpScale = 1f;
    [Tooltip("ヘビーボールが殻（装甲ゾンビ・甲羅ボス）を貫通したとき、本体に通るダメージの割合。図鑑の研究（装甲の貫通）を足す。0.3 なら 30%。")]
    [Range(0f, 1f)] public float heavyShellDamageRate = 0.3f;

    [Space(10)]
    [Header("クリアの締め")]
    [Tooltip("ボスを倒したあと、リザルトへ進むまでの秒数。この間に残ったゾンビが近い順に倒れ、場の資源が吸い込まれる。0 にすると、前のようにすぐリザルトへ進む。")]
    public float clearOutTime = 1.4f;
    [Tooltip("残ったゾンビが倒れ終わるまでの秒数。ボスから遠いものほど遅れて倒れる。clearOutTime より短くする。")]
    public float clearRippleTime = 0.7f;
    [Tooltip("クリアしたとき、場に残っている資源を全部吸い込んでもらえるようにする。オフにすると、前のように拾っていない資源は消える。")]
    public bool clearCollectResources = true;

    [Space(10)]
    [Header("当たったときのびくっ")]
    [Tooltip("ボールなどが当たって倒れなかったゾンビが、目を見開いて口を開ける（顔だけ。体は動かさない）。オフにすると、前の見た目（白く光って膨らむだけ）に戻る。")]
    public bool hitFlinch = true;
    [Tooltip("びくっが続く秒数。続けて当たっても数え直さない。")]
    public float hitFlinchTime = 0.3f;
    [Tooltip("びくっが終わってから、次にびくっとできるまでの秒数。撃たれ続けても、ずっと驚いた顔にならないようにする。")]
    public float hitFlinchCooldown = 1.2f;

    [Space(10)]
    [Header("盤面")]
    [Tooltip("ブロック同士の隙間。ワールド単位。")]
    public float blockGap = 0.1f;
    [Tooltip("端のブロックの外縁と、壁の内側面との隙間。ワールド単位。")]
    public float wallSideGap = 0.15f;
    [Tooltip("10列のときのブロックサイズ。カメラ幅に対する比率。0.5 なら幅の 20分の1。")]
    public float blockSizeScale = 0.5f;
    [Tooltip("ステージの列数が 0 以下のときの列数。")]
    public int defaultColumns = 10;
    [Tooltip("画面上端にある、見えない天井の厚さ。")]
    public float wallThickness = 0.3f;
    [Tooltip("カメラの外まで壁を塗る余白。画面シェイクで隙間が出ない量。")]
    public float wallOverscan = 2f;

    [Space(10)]
    [Header("壁の仕掛け")]
    [Tooltip("減速帯を出すか判定する間隔（秒）。判定ごとに、ステージの確率（wallSlowChance）で出す。加速帯はスキルの間隔で出す。")]
    public float wallGimmickInterval = 6f;
    [Tooltip("壁の帯の上の端を、天井から何マスあけるか。")]
    public float wallBandTopGap = 2.5f;
    [Tooltip("加速帯のプレハブ。見た目はプレハブの子で決める。空なら出さない")]
    public BlockWallBand wallBoostBand;
    [Tooltip("減速帯のプレハブ。見た目はプレハブの子で決める。空なら出さない")]
    public BlockWallBand wallSlowBand;
    [Tooltip("加速帯が出る間隔（秒）の素の値。スキル WallBoostInterval（1 Lv あたり負の秒）を足した値が実際の間隔。スキルを取るまでは出ない。")]
    public float wallBoostBaseInterval = 22f;
    [Tooltip("加速帯が出る間隔の下限（秒）。")]
    public float wallBoostMinInterval = 4f;
    [Tooltip("加速帯が同時に出る数の上限。")]
    public int wallBoostMax = 2;
    [Tooltip("加速帯が残る秒数。消える前の 1.5 秒は点滅する。")]
    public float wallBoostLife = 12f;
    [Tooltip("加速帯の高さ（マス数）。")]
    public float wallBoostCells = 2f;
    [Tooltip("加速帯に触れたボールの速さの倍率（素の値）。スキル WallBoostPower の値を足す。")]
    public float wallBoostRate = 1.6f;
    [Tooltip("加速が続く秒数。後半の半分で元の速さへ戻る。")]
    public float wallBoostTime = 1.6f;
    [Tooltip("減速帯が同時に出る数の上限。")]
    public int wallSlowMax = 1;
    [Tooltip("減速帯が残る秒数。消える前の 1.5 秒は点滅する。")]
    public float wallSlowLife = 10f;
    [Tooltip("減速帯の高さ（マス数）。")]
    public float wallSlowCells = 2f;
    [Tooltip("減速帯に触れたボールの速さの倍率。")]
    public float wallSlowRate = 0.55f;
    [Tooltip("減速が続く秒数。後半の半分で元の速さへ戻る。")]
    public float wallSlowTime = 2f;
}
