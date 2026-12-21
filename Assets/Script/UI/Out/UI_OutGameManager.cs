using DG.Tweening;
using UniRx;
using UnityEngine;
using UnityEngine.UI;


public enum OutGame_MenuType
{
    Loading,
    SkillTree,
    MileStone,
    Convert,
    Bestiary,
    Vaccine,
    Forgotten,
}

public class UI_OutGameManager : MonoBehaviour
{
    public static UI_OutGameManager Inst { get; private set; }

    Canvas canvas;
    GraphicRaycaster raycaster;

    private OutGame_MenuType currentState = OutGame_MenuType.Loading;

    [SerializeField] UI_OutGameTabBase[] ui_outGameTabs;
    [SerializeField] UI_ResourceCounter[] ui_resourceCounters;
    [Tooltip("リソースの説明（UI_ResourceTooltip）が出るときのアニメ。スキルの詳細と同じ animCont_UICommon")]
    [SerializeField] RuntimeAnimatorController resourceTooltipAnim;


    [Space(10)]
    [SerializeField] UI_SkillTreeManager ui_skillTreeManager;
    public UI_SkillTreeManager UI_SkillTreeManager => ui_skillTreeManager;

    [SerializeField] UI_MileStoneManager ui_mileStoneManager;
    public UI_MileStoneManager UI_MileStoneManager => ui_mileStoneManager;
    [Tooltip("マイルストーンタブの「！」の印。受け取れる段階が 1 つでもあるときに出す")]
    [SerializeField] GameObject obj_milestoneClaim;

    [SerializeField] UI_BestiaryManager ui_bestiaryManager;
    [Tooltip("図鑑タブの「NEW」の印。発見して、まだ開いていない項目があるときに出す")]
    [SerializeField] GameObject obj_bestiaryNew;

    [SerializeField] UI_VaccineManager ui_vaccineManager;

    [SerializeField] UI_ForgottenManager ui_forgottenManager;
    [Tooltip("わすれものタブの「NEW」の印。見つけて、まだ開いていない物があるときに出す")]
    [SerializeField] GameObject obj_forgottenNew;

    [SerializeField] UI_StageSelect ui_stageSelect;
    [SerializeField] UI_ConvertPanel convertPanel;



    void Awake()
    {
        Inst = this;
        canvas = GetComponent<Canvas>();
        raycaster = GetComponent<GraphicRaycaster>();
        GameEvent.GameState.SetGameState.Subscribe(OnGameState).AddTo(this);

        foreach (var ui_outGameTab in ui_outGameTabs)
        {
            ui_outGameTab.Start_OnceInit();
        }
        UI_ResourceTooltip.OpenAnimation = resourceTooltipAnim;
        foreach (var ui_resourceCounter in ui_resourceCounters)
        {
            ui_resourceCounter.AwakeCall_OutGame();
        }

        ui_skillTreeManager.Init_Once();
        if (ui_mileStoneManager != null)
            ui_mileStoneManager.Init_Once();
        if (ui_bestiaryManager != null)
            ui_bestiaryManager.Init_Once();
        BestiaryRuntime.Changed.Subscribe(_ => RefreshBestiaryNew()).AddTo(this);
        // 受け取ったとき（ClaimedTier）と、新しく段階に届いたときに出し直す。ダメージなどの記録は毎回来るので、見ない。
        MilestoneRuntime.ProgressChanged
            .Where(change => change.track == MilestoneTrack.ClaimedTier)
            .Subscribe(_ => RefreshMilestoneClaim()).AddTo(this);
        MilestoneRuntime.TierReached.Subscribe(_ => RefreshMilestoneClaim()).AddTo(this);
        if (ui_vaccineManager != null)
            ui_vaccineManager.Init_Once();
        if (ui_forgottenManager != null)
            ui_forgottenManager.Init_Once();
        ForgottenRuntime.Changed.Subscribe(_ => RefreshForgottenNew()).AddTo(this);
        convertPanel?.Setup();
        GameEvent.AchieveEvent.SkillTreeUnlock.Subscribe(_ =>
        {
            RefreshUnlockTabs();
        }).AddTo(this);
        RefreshUnlockTabs();

        Init(false);
    }

    void OnGameState(GameStateType state)
    {
        switch (state)
        {
            case GameStateType.OutGame:
                ToOutGame();
                break;
            default:
                Init(false);
                break;
        }
    }

    private void ToOutGame()
    {
        ui_stageSelect?.Close();
        currentState = OutGame_MenuType.Loading;
        ResourceCounterUpdateCheck();
        Init(true);
        if (ui_mileStoneManager != null)
            ui_mileStoneManager.RefreshUnits();

        RefreshUnlockTabs();
        RefreshBestiaryNew();
        RefreshForgottenNew();
        RefreshMilestoneClaim();
        // 買えるスキルを光らせるのは、アウトゲームに入ったときだけ。タブの切り替えでは光らせない。
        ui_skillTreeManager.RequestAffordFlash();
        ActiveTabChange(OutGame_MenuType.SkillTree);
    }

