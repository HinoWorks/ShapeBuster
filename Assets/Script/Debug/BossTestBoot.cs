using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// ボスの確認用のシーン（Assets/Scenes/BossTest.unity）の起動役。エディタでだけ動く。
/// 再生すると、本編のシーン（SampleScene）を読み込み、タイトルを飛ばして、選んだ段で選んだボスをすぐ出す。
///
/// - セーブは、いつものセーブ（SaveFile.es3）を BossTest.es3 に写してから、そちらに読み書きする。
///   スキルや図鑑はいつもと同じ状態で遊べて、倒した記録や拾った資源は、いつものセーブに残らない。
/// - R キーで、同じ設定でもう一度始める（リザルトからでも）。
/// </summary>
public class BossTestBoot : MonoBehaviour
{
    [Tooltip("出すボスの bossIndex。0 大ゾンビ、1 甲羅、2 再生、15 召喚など（LevelDesign/BossDesign.md の 3 章）")]
    [SerializeField] int bossIndex = 15;
    [Tooltip("遊ぶ段。雑魚の種類と HP、ボスの bossHpRate、召喚ボスが呼ぶ雑魚は、この段のものになる")]
    [SerializeField] int stageIndex = 10;
    [Tooltip("オンなら、ふつうの列も出す。オフなら、ボスだけ")]
    [SerializeField] bool spawnRows;
    [Tooltip("オンなら、ボスが画面のまん中まで下りたら、場の下降を止める")]
    [SerializeField] bool holdBoss = true;
    [Tooltip("オンなら、デッドラインに着いても負けない")]
    [SerializeField] bool noFail = true;

    [Header("自分の強さ")]
    [Tooltip("オンなら、手持ちのボールと攻撃力を下の値にする。オフなら、いつものセーブのスキルのまま。始めるときに、セーブの強さをコンソールに出す")]
    [SerializeField] bool overridePlayer;
    [Tooltip("普通のボールの数")]
    [SerializeField, Range(1, 40)] int normalBalls = 5;
    [Tooltip("ボムの数（0 なら持っていない）")]
    [SerializeField, Range(0, 3)] int bomb;
    [Tooltip("縦レーザーの数")]
    [SerializeField, Range(0, 3)] int laser;
    [Tooltip("横レーザーの数")]
    [SerializeField, Range(0, 3)] int laserRow;
    [Tooltip("ヘビーの数")]
    [SerializeField, Range(0, 3)] int heavy;
    [Tooltip("オービットの数")]
    [SerializeField, Range(0, 3)] int orbit;
    [Tooltip("クロスレーザーの数")]
    [SerializeField, Range(0, 3)] int cross;
    [Tooltip("ポイズンの数")]
    [SerializeField, Range(0, 3)] int poison;
    [Tooltip("攻撃力（%）。スキルの攻撃力（加算・倍率）を全部最大まで取ったときを 100 とする。マイルストーンと図鑑の分は、セーブのまま掛ける。-1 ならセーブのまま")]
    [SerializeField, Range(-1f, 150f)] float powerPercent = -1f;
    [Tooltip("クリティカル率（0〜1）。-1 ならセーブのまま")]
    [SerializeField, Range(-1f, 1f)] float critRate = -1f;

    const string MainScenePath = "Assets/Scenes/SampleScene.unity";
    const string MainSaveFile = "SaveFile.es3";
    const string TestSaveFile = "BossTest.es3";

    bool started;

