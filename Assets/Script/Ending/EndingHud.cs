using DG.Tweening;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// バッドの道（思い出したあと）でだけ出す UI（LevelDesign/TrueStory.md の 11 章）。
/// - アウトゲーム：裏のスキルツリーを開くボタン（左下）。プレハブ Resources/Revenge/pf_ui_revengeTreeButton（UI_RevengeTreeButton）。
/// - 裏のスキルツリー：プレハブ Resources/Revenge/pf_ui_revengeTree（部品は UI_RevengeTreeView）。普通のスキルツリーと同じく、根（ワクチン①）から 3 方向へ広がる。
///   前提を取ると、線が伸びて次のノードが出てくる。新しい資源（にくしみ）で取る。ノードと線は、プレハブの中のひな形から実行時に並べる。
/// - インゲーム（段 14）：にくしみの数。プレハブ Resources/Revenge/pf_ui_hateCounter（UI_HateCounter）。段 14 では、ふつうの資源の欄の代わりにこれだけを出す。
/// - インゲーム（バッドエンドのあとの空のアジト）：「だれもいない。」の一文。しばらくすると自動でアウトゲームへもどる。
/// ランが終わったら、増えたにくしみを書き出す（1 体ごとには書かない）。
/// </summary>
public class EndingHud : MonoBehaviour
{
    const string HateCounterPath = "Revenge/pf_ui_hateCounter";
    const string TreePath = "Revenge/pf_ui_revengeTree";
    const string TreeButtonPath = "Revenge/pf_ui_revengeTreeButton";
    // Canvas_OutGame（50）より上、Canvas_Title（125）とオプション（1000）より下。
    const int HudOrder = 60;
    const int TreeOrder = 70;

    // 空のアジト：文を出し始める時間、浮かび上がる長さ、もどる時間（幕が開いてからの秒数）。
    const float EmptyTextAt = 2f;
    const float EmptyTextFade = 1f;
    const float EmptyLeaveAt = 8f;

    static EndingHud inst;

    Canvas hudCanvas;
    GameObject treeButton;
    TextMeshProUGUI treeButtonLabel;
    GameObject hateCounter;
    TextMeshProUGUI hateLabel;
    TextMeshProUGUI emptyLabel;
    float emptyTime;

    Canvas treeCanvas;
    UI_RevengeTreeView view;
    readonly System.Collections.Generic.List<Node> nodes = new();
    // lines[i] は、ノード i と前提のノードをつなぐ線（根には無いので null）。
    readonly System.Collections.Generic.List<Image> lines = new();
    bool[] shown;
    int hoverIndex = -1;

    /// <summary>ノード 1 つ。プレハブのひな形（普通のスキルツリーのノードを写したもの）から作る。</summary>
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

    /// <summary>復讐のツリーを開いているか。開いている間は、後ろの普通のスキルツリーをホイールやドラッグで動かさない。</summary>
    public static bool TreeOpen => inst != null && inst.treeCanvas != null && inst.treeCanvas.gameObject.activeInHierarchy;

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
        RefreshTreeTexts();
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

    void Update()
    {
        if (emptyLabel == null) return;
        if (State != GameStateType.InGame || !EndingRuntime.InEmptyRevengeStage)
        {
            // もどるときは、幕で隠れてから文を消す（状態は幕が閉じたあとに変わる）。
            emptyTime = 0f;
            if (emptyLabel.gameObject.activeSelf) emptyLabel.gameObject.SetActive(false);
            return;
        }
        if (BlockSession.CurtainHolds) return;

        emptyTime += Time.deltaTime;
        if (emptyTime < EmptyTextAt) return;
        if (!emptyLabel.gameObject.activeSelf)
        {
            Loc.UseFont(emptyLabel);
            emptyLabel.gameObject.SetActive(true);
        }
        emptyLabel.SetText(Loc.Content("revenge.empty", "だれもいない。"));
        emptyLabel.alpha = Mathf.Clamp01((emptyTime - EmptyTextAt) / EmptyTextFade);
        if (emptyTime >= EmptyLeaveAt && GameWatcher.Inst != null)
            GameWatcher.Inst.ChangeScreen(GameStateType.InGame_End);
    }