    /// <summary>受け取れるマイルストーンがあれば、タブに印を出す。インゲーム中は画面が出ていないので、アウトゲームに戻ったときにまとめて見る。</summary>
    void RefreshMilestoneClaim()
    {
        if (obj_milestoneClaim == null) return;
        if (canvas != null && !canvas.enabled) return;
        obj_milestoneClaim.SetActive(MilestoneRuntime.HasClaimable);
    }

    void RefreshBestiaryNew()
    {
        if (obj_bestiaryNew != null)
            obj_bestiaryNew.SetActive(BestiaryRuntime.HasUnseen);
    }


    /// <summary>わすれものタブの「NEW」。スキルを取って最後の物が見つかったときも出るよう、アウトゲームに入るたびにも見直す。</summary>
    void RefreshForgottenNew()
    {
        if (obj_forgottenNew != null)
            obj_forgottenNew.SetActive(ForgottenRuntime.HasUnseen);
    }


    void Init(bool show)
    {
        if (!show)
        {
            ui_stageSelect?.Close();
            convertPanel?.Show(false);
        }
        if (canvas != null) canvas.enabled = show;
        if (raycaster != null) raycaster.enabled = show;
    }

    /// <summary>スキルツリーの画面が出ているか。</summary>
    public bool IsSkillTreeShown => canvas != null && canvas.enabled && currentState == OutGame_MenuType.SkillTree;

    /// <summary>左の資源表示を、今のセーブの状態で出し直す（初めて手に入った資源を出すときなど）。</summary>
    public void RefreshResourceCounters()
    {
        ResourceCounterUpdateCheck();
    }

    private void ResourceCounterUpdateCheck()
    {
        foreach (var ui_resourceCounter in ui_resourceCounters)
        {
            ui_resourceCounter.CounterUpdateCheck();
        }
    }

    UI_OutGameTabBase FindTab(OutGame_MenuType menuType)
    {
        if (ui_outGameTabs == null) return null;
        for (int i = 0; i < ui_outGameTabs.Length; i++)
        {
            if (ui_outGameTabs[i] != null && ui_outGameTabs[i].MenuType == menuType)
                return ui_outGameTabs[i];
        }
        return null;
    }

    void RefreshUnlockTabs()
    {
        convertPanel?.RefreshUnlock();
        RefreshHeaderTab(OutGame_MenuType.MileStone, SkillTreeBonus.MilestoneUnlocked);
        RefreshHeaderTab(OutGame_MenuType.Convert, SkillTreeBonus.ConvertUnlocked);
        RefreshHeaderTab(OutGame_MenuType.Bestiary, SkillTreeBonus.BestiaryUnlocked);
        RefreshHeaderTab(OutGame_MenuType.Vaccine, VaccineRuntime.Unlocked);
        RefreshHeaderTab(OutGame_MenuType.Forgotten, ForgottenRuntime.Unlocked);
        RefreshForgottenNew();
    }

    void RefreshHeaderTab(OutGame_MenuType menuType, bool open)
    {
        var tab = FindTab(menuType);
        if (tab != null)
            tab.gameObject.SetActive(open);
        if (!open && currentState == menuType)
            ActiveTabChange(OutGame_MenuType.SkillTree);
    }

    public void ActiveTabChange(OutGame_MenuType menuType)
    {
        if (menuType == OutGame_MenuType.MileStone && !SkillTreeBonus.MilestoneUnlocked)
            menuType = OutGame_MenuType.SkillTree;
        if (menuType == OutGame_MenuType.Convert && !SkillTreeBonus.ConvertUnlocked)
            menuType = OutGame_MenuType.SkillTree;
        if (menuType == OutGame_MenuType.Bestiary && !SkillTreeBonus.BestiaryUnlocked)
            menuType = OutGame_MenuType.SkillTree;
        if (menuType == OutGame_MenuType.Vaccine && !VaccineRuntime.Unlocked)
            menuType = OutGame_MenuType.SkillTree;
        if (menuType == OutGame_MenuType.Forgotten && !ForgottenRuntime.Unlocked)
            menuType = OutGame_MenuType.SkillTree;
        if (currentState == menuType) return;
        currentState = menuType;
        foreach (var ui_outGameTab in ui_outGameTabs)
        {
            ui_outGameTab.Init(menuType);
        }

        ui_skillTreeManager.Init(menuType == OutGame_MenuType.SkillTree);
        ui_mileStoneManager.Init(menuType == OutGame_MenuType.MileStone);
        if (ui_bestiaryManager != null)
            ui_bestiaryManager.Init(menuType == OutGame_MenuType.Bestiary);
        if (ui_vaccineManager != null)
            ui_vaccineManager.Init(menuType == OutGame_MenuType.Vaccine);
        if (ui_forgottenManager != null)
            ui_forgottenManager.Init(menuType == OutGame_MenuType.Forgotten);
        if (convertPanel != null)
            convertPanel.Show(menuType == OutGame_MenuType.Convert);
        FadeInTab(TabRoot(menuType));
    }

