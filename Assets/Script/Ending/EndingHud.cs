using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// バッドの道（思い出したあと）でだけ出す UI。実行時に作る（LevelDesign/TrueStory.md の 11 章）。
/// - アウトゲーム：裏のスキルツリーを開くボタン（左下）。
/// - 裏のスキルツリー：12 個の一本道。上から順に、新しい資源（にくしみ）で取る。
/// - インゲーム（段 14）：にくしみの数（上のまん中）。
/// ランが終わったら、増えたにくしみを書き出す（1 体ごとには書かない）。
/// </summary>
public class EndingHud : MonoBehaviour
{
    // Canvas_OutGame（50）より上、Canvas_Title（125）とオプション（1000）より下。
    const int HudOrder = 60;
    const int TreeOrder = 70;

    static EndingHud inst;

    Canvas hudCanvas;
    GameObject treeButton;
    TextMeshProUGUI treeButtonLabel;
    GameObject hateCounter;
    TextMeshProUGUI hateLabel;

    Canvas treeCanvas;
    TextMeshProUGUI treeHate;
    readonly System.Collections.Generic.List<Row> rows = new();

    class Row
    {
        public Image back;
        public TextMeshProUGUI name;
        public TextMeshProUGUI desc;
        public TextMeshProUGUI cost;
        public Button button;
        public TextMeshProUGUI buttonLabel;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (inst != null) return;
        var go = new GameObject("EndingHud");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<EndingHud>();
    }

    void Awake()
    {
        BuildHud();
        GameEvent.GameState.SetGameState.Subscribe(OnGameState).AddTo(this);
        EndingRuntime.Changed.Subscribe(_ => Refresh()).AddTo(this);
        EndingRuntime.HateChanged.Subscribe(_ => RefreshHate()).AddTo(this);
        Loc.Changed += OnLanguage;
        Refresh();
    }

    void OnDestroy()
    {
        Loc.Changed -= OnLanguage;
        if (inst == this) inst = null;
    }

    void OnLanguage(GameLanguage _)
    {
        if (treeButtonLabel != null)
            treeButtonLabel.SetText(Loc.Content("revenge.open", "復讐のツリー"));
        RefreshTree();
    }

    void OnGameState(GameStateType state)
    {
        // ランの終わりに、増えたにくしみを書き出す。
        if (state == GameStateType.Result && EndingRuntime.IsDirty)
            EndingRuntime.Flush();
        if (state != GameStateType.OutGame)
            CloseTree();
        Refresh();
    }

    GameStateType State => GameWatcher.Inst != null ? GameWatcher.Inst.currentGameState : GameStateType.Title;

    void Refresh()
    {
        if (hudCanvas == null) return;
        BindCamera(hudCanvas);
        var state = State;
        bool open = EndingRuntime.RevengeOpen && !EndingRuntime.RevengeCleared;
        treeButton.SetActive(open && state == GameStateType.OutGame);
        hateCounter.SetActive(open && EndingRuntime.InRevengeStage);
        RefreshHate();
        RefreshTree();
    }

    void RefreshHate()
    {
        string text = $"{Loc.Content("revenge.currency", "にくしみ")}  {EndingRuntime.Hate:N0}";
        if (hateLabel != null) hateLabel.SetText(text);
        if (treeHate != null) treeHate.SetText(text);
    }