    GameStateType State => GameWatcher.Inst != null ? GameWatcher.Inst.currentGameState : GameStateType.Title;

    void Refresh()
    {
        if (hudCanvas == null) return;
        BindCamera(hudCanvas);
        var state = State;
        bool open = EndingRuntime.RevengeOpen && !EndingRuntime.RevengeCleared;
        if (treeButton != null) treeButton.SetActive(open && state == GameStateType.OutGame);
        if (hateCounter != null) hateCounter.SetActive(open && EndingRuntime.InRevengeStage);
        RefreshHate();
        RefreshTree();
    }

    void RefreshHate()
    {
        // ふつうの資源の欄と同じく、アイコン（プレハブの中）と数だけを出す。
        string text = $"{EndingRuntime.Hate:N0}";
        if (hateLabel != null) hateLabel.SetText(text);
        if (view != null && view.hate != null) view.hate.SetText(text);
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

        // 復讐のツリーを開くボタン（左下）。位置と見た目はプレハブで決める。
        var buttonPrefab = Resources.Load<GameObject>(TreeButtonPath);
        if (buttonPrefab != null)
        {
            var go = Instantiate(buttonPrefab, hudCanvas.transform, false);
            go.name = "button";
            var buttonView = go.GetComponent<UI_RevengeTreeButton>();
            var button = buttonView != null && buttonView.button != null ? buttonView.button : go.GetComponent<Button>();
            if (button != null) button.onClick.AddListener(OpenTree);
            treeButton = go;
            treeButtonLabel = buttonView != null && buttonView.label != null ? buttonView.label : go.GetComponentInChildren<TextMeshProUGUI>(true);
            if (treeButtonLabel != null) treeButtonLabel.SetText(Loc.Content("revenge.open", "復讐のツリー"));
            go.SetActive(false);
        }
        else
            Debug.LogWarning($"{TreeButtonPath} が見つからないため、復讐のツリーのボタンを出せません。");

        // 空のアジトの一文。照準や発射のじゃまをしないよう、クリックは受けない。
        var empty = new GameObject("empty", typeof(RectTransform), typeof(TextMeshProUGUI));
        empty.transform.SetParent(hudCanvas.transform, false);
        var emptyRect = (RectTransform)empty.transform;
        emptyRect.anchoredPosition = new Vector2(0f, 120f);
        emptyRect.sizeDelta = new Vector2(1000f, 100f);
        emptyLabel = empty.GetComponent<TextMeshProUGUI>();
        emptyLabel.fontSize = 36f;
        emptyLabel.alignment = TextAlignmentOptions.Center;
        emptyLabel.color = new Color(1f, 1f, 1f, 0f);
        emptyLabel.raycastTarget = false;
        empty.SetActive(false);

        // 段 14 のにくしみの数。位置と見た目はプレハブで決める。
        var counterPrefab = Resources.Load<GameObject>(HateCounterPath);
        if (counterPrefab == null)
        {
            Debug.LogWarning($"{HateCounterPath} が見つからないため、段 14 のにくしみの数を出せません。");
            return;
        }
        var counter = Instantiate(counterPrefab, hudCanvas.transform, false);
        counter.name = "hate";
        var counterView = counter.GetComponent<UI_HateCounter>();
        hateLabel = counterView != null ? counterView.label : counter.GetComponentInChildren<TextMeshProUGUI>(true);
        counter.SetActive(false);
        hateCounter = counter;
    }

    // ---- 裏のスキルツリーの並び ----
    // マス目の位置は EndingRuntime.Skills の x・y。普通のツリーと同じく、1 マスの間にノードと線が入る。間隔とずれはプレハブ（UI_RevengeTreeView）で決める。
    const float NodeSize = 120f;
    // 効果の種類ごとに、普通のスキルツリーのアイコンを借りる（SkillBase の baseSkillIndex）。復讐のツリー用の絵が無いときだけ使う。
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