    // タブを切り替えたとき、新しく出た画面をふわっと出す。画面切り替えの幕が覆っている間は、そのまま出す。
    // 画面そのものの透明度は変えない。変えると、重なった部品の下の明るい板が透けて、全体が白っぽく光って見える。
    // 代わりに、暗い色の幕をタブの上にかぶせ、その幕を消していく。
    // 幕を背景（back）の色にすると、パネルより明るいので、薄い白いベールがかかったように見えた。
    const float TabFadeTime = 0.18f;
    const float TabRise = 14f;
    static readonly Color TabCoverColor = new Color(0.05f, 0.055f, 0.07f, 1f);
    Image tabCover;

    /// <summary>タブにかぶせる幕。画面いっぱいに広げる。色は暗くする（TabCoverColor）。</summary>
    Image EnsureTabCover(Transform parent)
    {
        if (tabCover != null) return tabCover;
        if (parent == null) return null;
        var go = new GameObject("TabCover", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        tabCover = go.GetComponent<Image>();
        tabCover.raycastTarget = false;
        tabCover.color = TabCoverColor;
        go.SetActive(false);
        return tabCover;
    }

    GameObject TabRoot(OutGame_MenuType menuType)
    {
        switch (menuType)
        {
            case OutGame_MenuType.SkillTree: return ui_skillTreeManager != null ? ui_skillTreeManager.gameObject : null;
            case OutGame_MenuType.MileStone: return ui_mileStoneManager != null ? ui_mileStoneManager.gameObject : null;
            case OutGame_MenuType.Bestiary: return ui_bestiaryManager != null ? ui_bestiaryManager.gameObject : null;
            case OutGame_MenuType.Vaccine: return ui_vaccineManager != null ? ui_vaccineManager.gameObject : null;
            case OutGame_MenuType.Forgotten: return ui_forgottenManager != null ? ui_forgottenManager.gameObject : null;
            case OutGame_MenuType.Convert: return convertPanel != null ? convertPanel.gameObject : null;
        }
        return null;
    }

    void FadeInTab(GameObject root)
    {
        if (root == null || !root.activeInHierarchy) return;
        if (TransitionCurtain.Inst != null && TransitionCurtain.Inst.IsCovering) return;
        // 変換の画面は、見えない間も alpha 0 で置いてあるので、見えるときだけ動かす。
        var group = root.GetComponent<CanvasGroup>();
        if (group != null && group.alpha <= 0f) return;

        var cover = EnsureTabCover(root.transform.parent);
        if (cover != null)
        {
            cover.DOKill();
            // タブのすぐ上（ヘッダーより下）に置く。幕を動かすとタブの番号がずれることがあるので、2 回合わせる。
            cover.transform.SetSiblingIndex(root.transform.GetSiblingIndex() + 1);
            if (cover.transform.GetSiblingIndex() != root.transform.GetSiblingIndex() + 1)
                cover.transform.SetSiblingIndex(root.transform.GetSiblingIndex() + 1);
            cover.gameObject.SetActive(true);
            var c = cover.color;
            cover.color = new Color(c.r, c.g, c.b, 1f);
            cover.DOFade(0f, TabFadeTime).SetEase(Ease.OutQuad).SetUpdate(true)
                .OnComplete(() => cover.gameObject.SetActive(false));
        }

        // 少し下から持ち上げる。前の動きは最後まで進めてから止めるので、位置のずれは残らない。
        var rect = root.transform as RectTransform;
        if (rect == null) return;
        rect.DOKill(true);
        var to = rect.anchoredPosition;
        rect.anchoredPosition = to - new Vector2(0f, TabRise);
        rect.DOAnchorPos(to, TabFadeTime).SetEase(Ease.OutCubic).SetUpdate(true);
    }



    #region -- OnClick --
    public void OnClick_ToIngame()
    {
        // 初めて Start を押したときは、物語の始まりの文を出してから進む。
        if (StoryIntro.Playing) return;
        // 思い出したあとは町の段へは行けない（ボタンも UI_NormalStartButton が隠している）。
        if (EndingRuntime.Remembered) return;
        if (StoryIntro.ShouldPlay && StoryIntro.Play(OpenIngame)) return;
        OpenIngame();
    }

    void OpenIngame()
    {
        // 最初の段をクリアするまでは選ぶものがないので、ステージ選択を出さずに始める。
        if (ui_stageSelect != null)
        {
            if (!ui_stageSelect.TryStartOnlyStage())
                ui_stageSelect.Open();
        }
        else
            GameWatcher.Inst.ChangeScreen(GameStateType.InGame_Ready);
    }

    public void OnClick_ToTitle()
    {
        // タイトルへも、ほかの画面の切り替えと同じ幕を通す。
        GameWatcher.Inst.ChangeScreen(GameStateType.Title);
    }
    #endregion
}