    /// <summary>アウトゲームの Canvas と同じカメラに描く（オプションやポップアップの上に出ないように）。</summary>
    static void BindCamera(Canvas canvas)
    {
        if (canvas.worldCamera != null) return;
        var cam = Camera.main;
        int layerId = canvas.sortingLayerID;
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera != null && c.name.StartsWith("Canvas_OutGame"))
            {
                cam = c.worldCamera;
                canvas.planeDistance = c.planeDistance;
                layerId = c.sortingLayerID;
                SetLayer(canvas.transform, c.gameObject.layer);
                break;
            }
        }
        if (cam == null) return;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        // 並びは同じ Sorting Layer の中でしか比べないので、アウトゲームと同じ層に置く（描き方を変えたあとに入れる）。
        canvas.sortingLayerID = layerId;
    }

    static void SetLayer(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++)
            SetLayer(t.GetChild(i), layer);
    }

    #region -- 作る --
    static Canvas NewCanvas(string name, int order, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    void BuildHud()
    {
        hudCanvas = NewCanvas("EndingHudCanvas", HudOrder, transform);

        var button = EndingDialog.Button(hudCanvas.transform, Loc.Content("revenge.open", "復讐のツリー"), Vector2.zero, OpenTree, 300f);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(30f, 30f);
        button.GetComponent<Image>().color = new Color(0.35f, 0.08f, 0.08f, 0.95f);
        treeButton = button.gameObject;
        treeButtonLabel = button.GetComponentInChildren<TextMeshProUGUI>();

        var counter = new GameObject("hate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        counter.transform.SetParent(hudCanvas.transform, false);
        var crect = (RectTransform)counter.transform;
        // 左の資源の欄の下（場にかからないように）。
        crect.anchorMin = crect.anchorMax = new Vector2(0f, 1f);
        crect.pivot = new Vector2(0f, 1f);
        crect.anchoredPosition = new Vector2(24f, -300f);
        crect.sizeDelta = new Vector2(210f, 50f);
        var cimg = counter.GetComponent<Image>();
        cimg.color = new Color(0.12f, 0.02f, 0.02f, 0.7f);
        cimg.raycastTarget = false;
        hateLabel = EndingFlow.Label(counter.transform, "", 24f, TextAlignmentOptions.Center);
        hateLabel.color = new Color(1f, 0.75f, 0.72f, 1f);
        EndingFlow.Stretch(hateLabel.rectTransform);
        hateCounter = counter;
    }

    void BuildTree()
    {
        if (treeCanvas != null) return;
        treeCanvas = NewCanvas("RevengeTreeCanvas", TreeOrder, transform);

        var dim = VaccineEnding.FullScreen("dim", treeCanvas.transform);
        dim.color = new Color(0f, 0f, 0f, 0.82f);
        dim.raycastTarget = true;
        var dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(CloseTree);

        var panel = new GameObject("panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(treeCanvas.transform, false);
        var prect = (RectTransform)panel.transform;
        prect.sizeDelta = new Vector2(1240f, 1000f);
        var pimg = panel.GetComponent<Image>();
        pimg.color = new Color(0.07f, 0.04f, 0.04f, 0.98f);

        var title = EndingFlow.Label(panel.transform, Loc.Content("revenge.title", "復讐のツリー"), 44f, TextAlignmentOptions.Left);
        Place(title.rectTransform, new Vector2(40f, -24f), new Vector2(700f, 60f));
        title.color = new Color(1f, 0.6f, 0.55f, 1f);

        treeHate = EndingFlow.Label(panel.transform, "", 34f, TextAlignmentOptions.Right);
        Place(treeHate.rectTransform, new Vector2(560f, -28f), new Vector2(460f, 54f));

        var close = EndingDialog.Button(panel.transform, Loc.Content("revenge.close", "とじる"), Vector2.zero, CloseTree, 120f);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-20f, -22f);
        closeRect.sizeDelta = new Vector2(150f, 60f);

        const float top = -100f;
        const float rowHeight = 74f;
        for (int i = 0; i < EndingRuntime.Skills.Length; i++)
        {
            var row = new Row();
            var go = new GameObject("row" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(panel.transform, false);
            var rrect = (RectTransform)go.transform;
            Place(rrect, new Vector2(30f, top - i * rowHeight), new Vector2(1180f, rowHeight - 8f));
            row.back = go.GetComponent<Image>();
            row.back.raycastTarget = false;

            row.name = EndingFlow.Label(go.transform, "", 30f, TextAlignmentOptions.Left);
            Place(row.name.rectTransform, new Vector2(20f, 0f), new Vector2(380f, rowHeight - 8f));
            row.desc = EndingFlow.Label(go.transform, "", 24f, TextAlignmentOptions.Left);
            Place(row.desc.rectTransform, new Vector2(410f, 0f), new Vector2(460f, rowHeight - 8f));
            row.cost = EndingFlow.Label(go.transform, "", 26f, TextAlignmentOptions.Right);
            Place(row.cost.rectTransform, new Vector2(860f, 0f), new Vector2(130f, rowHeight - 8f));

            int index = i;
            row.button = EndingDialog.Button(go.transform, "", Vector2.zero, () => OnLearn(index), 160f);
            var brect = (RectTransform)row.button.transform;
            brect.anchorMin = brect.anchorMax = new Vector2(1f, 0.5f);
            brect.pivot = new Vector2(1f, 0.5f);
            brect.anchoredPosition = new Vector2(-10f, 0f);
            brect.sizeDelta = new Vector2(160f, rowHeight - 20f);
            row.buttonLabel = row.button.GetComponentInChildren<TextMeshProUGUI>();
            row.buttonLabel.fontSize = 28f;
            rows.Add(row);
        }
        BindCamera(treeCanvas);
        treeCanvas.gameObject.SetActive(false);
    }

    static void Place(RectTransform rect, Vector2 topLeft, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeft;
        rect.sizeDelta = size;
    }
    #endregion

    #region -- 裏のスキルツリー --
    void OpenTree()
    {
        if (State != GameStateType.OutGame || EndingFlow.Playing) return;
        if (GameWatcher.Inst != null && GameWatcher.Inst.IsChangingScreen) return;
        BuildTree();
        SoundManager.SE(SEType.UI_PopupOpen);
        treeCanvas.gameObject.SetActive(true);
        RefreshTree();
    }

    void CloseTree()
    {
        if (treeCanvas == null || !treeCanvas.gameObject.activeSelf) return;
        treeCanvas.gameObject.SetActive(false);
        SoundManager.SE(SEType.UI_Cancel);
    }

    void OnLearn(int index)
    {
        if (index != EndingRuntime.LearnedCount) return;
        if (!EndingRuntime.TryLearnNext())
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }
        SoundManager.SE(EndingRuntime.NextSkill == null ? SEType.UI_PurchaseMax : SEType.UI_Purchase);
        RefreshTree();
    }

    void RefreshTree()
    {
        RefreshHate();
        if (treeCanvas == null || !treeCanvas.gameObject.activeSelf) return;
        for (int i = 0; i < rows.Count; i++)
        {
            var skill = EndingRuntime.Skills[i];
            var row = rows[i];
            bool learned = EndingRuntime.IsLearned(i);
            bool next = i == EndingRuntime.LearnedCount;
            // まだ届かない段は、名前だけ見せて中身を伏せる（一本道の先に何があるかは、取るまで分からない）。
            bool hidden = i > EndingRuntime.LearnedCount;
            bool vaccine = skill.stat == RevengeStat.VaccineHurt || skill.stat == RevengeStat.VaccineMortal;

            row.back.color = learned ? new Color(0.28f, 0.06f, 0.06f, 1f)
                : next ? new Color(0.18f, 0.1f, 0.1f, 1f)
                : new Color(0.1f, 0.08f, 0.08f, 1f);
            row.name.SetText(skill.Name);
            row.name.color = vaccine ? new Color(0.65f, 1f, 0.7f, 1f) : (hidden ? new Color(1f, 1f, 1f, 0.45f) : Color.white);
            row.desc.SetText(hidden ? "" : skill.Desc);
            row.desc.color = new Color(1f, 1f, 1f, 0.75f);
            row.cost.SetText(learned ? "" : $"{skill.cost:N0}");
            row.cost.color = next && EndingRuntime.Hate < skill.cost ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;

            row.button.gameObject.SetActive(next);
            row.button.interactable = EndingRuntime.CanLearnNext();
            row.buttonLabel.SetText(Loc.Content("revenge.learn", "取る"));
            if (learned)
            {
                row.cost.SetText(Loc.Content("revenge.learned", "取った"));
                row.cost.color = new Color(1f, 0.6f, 0.55f, 1f);
            }
        }
    }
    #endregion
}
