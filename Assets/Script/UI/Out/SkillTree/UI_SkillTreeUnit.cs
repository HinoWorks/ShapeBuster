using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using Cysharp.Threading.Tasks;
using DG.Tweening;


public class UI_SkillTreeUnit : MonoBehaviour
{
    public int skillIndex;
    public SkillTreeBase skillTree;
    public SkillTreeUnit skillTreeUnit;
    public int level { get; private set; } = 0;
    public bool isEnhanceReady { get; private set; } = false;
    public SkillTreeUnlockState unlockState;

    [Space(10)]
    [Header("前提")]
    [SerializeField] bool isRoot;
    [Tooltip("前提のスキルがある方向（isRoot 以外）。その方向に隣り合うスキルを、どちらか取れば開く")]
    [SerializeField] SkillTreeDirection prerequisiteDirectionA;
    [Tooltip("前提の方向の 2 つめ。使わないなら None")]
    [SerializeField] SkillTreeDirection prerequisiteDirectionB;
    [Tooltip("前提のスキルまでのマス数。ふつうは 1（すぐ隣）。間をあけてつなぐときに増やす")]
    [SerializeField, Min(1)] int prerequisiteSteps = 1;
    [Tooltip("前提のスキルのほかに要る開放条件。満たすまで、まだ取っていなければ隠れたまま")]
    [SerializeField] SkillTreeUnlockGate unlockGate;
    [Tooltip("上の方向から UI_SkillTreeManager が入れる（手では書かない）")]
    [SerializeField] int[] neighborSkillIndexes = Array.Empty<int>();
    public bool IsRoot => isRoot;
    public SkillTreeDirection PrerequisiteDirectionA => prerequisiteDirectionA;
    public SkillTreeDirection PrerequisiteDirectionB => prerequisiteDirectionB;
    public int PrerequisiteSteps => Mathf.Max(1, prerequisiteSteps);
    public SkillTreeUnlockGate UnlockGate => unlockGate;
    public int[] NeighborSkillIndexes => neighborSkillIndexes;


    [Space(10)]
    [Header("Connect")]
    [SerializeField] Image image_icon;
    [SerializeField] GameObject obj_lock;
    // [SerializeField] GameObject obj_enhanceReady;
    [SerializeField] GameObject obj_complete;
    [SerializeField] GameObject obj_upgradeable;
    [SerializeField] ParticleSystem eff_enhance;
    [SerializeField] HButton button;

    [Space(10)]
    [Header("DEBUG VIEW")]
    [SerializeField] GameObject obj_debug;
    [SerializeField] TextMeshProUGUI tmp_debug;
    [SerializeField] DEBUG_UI_ResourceUnit[] ui_debug_requiredResources;
    [SerializeField] Image image_debugCost; //Lv1 で払う資源のアイコン
    [SerializeField] TextMeshProUGUI tmp_debugCost; //Lv1 で払う量


    private UI_SkillTreeManager manager;
    private Action<bool, UI_SkillTreeUnit> onMouseOver;
    private Action<UI_SkillTreeUnit> onClick_Enhance;
    private Action<int, SkillTreeUnlockState, int> onUpdateNodeState;
    private int initVersion;