    void Awake()
    {
#if UNITY_EDITOR
        DontDestroyOnLoad(gameObject);
        ApplySettings();
        UseTestSave();
        // プレイを止めきってから、保存先と設定を元に戻す（止める途中の最後の書き込みは、まだ BossTest.es3 へ）。
        UnityEditor.EditorApplication.playModeStateChanged -= RestoreOnEditMode;
        UnityEditor.EditorApplication.playModeStateChanged += RestoreOnEditMode;
        EditorSceneManager.LoadSceneInPlayMode(MainScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        StartWhenReady().Forget();
#else
        Destroy(gameObject);
#endif
    }

    void OnValidate()
    {
        // 再生中に Inspector で変えたら、次に始めるとき（R キー）から使う。
        if (Application.isPlaying && started)
            ApplySettings();
    }

#if UNITY_EDITOR
    static void RestoreOnEditMode(UnityEditor.PlayModeStateChange change)
    {
        if (change != UnityEditor.PlayModeStateChange.EnteredEditMode) return;
        UnityEditor.EditorApplication.playModeStateChanged -= RestoreOnEditMode;
        ES3Settings.defaultSettings.path = MainSaveFile;
        BossTestMode.Active = false;
    }
#endif

    void ApplySettings()
    {
        BossTestMode.Active = true;
        BossTestMode.BossIndex = bossIndex;
        BossTestMode.SpawnRows = spawnRows;
        BossTestMode.HoldBoss = holdBoss;
        BossTestMode.NoFail = noFail;
        BossTestMode.OverridePlayer = overridePlayer;
        BossTestMode.NormalBalls = normalBalls;
        BossTestMode.SpecialBalls[(int)BlockBallKind.Bomb] = bomb;
        BossTestMode.SpecialBalls[(int)BlockBallKind.Laser] = laser;
        BossTestMode.SpecialBalls[(int)BlockBallKind.LaserRow] = laserRow;
        BossTestMode.SpecialBalls[(int)BlockBallKind.Heavy] = heavy;
        BossTestMode.SpecialBalls[(int)BlockBallKind.Orbit] = orbit;
        BossTestMode.SpecialBalls[(int)BlockBallKind.Cross] = cross;
        BossTestMode.SpecialBalls[(int)BlockBallKind.Poison] = poison;
        BossTestMode.PowerPercent = powerPercent;
        BossTestMode.CritRate = critRate;
    }

    /// <summary>セーブの強さ（スキル・マイルストーン・図鑑）をコンソールに出す。Inspector の値を決める目安。</summary>
    static void LogSavePower()
    {
        bool keep = BossTestMode.OverridePlayer;
        BossTestMode.OverridePlayer = false;
        var kinds = new[] { BlockBallKind.Bomb, BlockBallKind.Laser, BlockBallKind.LaserRow, BlockBallKind.Heavy, BlockBallKind.Orbit, BlockBallKind.Cross, BlockBallKind.Poison };
        var specials = new System.Text.StringBuilder();
        foreach (var kind in kinds)
        {
            int copies = SkillTreeBonus.BallCopies(kind);
            if (copies > 0)
                specials.Append($" {kind}×{copies}");
        }
        Debug.Log($"<color=lime>ボスの確認：セーブの強さ　普通のボール {SkillTreeBonus.NormalBallCount}、特殊{(specials.Length > 0 ? specials.ToString() : " なし")}、"
            + $"攻撃力 {SkillTreeBonus.SaveCommonPower:0.##}（スキルの分は最大の {SkillTreeBonus.SkillPower / SkillTreeBonus.MaxSkillPower * 100f:0.#}%）、クリティカル {SkillTreeBonus.CritRate:P0}</color>");
        BossTestMode.OverridePlayer = keep;
    }

    /// <summary>いつものセーブを写して、読み書きの先をそちらにする。SaveLoader が読む前に行う。</summary>
    static void UseTestSave()
    {
        string dir = Application.persistentDataPath;
        string main = Path.Combine(dir, MainSaveFile);
        string test = Path.Combine(dir, TestSaveFile);
        if (File.Exists(main))
            File.Copy(main, test, true);
        else if (File.Exists(test))
            File.Delete(test);
        ES3Settings.defaultSettings.path = TestSaveFile;
        Debug.Log($"<color=lime>ボスの確認：セーブは {TestSaveFile} を使う（いつものセーブは書き換えない）</color>");
    }

    async UniTaskVoid StartWhenReady()
    {
        var token = this.GetCancellationTokenOnDestroy();
        bool canceled = await UniTask.WaitUntil(
                () => GameWatcher.Inst != null && StageTimeManager.Inst != null && GameParamManager.isInitEnd
                    && GameWatcher.Inst.currentGameState == GameStateType.Title,
                cancellationToken: token)
            .SuppressCancellationThrow();
        if (canceled) return;
        // 起動の処理が落ち着くまで、少し待つ。
        await UniTask.DelayFrame(5, cancellationToken: token).SuppressCancellationThrow();
        StartBoss();
    }

    void StartBoss()
    {
        started = true;
        ApplySettings();
        LogSavePower();
        StageTimeManager.Inst.SetStageIndex(stageIndex);
        GameWatcher.Inst.ChangeScreen(GameStateType.InGame_Ready);
        Debug.Log($"<color=lime>ボスの確認：段 {stageIndex}・bossIndex {bossIndex} で始める（R でやり直し）</color>");
    }

    void Update()
    {
        if (!started) return;
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            StartBoss();
    }
}