    Vector2 NodePosition(int index)
    {
        var skill = EndingRuntime.Skills[index];
        return new Vector2(skill.x, skill.y) * view.nodeStep + view.fieldOffset;
    }

    void BuildTree()
    {
        if (treeCanvas != null) return;
        var prefab = Resources.Load<GameObject>(TreePath);
        if (prefab == null)
        {
            Debug.LogWarning($"{TreePath} が見つからないため、復讐のツリーを開けません。");
            return;
        }
        var go = Instantiate(prefab, transform, false);
        go.name = "RevengeTreeCanvas";
        treeCanvas = go.GetComponent<Canvas>();
        view = go.GetComponent<UI_RevengeTreeView>();
        treeCanvas.sortingOrder = TreeOrder;
        if (view.closeButton != null) view.closeButton.onClick.AddListener(CloseTree);
        if (view.nodeTemplate != null) view.nodeTemplate.gameObject.SetActive(false);
        if (view.lineTemplate != null) view.lineTemplate.gameObject.SetActive(false);
        if (view.detail != null) view.detail.gameObject.SetActive(false);
        RefreshTreeTexts();

        int count = EndingRuntime.Skills.Length;
        shown = new bool[count];
        for (int i = 0; i < count; i++)
        {
            var pos = NodePosition(i);
            int parent = EndingRuntime.ParentIndex(i);
            lines.Add(parent >= 0 ? MakeLine(NodePosition(parent), pos) : null);
            nodes.Add(MakeNode(i, pos));
        }

        BindCamera(treeCanvas);
        treeCanvas.gameObject.SetActive(false);
    }

    /// <summary>見出しととじるボタンの文字（言語が変わったときも入れ直す）。</summary>
    void RefreshTreeTexts()
    {
        if (view == null) return;
        if (view.title != null)
        {
            Loc.UseFont(view.title);
            view.title.SetText(Loc.Content("revenge.title", "復讐のツリー"));
        }
        if (view.closeLabel != null)
        {
            Loc.UseFont(view.closeLabel);
            view.closeLabel.SetText(Loc.Content("revenge.close", "とじる"));
        }
    }