    void Awake()
    {
        if (obj_debug != null)
            obj_debug.SetActive(false);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying) return;
        ShowDebugIndex();
    }

    public void OnValidateCall(SkillTreeBase skillTreeBase, SkillTreeUnit unitData)
    {
        skillTree = skillTreeBase;
        skillTreeUnit = unitData;
        if (image_icon != null)
            image_icon.sprite = skillTree.icon;
        ShowDebugIndex();
        ShowDebugCost();

        if (ui_debug_requiredResources == null) return;
        var resourceTypes = (ResourceType[])Enum.GetValues(typeof(ResourceType));
        for (int i = 0; i < ui_debug_requiredResources.Length; i++)
        {
            if (ui_debug_requiredResources[i] == null) continue;
            int count = i < resourceTypes.Length ? skillTreeUnit.CostOf(resourceTypes[i]) : 0;
            ui_debug_requiredResources[i].SetResourceCount(count);
        }
    }

    void ShowDebugIndex()
    {
        if (obj_debug != null)
            obj_debug.SetActive(true);
        if (tmp_debug == null) return;

        string name = JapaneseSkillName();
        tmp_debug.SetText(string.IsNullOrEmpty(name) ? skillIndex.ToString() : skillIndex + "\n" + name);
    }

    /// <summary>Lv1 を取るのに要る資源と量を出す。資源はスキルごとに 1 つ（SkillCost シートの resource）。</summary>
    void ShowDebugCost()
    {
        var table = SOLoader.SkillTreeData;
        var cost = table != null ? table.GetSkillTreeUnitCost(skillIndex, 1) : null;
        var costs = cost != null ? cost.CopyPositiveCosts() : Array.Empty<ResourceCount>();
        bool has = costs.Length > 0;

        if (tmp_debugCost != null)
            tmp_debugCost.SetText(has ? costs[0].requiredCount.ToString("N0") : "-");
        if (image_debugCost != null)
        {
            var data = has && SOLoader.ResourceData != null ? SOLoader.ResourceData.GetResourceData(costs[0].resourceType) : null;
            if (data != null && data.icon != null)
                image_debugCost.sprite = data.icon;
            image_debugCost.enabled = has;
        }
    }

    string JapaneseSkillName()
    {
        string fromLocale = JapaneseLocale(Loc.SkillName(skillIndex));
        if (!string.IsNullOrEmpty(fromLocale)) return fromLocale;

        var table = SOLoader.SkillTreeData;
        var basis = table != null ? table.GetSkillTreeBaseData(skillIndex) : skillTree;
        if (basis == null) return "";
        if (!string.IsNullOrEmpty(basis.jpSkillName)) return basis.jpSkillName;
        return basis.skillName ?? "";
    }

    static string JapaneseLocale(string key)
    {
        var table = SOLoader.Locale;
        var entries = table != null ? table.entries : null;
        if (entries == null || string.IsNullOrEmpty(key)) return "";
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry != null && entry.key == key && !string.IsNullOrEmpty(entry.ja))
                return entry.ja;
        }
        return "";
    }
