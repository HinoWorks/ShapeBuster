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
