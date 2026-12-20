using DG.Tweening;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// バッドの道（思い出したあと）でだけ出す UI。実行時に作る（LevelDesign/TrueStory.md の 11 章）。
/// - アウトゲーム：裏のスキルツリーを開くボタン（左下）。
/// - 裏のスキルツリー：普通のスキルツリーと同じく、根（ワクチン①）から 3 方向へ広がる。前提を取ると、線が伸びて次のノードが出てくる。新しい資源（にくしみ）で取る。
///   ノードと説明の箱は、普通のスキルツリーのもの（シーンにある UI_SkillTreeUnit の main と pf_ui_skillTreeDetail）を写して使う。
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
    readonly System.Collections.Generic.List<Node> nodes = new();
    // lines[i] は、ノード i と前提のノードをつなぐ線（根には無いので null）。
    readonly System.Collections.Generic.List<Image> lines = new();
    bool[] shown;
    Detail detail;
    int hoverIndex = -1;

    /// <summary>ノード 1 つ。見た目は普通のスキルツリーのノード（main）を写したもの。</summary>
    class Node
    {
        public RectTransform rect;
        public HButton button;
        public Image icon;
        public GameObject complete;
        public Image completeFrame;
        public GameObject locked;
        public GameObject ready;
    }

    /// <summary>説明の箱。普通のスキルツリーの pf_ui_skillTreeDetail を写したもの。</summary>
    class Detail
    {
        public RectTransform rect;
        public TextMeshProUGUI title;
        public TextMeshProUGUI desc;
        public TextMeshProUGUI level;
        public Image levelBack;
        public GameObject complete;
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
        // ふつうの資源の欄と同じく、アイコン（EndingArt.Hate）と数だけを出す。アイコンが無いときは名前を添える。
        string text = EndingArt.Hate != null
            ? $"{EndingRuntime.Hate:N0}"
            : $"{Loc.Content("revenge.currency", "にくしみ")}  {EndingRuntime.Hate:N0}";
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
        hateLabel = EndingFlow.Label(counter.transform, "", 26f, TextAlignmentOptions.Center);
        hateLabel.color = new Color(1f, 0.75f, 0.72f, 1f);
        EndingFlow.Stretch(hateLabel.rectTransform);
        if (EndingArt.Hate != null)
        {
            // 左にアイコン、残りに数。
            var icon = HateIcon(counter.transform, 40f);
            var irect = icon.rectTransform;
            irect.anchorMin = irect.anchorMax = new Vector2(0f, 0.5f);
            irect.pivot = new Vector2(0f, 0.5f);
            irect.anchoredPosition = new Vector2(10f, 0f);
            hateLabel.rectTransform.offsetMin = new Vector2(56f, 0f);
            hateLabel.alignment = TextAlignmentOptions.Left;
        }
        hateCounter = counter;
    }

    // ---- 裏のスキルツリーの並び ----
    // マス目の位置は EndingRuntime.Skills の x・y。普通のツリーと同じく、1 マスの間にノードと線が入る。
    const float NodeSize = 120f;
    const float NodeStep = 180f;
    // 並び全体（x -3〜3、y -1〜3）が、上の見出しと重ならないように少し下げる。
    static readonly Vector2 FieldOffset = new Vector2(0f, -190f);
    // 取ったノードの枠と、取ったものどうしの線の色。普通のツリーの金色の代わりに、くすんだ赤にする。
    static readonly Color LearnedColor = new Color(0.86f, 0.2f, 0.18f, 1f);
    static readonly Color LineOff = Color.gray;
    // 効果の種類ごとに、普通のスキルツリーのアイコンを借りる（SkillBase の baseSkillIndex）。
    static int IconSkill(RevengeSkill skill, int index)
    {
        switch (skill.stat)
        {
            case RevengeStat.VaccineHurt:
            case RevengeStat.VaccineMortal: return 9006;
            case RevengeStat.Damage: return index % 2 == 0 ? 1006 : 1005;
            case RevengeStat.BallCount: return 1100;
            case RevengeStat.Gain: return 3001;
            case RevengeStat.Crit: return 1010;
            case RevengeStat.Speed: return 1030;
            case RevengeStat.BossDamage: return 1040;
        }
        return 1001;
    }

    /// <summary>にくしみのアイコン（ドット絵なので、ぼかさずに出す）。</summary>
    static Image HateIcon(Transform parent, float size)
    {
        var go = new GameObject("icon_hate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = EndingArt.Hate;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    static Vector2 NodePosition(int index)
    {
        var skill = EndingRuntime.Skills[index];
        return new Vector2(skill.x, skill.y) * NodeStep + FieldOffset;
    }

    void BuildTree()
    {
        if (treeCanvas != null) return;
        treeCanvas = NewCanvas("RevengeTreeCanvas", TreeOrder, transform);

        // 普通のスキルツリーの背景の代わりに、赤黒い幕で画面を覆う（後ろのツリーを押せないように）。
        var dim = VaccineEnding.FullScreen("dim", treeCanvas.transform);
        dim.color = new Color(0.06f, 0.02f, 0.025f, 1f);
        dim.raycastTarget = true;

        var title = EndingFlow.Label(treeCanvas.transform, Loc.Content("revenge.title", "復讐のツリー"), 48f, TextAlignmentOptions.Left);
        PlaceTop(title.rectTransform, new Vector2(60f, -40f), new Vector2(700f, 70f), new Vector2(0f, 1f));
        title.color = new Color(1f, 0.6f, 0.55f, 1f);

        // 上のまん中に、にくしみのアイコンと数を並べる（数の長さが変わっても、並びごとまん中にそろえる）。
        var row = new GameObject("hateRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        row.transform.SetParent(treeCanvas.transform, false);
        PlaceTop((RectTransform)row.transform, new Vector2(0f, -44f), new Vector2(600f, 64f), new Vector2(0.5f, 1f));
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 14f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        row.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (EndingArt.Hate != null)
        {
            var icon = HateIcon(row.transform, 56f);
            var element = icon.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = element.preferredHeight = 56f;
        }
        treeHate = EndingFlow.Label(row.transform, "", 38f, TextAlignmentOptions.Center);
        treeHate.textWrappingMode = TextWrappingModes.NoWrap;

        var close = EndingDialog.Button(treeCanvas.transform, Loc.Content("revenge.close", "とじる"), Vector2.zero, CloseTree, 180f);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-40f, -36f);
        closeRect.sizeDelta = new Vector2(180f, 70f);

        var field = new GameObject("field", typeof(RectTransform));
        field.transform.SetParent(treeCanvas.transform, false);
        var lineRoot = new GameObject("lines", typeof(RectTransform));
        lineRoot.transform.SetParent(field.transform, false);
        var nodeRoot = new GameObject("nodes", typeof(RectTransform));
        nodeRoot.transform.SetParent(field.transform, false);

        var nodeSource = FindNodeSource();
        int count = EndingRuntime.Skills.Length;
        shown = new bool[count];
        for (int i = 0; i < count; i++)
        {
            var pos = NodePosition(i);
            int parent = EndingRuntime.ParentIndex(i);
            lines.Add(parent >= 0 ? MakeLine(lineRoot.transform, NodePosition(parent), pos) : null);
            nodes.Add(MakeNode(nodeRoot.transform, nodeSource, i, pos));
        }

        detail = MakeDetail(treeCanvas.transform);

        BindCamera(treeCanvas);
        treeCanvas.gameObject.SetActive(false);
    }

    /// <summary>写す元：普通のスキルツリーのノードの見た目（main）。</summary>
    static Transform FindNodeSource()
    {
        var manager = UI_OutGameManager.Inst != null ? UI_OutGameManager.Inst.UI_SkillTreeManager : null;
        if (manager == null || manager.skillTreeUnits == null) return null;
        foreach (var unit in manager.skillTreeUnits)
        {
            if (unit == null) continue;
            var main = unit.transform.Find("main");
            if (main != null && main.GetComponent<HButton>() != null) return main;
        }
        return null;
    }

    Node MakeNode(Transform parent, Transform source, int index, Vector2 pos)
    {
        var node = new Node();
        var go = new GameObject("node" + index, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        node.rect = (RectTransform)go.transform;
        node.rect.sizeDelta = new Vector2(NodeSize, NodeSize);
        node.rect.anchoredPosition = pos;

        Transform main;
        if (source != null)
        {
            main = Instantiate(source, go.transform, false);
            main.name = "main";
            // 普通のツリーが実行時に足した光（買えるときの輪）は持ってこない。
            for (int c = main.childCount - 1; c >= 0; c--)
            {
                var child = main.GetChild(c);
                if (child.name.StartsWith("Afford")) Destroy(child.gameObject);
            }
            var mrect = (RectTransform)main;
            mrect.anchorMin = Vector2.zero;
            mrect.anchorMax = Vector2.one;
            mrect.offsetMin = mrect.offsetMax = Vector2.zero;
            mrect.localScale = Vector3.one;
        }
        else
        {
            // 写す元が見つからないとき（ふつうは起きない）：灰色の四角だけで作る。
            var fallback = new GameObject("main", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HButton));
            fallback.transform.SetParent(go.transform, false);
            EndingFlow.Stretch((RectTransform)fallback.transform);
            fallback.GetComponent<Image>().color = new Color(0.77f, 0.77f, 0.77f, 1f);
            var iconGo = new GameObject("icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(fallback.transform, false);
            var irect = (RectTransform)iconGo.transform;
            EndingFlow.Stretch(irect);
            irect.offsetMin = new Vector2(10f, 10f);
            irect.offsetMax = new Vector2(-10f, -10f);
            main = fallback.transform;
        }

        node.button = main.GetComponent<HButton>();
        var icon = main.Find("icon");
        node.icon = icon != null ? icon.GetComponent<Image>() : null;
        var complete = main.Find("obj_complete");
        node.complete = complete != null ? complete.gameObject : null;
        node.completeFrame = complete != null ? complete.GetComponent<Image>() : null;
        if (node.completeFrame != null) node.completeFrame.color = LearnedColor;
        var locked = main.Find("obj_locked");
        node.locked = locked != null ? locked.gameObject : null;
        var ready = main.Find("obj_enhanceReady");
        node.ready = ready != null ? ready.gameObject : null;
        var selected = main.Find("obj_selected");
        if (selected != null) selected.gameObject.SetActive(false);

        if (node.icon != null)
        {
            var skill = EndingRuntime.Skills[index];
            // 復讐のツリー用の絵（EndingArt）。無いときは、普通のスキルツリーのアイコンを借りる。
            var art = EndingArt.Skill(skill.id);
            if (art == null)
            {
                var table = SOLoader.SkillTreeData;
                var bas = table != null ? table.GetSkillTreeBaseData(IconSkill(skill, index)) : null;
                art = bas != null ? bas.icon : null;
            }
            node.icon.sprite = art;
            node.icon.enabled = node.icon.sprite != null;
        }

        if (node.button != null)
        {
            int i = index;
            node.button.onClick.RemoveAllListeners();
            node.button.onClick.AddListener(() => OnLearn(i));
            node.button.onMouseOver += over => OnHover(i, over);
        }
        return node;
    }

    static Image MakeLine(Transform parent, Vector2 a, Vector2 b)
    {
        var go = new GameObject("line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        var dir = b - a;
        rect.sizeDelta = new Vector2(dir.magnitude, 8f);
        rect.anchoredPosition = (a + b) * 0.5f;
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        var image = go.GetComponent<Image>();
        image.color = LineOff;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>説明の箱。普通のスキルツリーの箱を写し、要らない欄（数値・資源）を消して使う。</summary>
    static Detail MakeDetail(Transform parent)
    {
        UI_SkillTreeDetail source = null;
        var manager = UI_OutGameManager.Inst != null ? UI_OutGameManager.Inst.UI_SkillTreeManager : null;
        if (manager != null)
            source = manager.GetComponentInChildren<UI_SkillTreeDetail>(true);

        var d = new Detail();
        GameObject go;
        if (source != null)
        {
            go = Instantiate(source.gameObject, parent, false);
            go.name = "detail";
            // 中身は自分で入れるので、元の処理と動きは外す（残すと、普通のツリーのノードを探しに行く）。
            Destroy(go.GetComponent<UI_SkillTreeDetail>());
            var animator = go.GetComponent<Animator>();
            if (animator != null) Destroy(animator);
            var main = go.transform.Find("main");
            d.title = Find<TextMeshProUGUI>(main, "header/tmp_title");
            d.desc = Find<TextMeshProUGUI>(main, "tmp_description");
            d.level = Find<TextMeshProUGUI>(main, "obj_level/tmp_level");
            d.levelBack = Find<Image>(main, "obj_level/Image");
            var complete = main != null ? main.Find("base/obj_complete") : null;
            d.complete = complete != null ? complete.gameObject : null;
            var completeImage = complete != null ? complete.GetComponent<Image>() : null;
            if (completeImage != null) completeImage.color = LearnedColor;
            // 「Lv.MAX」用の細い欄に「にくしみ 100」を入れるので、広げて折り返さないようにする。
            var levelRect = main != null ? main.Find("obj_level") as RectTransform : null;
            if (levelRect != null) levelRect.sizeDelta = new Vector2(340f, levelRect.sizeDelta.y);
            if (d.level != null) d.level.textWrappingMode = TextWrappingModes.NoWrap;
            foreach (var name in new[] { "param", "obj_cost" })
            {
                var t = main != null ? main.Find(name) : null;
                if (t != null) t.gameObject.SetActive(false);
            }
        }
        else
        {
            go = new GameObject("detail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(750f, 260f);
            go.GetComponent<Image>().color = new Color(0.53f, 0.53f, 0.53f, 1f);
            d.title = EndingFlow.Label(go.transform, "", 46f, TextAlignmentOptions.Top);
            EndingFlow.Stretch(d.title.rectTransform);
            d.desc = EndingFlow.Label(go.transform, "", 30f, TextAlignmentOptions.Center);
            EndingFlow.Stretch(d.desc.rectTransform);
            d.level = EndingFlow.Label(go.transform, "", 34f, TextAlignmentOptions.Bottom);
            EndingFlow.Stretch(d.level.rectTransform);
        }
        d.rect = (RectTransform)go.transform;
        d.rect.anchorMin = d.rect.anchorMax = new Vector2(0.5f, 0.5f);
        d.rect.localScale = Vector3.one;
        foreach (var g in go.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = false;
        go.SetActive(false);
        return d;
    }

    static T Find<T>(Transform root, string path) where T : Component
    {
        var t = root != null ? root.Find(path) : null;
        return t != null ? t.GetComponent<T>() : null;
    }

    static void PlaceTop(RectTransform rect, Vector2 pos, Vector2 size, Vector2 anchor)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = pos;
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
        RefreshTree(false);
    }

    void CloseTree()
    {
        if (treeCanvas == null || !treeCanvas.gameObject.activeSelf) return;
        hoverIndex = -1;
        RefreshDetail();
        treeCanvas.gameObject.SetActive(false);
        SoundManager.SE(SEType.UI_Cancel);
    }

    void OnLearn(int index)
    {
        if (!EndingRuntime.TryLearn(index))
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }
        SoundManager.SE(EndingRuntime.LearnedMask == EndingRuntime.AllMask ? SEType.UI_PurchaseMax : SEType.UI_Purchase);
        RefreshTree();
        // 普通のツリーと同じく、取ったノードを弾ませ、前提のノードからの線を色づける。
        var node = nodes[index];
        node.rect.DOKill();
        node.rect.localScale = Vector3.one;
        node.rect.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 0.6f).SetUpdate(true);
        var line = lines[index];
        if (line != null)
        {
            line.DOKill();
            line.color = LineOff;
            line.DOColor(LearnedColor, 0.35f).SetUpdate(true);
        }
    }

    void OnHover(int index, bool over)
    {
        if (over) hoverIndex = index;
        else if (hoverIndex == index) hoverIndex = -1;
        RefreshDetail();
    }

    void RefreshTree() => RefreshTree(true);

    /// <param name="animate">新しく出てきたノードを、普通のツリーと同じく線から順に出す（開いたときは出さない）。</param>
    void RefreshTree(bool animate)
    {
        RefreshHate();
        if (treeCanvas == null || !treeCanvas.gameObject.activeSelf) return;
        const float revealDelay = 0.15f;
        const float revealStep = 0.08f;
        float delay = revealDelay;
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            bool learned = EndingRuntime.IsLearned(i);
            // 出ていないノード（前提を取っていない）は、普通のツリーと同じく見せない。
            bool visible = EndingRuntime.IsVisible(i);
            node.rect.gameObject.SetActive(visible);
            if (node.icon != null) node.icon.gameObject.SetActive(true);
            if (node.locked != null) node.locked.SetActive(false);
            if (node.complete != null) node.complete.SetActive(learned);
            if (node.ready != null) node.ready.SetActive(EndingRuntime.CanLearn(i));
            if (node.button != null) node.button.Set_Interactable(visible);

            var line = lines[i];
            if (line != null)
            {
                line.gameObject.SetActive(visible);
                if (!DOTween.IsTweening(line)) line.color = learned ? LearnedColor : LineOff;
            }

            if (animate && visible && !shown[i])
            {
                // 線が伸びてから、ノードが弾んで出てくる。
                if (line != null)
                {
                    var lt = line.rectTransform;
                    lt.DOKill();
                    lt.localScale = new Vector3(0f, 1f, 1f);
                    lt.DOScaleX(1f, 0.3f).SetDelay(delay).SetEase(Ease.OutCubic).SetUpdate(true);
                }
                node.rect.DOKill();
                node.rect.localScale = Vector3.zero;
                node.rect.DOScale(1f, 0.3f).SetDelay(delay + 0.2f).SetEase(Ease.OutBack).SetUpdate(true)
                    .OnStart(() => SoundManager.SE(SEType.UI_SkillReveal));
                delay += revealStep;
            }
            else if (!animate)
            {
                node.rect.DOKill();
                node.rect.localScale = Vector3.one;
                if (line != null) { line.rectTransform.DOKill(); line.rectTransform.localScale = Vector3.one; }
            }
            shown[i] = visible;
        }
        RefreshDetail();
    }

    /// <summary>乗せているノードの説明を、普通のツリーと同じく、ノードの上（入らなければ下）に出す。</summary>
    void RefreshDetail()
    {
        if (detail == null) return;
        bool show = treeCanvas != null && treeCanvas.gameObject.activeSelf && hoverIndex >= 0 && hoverIndex < nodes.Count
            && EndingRuntime.IsVisible(hoverIndex);
        detail.rect.gameObject.SetActive(show);
        if (!show) return;

        var skill = EndingRuntime.Skills[hoverIndex];
        bool learned = EndingRuntime.IsLearned(hoverIndex);
        bool vaccine = skill.stat == RevengeStat.VaccineHurt || skill.stat == RevengeStat.VaccineMortal;
        // 写した元の箱は、文を入れるときにフォントを替えている。こちらも今の言語のフォントにする。
        Loc.UseFont(detail.title);
        Loc.UseFont(detail.desc);
        Loc.UseFont(detail.level);
        if (detail.title != null)
        {
            detail.title.SetText(skill.Name);
            detail.title.color = vaccine ? new Color(0.65f, 1f, 0.7f, 1f) : Color.white;
        }
        if (detail.desc != null) detail.desc.SetText(skill.Desc);
        if (detail.complete != null) detail.complete.SetActive(learned);
        if (detail.level != null)
        {
            bool shortOf = !learned && EndingRuntime.Hate < skill.cost;
            detail.level.SetText(learned
                ? Loc.Content("revenge.learned", "取った")
                : $"{Loc.Content("revenge.currency", "にくしみ")}  {skill.cost:N0}");
            detail.level.color = shortOf ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
        }
        if (detail.levelBack != null)
            detail.levelBack.color = learned ? new Color(0.45f, 0.12f, 0.11f, 1f) : new Color(0.24f, 0.2f, 0.2f, 1f);

        // 大きさが決まってから置く（文の長さで高さが変わる）。中身（main）は箱の上の端から下へ伸びるので、箱の上の端をそろえる。
        LayoutRebuilder.ForceRebuildLayoutImmediate(detail.rect);
        var main = detail.rect.Find("main") as RectTransform;
        var node = nodes[hoverIndex].rect.anchoredPosition;
        float width = main != null ? main.rect.width : detail.rect.rect.width;
        float height = main != null ? main.rect.height : detail.rect.rect.height;
        float maxX = Mathf.Max(0f, 960f - width * 0.5f - 24f);
        // 中身（main）は箱の上の端から下へ伸びるので、箱の上の端で置く。
        float topOffset = detail.rect.rect.height * (1f - detail.rect.pivot.y);
        const float gap = 14f;
        const float screenTop = 540f - 120f;  // 見出しの下まで
        float aboveTop = node.y + NodeSize * 0.5f + gap + height;
        float top = aboveTop <= screenTop ? aboveTop : node.y - NodeSize * 0.5f - gap;
        detail.rect.anchoredPosition = new Vector2(Mathf.Clamp(node.x, -maxX, maxX), top - topOffset);
        detail.rect.SetAsLastSibling();
    }
    #endregion
}