#endif



    public void AwakeCall(UI_SkillTreeManager skillTreeManager,
                            Action<bool, UI_SkillTreeUnit> mouseOver,
                            Action<UI_SkillTreeUnit> clickEnhance,
                            Action<int, SkillTreeUnlockState, int> updateNodeState)
    {
        manager = skillTreeManager;
        onMouseOver = mouseOver;
        onClick_Enhance = clickEnhance;
        onUpdateNodeState = updateNodeState;
        if (button != null)
        {
            button.onMouseOver += OnPointerEnter;
            // 強化できたかどうかで音を変える（UI_SkillTreeManager.OnClick_Enhance）ので、押した音は鳴らさない。
            button.ClickSE = SEType.None;
        }
        RebindClick();
        if (obj_debug != null)
            obj_debug.SetActive(false);
        if (eff_enhance != null)
            eff_enhance.gameObject.SetActive(false);
    }

    public void ReloadFromMaster()
    {
        var table = SOLoader.SkillTreeData;
        if (table == null) return;

        var unitData = table.GetSkillTreeUnitData(skillIndex);
        var baseData = unitData != null ? table.GetSkillTreeBaseData(skillIndex) : null;
        if (unitData == null || baseData == null) return;

        skillTree = baseData;
        skillTreeUnit = unitData;
        if (image_icon != null && skillTree.icon != null)
            image_icon.sprite = skillTree.icon;
    }

    public void SetNeighborSkillIndexes(int[] indexes)
    {
        neighborSkillIndexes = indexes ?? Array.Empty<int>();
    }

    public bool HasPrerequisite()
    {
        return !isRoot && neighborSkillIndexes != null && neighborSkillIndexes.Length > 0;
    }

    public bool Requires(int index)
    {
        if (isRoot || neighborSkillIndexes == null) return false;
        for (int i = 0; i < neighborSkillIndexes.Length; i++)
        {
            if (neighborSkillIndexes[i] == index) return true;
        }
        return false;
    }

    public async UniTask Init()
    {
        int version = ++initVersion;
        ReloadFromMaster();

        if (skillTree == null || skillTreeUnit == null)
        {
            level = 0;
            unlockState = SkillTreeUnlockState.Hide;
            gameObject.SetActive(false);
            if (version != initVersion) return;
            PublishState();
            return;
        }

        int savedLevel = 0;
        if (SaveLoader.Inst != null)
        {
            var skillTreeData = await SaveLoader.Inst.Get_SkillTreeData(skillIndex);
            if (version != initVersion) return;
            savedLevel = skillTreeData != null ? Mathf.Max(0, skillTreeData.level) : 0;
        }
        int maxLevel = Mathf.Max(1, skillTree.maxLevel);
        if (savedLevel > 0)
        {
            level = savedLevel;
            unlockState = level >= maxLevel
                ? SkillTreeUnlockState.EnhanceComplete
                : SkillTreeUnlockState.EnhanceReady;
        }
        else
        {
            level = 0;
            if (!IsGateOpen())
            {
                unlockState = SkillTreeUnlockState.Hide;
            }
            else if (!HasPrerequisite())
            {
                unlockState = SkillTreeUnlockState.EnhanceReady;
            }
            else
            {
                bool acquired = await IsAnyBaseSkillAcquired();
                if (version != initVersion) return;
                unlockState = acquired ? SkillTreeUnlockState.EnhanceReady : SkillTreeUnlockState.Hide;
            }
        }

        SkillTreeBonus.SetLevel(skillIndex, skillTree, level);
        PublishState();
    }

    /// <summary>前提のスキルのほかの開放条件を満たしている。</summary>
    public bool IsGateOpen()
    {
        switch (unlockGate)
        {
            case SkillTreeUnlockGate.LastJournalPage:
                return JournalRuntime.UnlockedPages >= JournalRuntime.PageCount;
            case SkillTreeUnlockGate.VaccineCleared:
                return VaccineRuntime.Cleared;
            case SkillTreeUnlockGate.ForgottenAllUnchosen:
                return ForgottenRuntime.Count > 0
                    && ForgottenRuntime.FoundCount >= ForgottenRuntime.Count
                    && EndingRuntime.Route == EndingRoute.None;
            default:
                return true;
        }
    }

    async UniTask<bool> IsAnyBaseSkillAcquired()
    {
        if (neighborSkillIndexes == null || SaveLoader.Inst == null) return false;

        foreach (var index in neighborSkillIndexes)
        {
            if (index < 0) continue;
            var baseSkillData = await SaveLoader.Inst.Get_SkillTreeData(index);
            if (baseSkillData != null && baseSkillData.level > 0)
                return true;
        }
        return false;
    }

    void PublishState()
    {
        onUpdateNodeState?.Invoke(skillIndex, unlockState, level);
        SetState();
    }

    private void SetState()
    {
        bool visible = unlockState != SkillTreeUnlockState.Hide;
        if (visible)
            gameObject.SetActive(true);

        if (image_icon != null)
            image_icon.enabled = visible;
        if (obj_lock != null)
            obj_lock.SetActive(unlockState == SkillTreeUnlockState.Locked);
        //if (obj_enhanceReady != null) obj_enhanceReady.SetActive(unlockState == SkillTreeUnlockState.EnhanceReady);
        if (obj_complete != null)
            obj_complete.SetActive(unlockState == SkillTreeUnlockState.EnhanceComplete);

        if (button != null)
        {
            bool buttonIsSelf = button.gameObject == gameObject;
            if (!buttonIsSelf)
                button.gameObject.SetActive(visible);
            button.enabled = visible;
            if (visible)
            {
                button.Set_Interactable(unlockState == SkillTreeUnlockState.EnhanceReady
                    || unlockState == SkillTreeUnlockState.EnhanceComplete);
            }
        }
        Set_UpgradeVector();
    }

    public bool Set_UpgradeVector()
    {
        if (unlockState != SkillTreeUnlockState.EnhanceReady || skillTreeUnit == null || manager == null)
        {
            isEnhanceReady = false;
            if (obj_upgradeable != null) obj_upgradeable.SetActive(false);
            return false;
        }

        isEnhanceReady = manager.IsResourceEnough(this);
        if (obj_upgradeable != null) obj_upgradeable.SetActive(isEnhanceReady);
        return isEnhanceReady;
    }


    public async UniTask CallBack_Enhance()
    {
        PlayEnhanceEffect().Forget();
        await Init();
        PlayPurchasePop(unlockState == SkillTreeUnlockState.EnhanceComplete);
    }

    // 買ったときと、隣のスキルが出てくるときの動き。どちらも DOTween で、時間の減速の影響を受けない。
    const float PurchasePunch = 0.22f;
    const float PurchasePunchMax = 0.35f;
    const float PurchasePunchTime = 0.35f;
    const float RevealTime = 0.35f;

    Vector3 restScale = Vector3.one;
    bool restScaleSaved;

    Vector3 RestScale()
    {
        if (!restScaleSaved)
        {
            restScaleSaved = true;
            restScale = transform.localScale;
        }
        return restScale;
    }

    /// <summary>買ったスキルを、ぽんと弾ませる。強化しきったときは大きめに、少しひねる。</summary>
    void PlayPurchasePop(bool max)
    {
        var rest = RestScale();
        transform.DOKill();
        transform.localScale = rest;
        transform.localRotation = Quaternion.identity;
        float punch = max ? PurchasePunchMax : PurchasePunch;
        transform.DOPunchScale(rest * punch, PurchasePunchTime, 6, 0.6f).SetUpdate(true)
            .OnComplete(FlushPendingExit);
        if (max)
            transform.DOPunchRotation(new Vector3(0f, 0f, 12f), PurchasePunchTime, 8, 0.5f).SetUpdate(true);
    }

    /// <summary>買ったスキルの隣に出てきたときに、小さい所からふわっと出す。delay 秒待ってから出し、そのとき音を鳴らす。</summary>
    public void PlayReveal(float delay)
    {
        var rest = RestScale();
        transform.DOKill();
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.zero;
        transform.DOScale(rest, RevealTime).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true)
            .OnStart(() => SoundManager.SE(SEType.UI_SkillReveal));
    }

    // ---- 買えるスキルの光 ----
    // スキルツリーに戻ったとき、買えるスキルを 1 回だけ光らせる。輪が広がりながら消え、土台が一瞬白く光る。
    // 光はノードの見た目（main）の子として実行時に作る。ノード自身の大きさは変えない（詳細 UI の位置がずれないように）。
    static readonly Color AffordRingColor = new Color(0.55f, 1f, 0.45f, 0.95f);
    static readonly Color AffordFlashColor = new Color(1f, 1f, 1f, 0.55f);
    const float AffordRingScale = 1.45f;
    const float AffordTime = 0.55f;
    Image affordRing;
    Image affordFlash;

    /// <summary>買えるスキルを 1 回だけ光らせる。delay 秒待ってから光る。</summary>
    public void PlayAffordFlash(float delay)
    {
        if (!EnsureAffordFlash()) return;
        var ring = affordRing.rectTransform;
        affordRing.DOKill();
        ring.DOKill();
        affordFlash.DOKill();
        affordRing.gameObject.SetActive(true);
        affordFlash.gameObject.SetActive(true);
        ring.localScale = Vector3.one;
        affordRing.color = Clear(AffordRingColor);
        affordFlash.color = Clear(AffordFlashColor);

        DOTween.Sequence()
            .SetTarget(affordRing)
            .SetUpdate(true)
            .AppendInterval(delay)
            .AppendCallback(() => affordRing.color = AffordRingColor)
            .Append(ring.DOScale(AffordRingScale, AffordTime).SetEase(Ease.OutCubic))
            .Join(affordRing.DOFade(0f, AffordTime).SetEase(Ease.InQuad))
            .OnComplete(() => affordRing.gameObject.SetActive(false));
        DOTween.Sequence()
            .SetTarget(affordFlash)
            .SetUpdate(true)
            .AppendInterval(delay)
            .Append(affordFlash.DOFade(AffordFlashColor.a, 0.08f))
            .Append(affordFlash.DOFade(0f, 0.3f).SetEase(Ease.OutQuad))
            .OnComplete(() => affordFlash.gameObject.SetActive(false));
    }

    static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);

    bool EnsureAffordFlash()
    {
        if (affordRing != null && affordFlash != null) return true;
        // 見た目の親（main）。なければノード自身。
        var main = transform.Find("main");
        var parent = main != null ? main : transform;
        var size = ((RectTransform)transform).rect.size;
        // 輪の絵は、選択中の枠（outline）と同じものを使う。土台は、ノードの土台（base）と同じもの。
        Sprite ringSprite = null;
        Sprite baseSprite = null;
        foreach (var img in GetComponentsInChildren<Image>(true))
        {
            if (img.sprite == null) continue;
            if (ringSprite == null && img.sprite.name.StartsWith("outline")) ringSprite = img.sprite;
            if (baseSprite == null && img.name == "base") baseSprite = img.sprite;
        }
        if (ringSprite == null) return false;

        affordFlash = MakeFlashImage("AffordFlash", parent, baseSprite, size, image_icon != null ? image_icon.transform.GetSiblingIndex() + 1 : -1);
        affordRing = MakeFlashImage("AffordRing", parent, ringSprite, size, -1);
        return true;
    }

    static Image MakeFlashImage(string name, Transform parent, Sprite sprite, Vector2 size, int sibling)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        if (sibling >= 0) rt.SetSiblingIndex(sibling);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        go.SetActive(false);
        return img;
    }

    void OnDestroy()
    {
        transform.DOKill();
        if (affordRing != null) { affordRing.DOKill(); affordRing.rectTransform.DOKill(); }
        if (affordFlash != null) affordFlash.DOKill();
    }

    private async UniTaskVoid PlayEnhanceEffect()
    {
        if (eff_enhance == null) return;

        var effectObj = eff_enhance.gameObject;
        effectObj.SetActive(true);
        eff_enhance.Play(true);

        var canceled = await UniTask.WaitUntil(
            () => effectObj == null || !effectObj.activeInHierarchy || !eff_enhance.IsAlive(true),
            cancellationToken: this.GetCancellationTokenOnDestroy()
        ).SuppressCancellationThrow();

        if (canceled || effectObj == null) return;
        effectObj.SetActive(false);
    }

    // 弾んでいる間に縮んで、カーソルが外れたことになるのを避ける。外れたのは、弾み終わってから伝える。
    bool hovered;
    bool exitPending;

    private void OnPointerEnter(bool isEnter)
    {
        hovered = isEnter;
        if (unlockState == SkillTreeUnlockState.Hide) return;
        if (!isEnter && DOTween.IsTweening(transform))
        {
            exitPending = true;
            return;
        }
        exitPending = false;
        onMouseOver?.Invoke(isEnter, this);
    }

    /// <summary>弾み終わった。その間にカーソルが外れていたら、ここで伝える。</summary>
    void FlushPendingExit()
    {
        if (!exitPending) return;
        exitPending = false;
        if (!hovered)
            onMouseOver?.Invoke(false, this);
    }

    public void RebindClick()
    {
        if (button == null) return;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(OnClick_Enhance);
    }

    public void OnClick_Enhance()
    {
        onClick_Enhance?.Invoke(this);
    }
}