    Node MakeNode(int index, Vector2 pos)
    {
        var node = new Node();
        var go = Instantiate(view.nodeTemplate.gameObject, view.nodeRoot, false);
        go.name = "node" + index;
        go.SetActive(true);
        node.rect = (RectTransform)go.transform;
        node.rect.anchoredPosition = pos;
        node.rect.localScale = Vector3.one;

        var main = go.transform.Find("main");
        node.button = main != null ? main.GetComponent<HButton>() : null;
        node.icon = Find<Image>(main, "icon");
        var complete = main != null ? main.Find("obj_complete") : null;
        node.complete = complete != null ? complete.gameObject : null;
        node.completeFrame = complete != null ? complete.GetComponent<Image>() : null;
        if (node.completeFrame != null) node.completeFrame.color = view.learnedColor;
        var locked = main != null ? main.Find("obj_locked") : null;
        node.locked = locked != null ? locked.gameObject : null;
        var ready = main != null ? main.Find("obj_enhanceReady") : null;
        node.ready = ready != null ? ready.gameObject : null;
        var selected = main != null ? main.Find("obj_selected") : null;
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

    Image MakeLine(Vector2 a, Vector2 b)
    {
        var image = Instantiate(view.lineTemplate, view.lineRoot, false);
        image.name = "line";
        image.gameObject.SetActive(true);
        var rect = image.rectTransform;
        var dir = b - a;
        rect.sizeDelta = new Vector2(dir.magnitude, rect.sizeDelta.y);
        rect.anchoredPosition = (a + b) * 0.5f;
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        image.color = view.lineOff;
        image.raycastTarget = false;
        return image;
    }

    static T Find<T>(Transform root, string path) where T : Component
    {
        var t = root != null ? root.Find(path) : null;
        return t != null ? t.GetComponent<T>() : null;
    }

    #endregion

    #region -- 裏のスキルツリー --
    void OpenTree()
    {
        if (State != GameStateType.OutGame || EndingFlow.Playing) return;
        if (GameWatcher.Inst != null && GameWatcher.Inst.IsChangingScreen) return;
        BuildTree();
        if (treeCanvas == null) return;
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
        SoundManager.SE(SEType.UI_RevengeLearnAll);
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
            line.color = view.lineOff;
            line.DOColor(view.learnedColor, 0.35f).SetUpdate(true);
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
                if (!DOTween.IsTweening(line)) line.color = learned ? view.learnedColor : view.lineOff;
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
                    .OnStart(() => SoundManager.SE(SEType.UI_RevengeReveal));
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
        if (view == null || view.detail == null) return;
        var detail = view.detail;
        bool show = treeCanvas != null && treeCanvas.gameObject.activeSelf && hoverIndex >= 0 && hoverIndex < nodes.Count
            && EndingRuntime.IsVisible(hoverIndex);
        // 有効になるたびに、出るときの動き（Animator）がはじめから再生される。
        detail.gameObject.SetActive(show);
        if (!show) return;

        var skill = EndingRuntime.Skills[hoverIndex];
        bool learned = EndingRuntime.IsLearned(hoverIndex);
        bool vaccine = skill.stat == RevengeStat.VaccineHurt || skill.stat == RevengeStat.VaccineMortal;
        bool shortOf = !learned && EndingRuntime.Hate < skill.cost;
        if (view.detailTitle != null)
        {
            Loc.UseFont(view.detailTitle);
            view.detailTitle.SetText(skill.Name);
            view.detailTitle.color = vaccine ? view.detailVaccineColor : view.detailTitleColor;
        }
        if (view.detailDesc != null)
        {
            Loc.UseFont(view.detailDesc);
            view.detailDesc.SetText(skill.Desc);
        }
        if (view.detailComplete != null) view.detailComplete.SetActive(learned);
        // 普通の箱と同じく、取る前は値段（にくしみのアイコンと数）を出し、取ったら「取った」の欄だけにする。
        if (view.detailCost != null) view.detailCost.SetActive(!learned);
        if (view.detailCostCount != null)
        {
            Loc.UseFont(view.detailCostCount);
            view.detailCostCount.SetText($"{skill.cost:N0}");
            view.detailCostCount.color = shortOf ? view.detailShortOfColor : view.detailTextColor;
        }
        if (view.detailLevel != null)
        {
            view.detailLevel.transform.parent.gameObject.SetActive(learned);
            Loc.UseFont(view.detailLevel);
            view.detailLevel.SetText(Loc.Content("revenge.learned", "取った"));
        }
        if (view.detailLevelBack != null) view.detailLevelBack.color = view.detailLearnedBack;

        // 大きさが決まってから置く（文の長さで高さが変わる）。中身（main）は箱の上の端から下へ伸びるので、箱の上の端をそろえる。
        LayoutRebuilder.ForceRebuildLayoutImmediate(detail);
        var main = detail.Find("main") as RectTransform;
        var node = nodes[hoverIndex].rect.anchoredPosition;
        float width = main != null ? main.rect.width : detail.rect.width;
        float height = main != null ? main.rect.height : detail.rect.height;
        float maxX = Mathf.Max(0f, 960f - width * 0.5f - 24f);
        float topOffset = detail.rect.height * (1f - detail.pivot.y);
        const float gap = 14f;
        const float screenTop = 540f - 120f;  // 見出しの下まで
        float aboveTop = node.y + NodeSize * 0.5f + gap + height;
        float top = aboveTop <= screenTop ? aboveTop : node.y - NodeSize * 0.5f - gap;
        detail.anchoredPosition = new Vector2(Mathf.Clamp(node.x, -maxX, maxX), top - topOffset);
        detail.SetAsLastSibling();
    }
    #endregion
}

