using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections.Generic;
using System;
using Cysharp.Threading.Tasks;
using UniRx;
#if UNITY_EDITOR
using UnityEditor;
#endif


public enum SkillTreeUnlockState
{
    Hide,
    Locked,
    EnhanceReady,
    EnhanceComplete
}

/// <summary>
/// 前提のスキルのほかに要る、ノードの開放条件。条件を満たすまで、まだ取っていないノードは隠れたまま。
/// 一度取ったノードは、条件に関わらず見える。
/// </summary>
public enum SkillTreeUnlockGate
{
    None,
    /// <summary>にっきの最後のページ（段 12 のクリアで読める journal.13）が出ている。</summary>
    LastJournalPage,
    /// <summary>ワクチンを撒き終えた（エンディングを見た）。「奥のかぎ」に使う。</summary>
    VaccineCleared,
    /// <summary>わすれものをすべて見つけて、まだ思い出す／思い出さないを選んでいない。9990・9991 に使う。</summary>
    ForgottenAllUnchosen,
}

/// <summary>スキルツリーの前提の方向（画面の見た目で上下左右と斜め）。</summary>
public enum SkillTreeDirection
{
    None,
    Up,
    Down,
    Left,
    Right,
    UpLeft,
    UpRight,
    DownLeft,
    DownRight,
}

public class UI_SkillTreeManager : MonoBehaviour
{
    public UI_SkillTreeUnit[] skillTreeUnits;
    [SerializeField] UI_SkillTreeDetail ui_skillTreeDetail;
    [SerializeField] GameObject headerCheckMark;

    [Space(10)]
    [Header("Node settings")]
    [SerializeField] GameObject nodeContPrefab;
    [SerializeField] List<UI_SkillTreeNodeCont> nodeConts = new List<UI_SkillTreeNodeCont>();
    [SerializeField] RectTransform nodeRoot;
    [SerializeField] float nodeLineHeight = 4f;
    [SerializeField] float neighborStep = 160f;
    [SerializeField] float neighborTolerance = 36f;


    [Space(10)]
    [Header("Scroll settings")]
    [SerializeField] RectTransform scrollContent;
    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 0.1f;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 2.0f;
    [Tooltip("アウトゲームに入ったときの倍率")]
    [SerializeField] private float startScale = 0.5f;

    [Header("Pan")]
    [SerializeField] private float panSpeed = 1.0f;
    [SerializeField] private float panPadding = 0f;

#if UNITY_EDITOR
    [SerializeField] bool debugUpgradeWithoutCost;
#endif


    private bool haveEnhanceReadyUnit = false;

    private Vector2 lastMousePos;
    private bool panBlocked;
    private bool wired;
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();

    private state currentState = state.Idling;



#if UNITY_EDITOR
    [ContextMenu("SkillTreeData_Update")]
    public void SkillTreeData_Update()
    {
        var table = SOLoader.SkillTreeData;
        if (table == null)
        {
            Debug.LogError("SO_SkillTreeData が Resources/SO にありません。");
            return;
        }

        if (nodeConts != null)
        {
            foreach (var nodeCont in nodeConts)
            {
                if (nodeCont != null)
                    nodeCont.NotActivate();
            }
        }

        skillTreeUnits = transform.GetComponentsInChildren<UI_SkillTreeUnit>(true);
        foreach (var skillTreeUnit in skillTreeUnits)
        {
            var soUnit = table.GetSkillTreeUnitData(skillTreeUnit.skillIndex);
            if (soUnit == null)
            {
                Debug.LogError($"SkillTreeUnit not found: {skillTreeUnit.skillIndex}");
                continue;
            }
            var soBase = table.GetSkillTreeBaseData(skillTreeUnit.skillIndex);
            if (soBase == null)
            {
                Debug.LogError($"SkillTreeBase not found: {skillTreeUnit.skillIndex}");
                continue;
            }
            skillTreeUnit.OnValidateCall(soBase, soUnit);
        }

        RebuildNeighborPrerequisites();
        var drawnPairs = new HashSet<(int, int)>();
        foreach (var skillTreeUnit in skillTreeUnits)
        {
            if (skillTreeUnit == null) continue;
            NodeCreate(skillTreeUnit, drawnPairs);
            EditorUtility.SetDirty(skillTreeUnit);
        }

        EditorUtility.SetDirty(this);
        Debug.Log("<color=green>=== SkillTreeData_Update end ===</color>");
    }

    private void NodeCreate(UI_SkillTreeUnit unit, HashSet<(int, int)> drawnPairs)
    {
        var neighbors = unit.NeighborSkillIndexes;
        if (neighbors == null || neighbors.Length == 0) return;

        foreach (var baseIndex in neighbors)
        {
            if (baseIndex < 0) continue;
            var baseUnit = Array.Find(skillTreeUnits, x => x != null && x.skillIndex == baseIndex);
            if (baseUnit == null || baseUnit == unit) continue;

            int idA = unit.GetInstanceID();
            int idB = baseUnit.GetInstanceID();
            var pair = idA < idB ? (idA, idB) : (idB, idA);
            if (!drawnPairs.Add(pair)) continue;

            var nodeCont = Get_FreeNodeCont();
            if (nodeCont == null) continue;
            nodeCont.SetNodeCont(baseUnit, unit, nodeLineHeight);
        }
    }

    private UI_SkillTreeNodeCont Get_FreeNodeCont()
    {
        var nodeCont = nodeConts.Find(x => x != null && x.gameObject.activeSelf == false);
        if (nodeCont == null)
        {
            if (nodeContPrefab == null || nodeRoot == null) return null;
            var newCont = PrefabUtility.InstantiatePrefab(nodeContPrefab, nodeRoot) as GameObject;
            if (newCont == null) return null;
            nodeCont = newCont.GetComponent<UI_SkillTreeNodeCont>();
            if (nodeCont == null) return null;
            nodeConts.Add(nodeCont);
        }
        return nodeCont;
    }
#endif




    public void RebuildNeighborPrerequisites()
    {
        if (skillTreeUnits == null) return;

        var board = scrollContent != null ? scrollContent : transform as RectTransform;
        var positions = new Vector2[skillTreeUnits.Length];
        for (int i = 0; i < skillTreeUnits.Length; i++)
        {
            var unit = skillTreeUnits[i];
            var rect = unit != null ? unit.transform as RectTransform : null;
            if (unit == null || rect == null || board == null) continue;
            positions[i] = board.InverseTransformPoint(rect.position);
        }

        // isRoot 以外は、選んだ方向（最大 2 つ）に隣り合う（PrerequisiteSteps マス先の）スキルを前提にする。
        // スキルツリーは基本的に一方向からしか伸びないので、方向だけで前提が決まる。
        var found = new List<int>(2);
        for (int i = 0; i < skillTreeUnits.Length; i++)
        {
            var unit = skillTreeUnits[i];
            if (unit == null) continue;
            found.Clear();
            if (!unit.IsRoot && neighborStep > 0f)
            {
                AddNeighborAt(i, unit.PrerequisiteDirectionA, positions, found);
                AddNeighborAt(i, unit.PrerequisiteDirectionB, positions, found);
            }
            unit.SetNeighborSkillIndexes(found.ToArray());
        }
    }

    /// <summary>units[from] から direction の方向に PrerequisiteSteps マス（1 マス＝neighborStep）先のスキルを found に足す。</summary>
    void AddNeighborAt(int from, SkillTreeDirection direction, Vector2[] positions, List<int> found)
    {
        if (direction == SkillTreeDirection.None) return;
        var unit = skillTreeUnits[from];
        Vector2 target = positions[from] + DirectionOffset(direction) * (neighborStep * unit.PrerequisiteSteps);
        for (int j = 0; j < skillTreeUnits.Length; j++)
        {
            if (j == from) continue;
            var other = skillTreeUnits[j];
            if (other == null) continue;
            if (Mathf.Abs(positions[j].x - target.x) > neighborTolerance) continue;
            if (Mathf.Abs(positions[j].y - target.y) > neighborTolerance) continue;
            if (!found.Contains(other.skillIndex))
                found.Add(other.skillIndex);
            return;
        }
#if UNITY_EDITOR
        if (!Application.isPlaying)
            Debug.LogWarning($"スキル {unit.skillIndex} の前提の方向（{direction}）に、隣り合うスキルがありません。", unit);
#endif
    }

    static Vector2 DirectionOffset(SkillTreeDirection direction)
    {
        switch (direction)
        {
            case SkillTreeDirection.Up: return new Vector2(0f, 1f);
            case SkillTreeDirection.Down: return new Vector2(0f, -1f);
            case SkillTreeDirection.Left: return new Vector2(-1f, 0f);
            case SkillTreeDirection.Right: return new Vector2(1f, 0f);
            case SkillTreeDirection.UpLeft: return new Vector2(-1f, 1f);
            case SkillTreeDirection.UpRight: return new Vector2(1f, 1f);
            case SkillTreeDirection.DownLeft: return new Vector2(-1f, -1f);
            case SkillTreeDirection.DownRight: return new Vector2(1f, -1f);
            default: return Vector2.zero;
        }
    }





    public void Init_Once()
    {
        if (skillTreeUnits == null)
            skillTreeUnits = Array.Empty<UI_SkillTreeUnit>();

        foreach (var skillTreeUnit in skillTreeUnits)
        {
            if (skillTreeUnit == null) continue;
            skillTreeUnit.AwakeCall(this, OnMouseOver, OnClick_Enhance, UpdateNodeState);
        }

        if (ui_skillTreeDetail != null)
            ui_skillTreeDetail.Hide();
        if (headerCheckMark != null)
            headerCheckMark.SetActive(false);

        GameEvent.UI.ResourceMod_OutGame.Subscribe(_ => RefreshArrowsAndHeader()).AddTo(this);
        GameEvent.UI.ResourceMod.Subscribe(_ => RefreshArrowsAndHeader()).AddTo(this);

        this.gameObject.SetActive(false);
    }

    public void Init(bool _isActive)
    {
        gameObject.SetActive(_isActive);
        if (_isActive) EnterOutGame();
    }

    void EnterOutGame()
    {
        if (ui_skillTreeDetail != null)
            ui_skillTreeDetail.Hide();
        if (scrollContent != null)
        {
            DOTween.Kill(scrollContent);
            scrollContent.localScale = Vector3.one * Mathf.Clamp(startScale, minScale, maxScale);
            scrollContent.anchoredPosition = Vector2.zero;
        }
        bool flash = affordFlashRequested;
        affordFlashRequested = false;
        if (flash)
            FlashAffordableAfterRefresh().Forget();
        else
            RefreshUnits().Forget();
    }

    // アウトゲームに入るたび（インゲームやタイトルから戻ったとき）、買えるスキルを 1 回だけ光らせる。
    // タブを開き直したときは光らせない（画面が白っぽく光って見えるため）。
    // 画面切り替えの幕が開ききってから、左上から右下へ順に光らせる。
    bool affordFlashRequested;

    /// <summary>次にスキルツリーを出したとき、買えるスキルを光らせる。アウトゲームに入るときに呼ぶ。</summary>
    public void RequestAffordFlash()
    {
        affordFlashRequested = true;
    }

    const float AffordFlashDelay = 0.15f;
    const float AffordFlashStep = 0.04f;
    const float AffordFlashSpan = 0.5f;
    int affordFlashVersion;

    async UniTaskVoid FlashAffordableAfterRefresh()
    {
        int version = ++affordFlashVersion;
        var token = this.GetCancellationTokenOnDestroy();
        await RefreshUnits();
        bool canceled = await UniTask.WaitUntil(
                () => TransitionCurtain.Inst == null || !TransitionCurtain.Inst.IsCovering,
                cancellationToken: token)
            .SuppressCancellationThrow();
        if (canceled) return;
        canceled = await UniTask.Delay(TimeSpan.FromSeconds(AffordFlashDelay), DelayType.UnscaledDeltaTime, cancellationToken: token)
            .SuppressCancellationThrow();
        if (canceled || version != affordFlashVersion || !gameObject.activeInHierarchy) return;

        var ready = new List<UI_SkillTreeUnit>();
        foreach (var unit in skillTreeUnits)
        {
            if (unit != null && unit.gameObject.activeInHierarchy && unit.isEnhanceReady)
                ready.Add(unit);
        }
        if (ready.Count == 0) return;
        // 左上から右下へ。数が多くても、全体で AffordFlashSpan 秒に収める。
        ready.Sort((a, b) =>
        {
            var pa = a.transform.position;
            var pb = b.transform.position;
            return (pa.x - pa.y).CompareTo(pb.x - pb.y);
        });
        float step = ready.Count > 1 ? Mathf.Min(AffordFlashStep, AffordFlashSpan / (ready.Count - 1)) : 0f;
        for (int i = 0; i < ready.Count; i++)
            ready[i].PlayAffordFlash(step * i);
    }

    public async UniTask RefreshUnits()
    {
        if (skillTreeUnits == null) return;
        RebuildNeighborPrerequisites();

        var tasks = new List<UniTask>(skillTreeUnits.Length);
        foreach (var unit in skillTreeUnits)
        {
            if (unit != null)
                tasks.Add(unit.Init());
        }
        await UniTask.WhenAll(tasks);
        RefreshArrowsAndHeader();
    }

    void RefreshArrowsAndHeader()
    {
        haveEnhanceReadyUnit = false;
        if (skillTreeUnits != null)
        {
            foreach (var unit in skillTreeUnits)
            {
                if (unit != null && unit.Set_UpgradeVector())
                    haveEnhanceReadyUnit = true;
            }
        }

        if (headerCheckMark != null)
            headerCheckMark.SetActive(haveEnhanceReadyUnit);
    }

    public bool IsResourceEnough(UI_SkillTreeUnit unit)
    {
        if (unit == null) return false;
        var table = SOLoader.SkillTreeData;
        var costRow = table != null ? table.GetSkillTreeUnitCost(unit.skillIndex, unit.level + 1) : null;
        if (costRow == null) return false;
        return StaticManager.IsResourceEnough(costRow.CopyPositiveCosts());
    }




    #region -- update 主にズームと画面スクロール用 --
    void Update()
    {
        if (!IsTreeInteractive()) return;
        HandleZoom();
        HandlePan();
        Check_PositionReset();
    }

    bool IsTreeInteractive()
    {
        // 復讐のツリーが前に開いている間は、ホイールのズーム・ドラッグ・位置のリセットを受けない。
        if (EndingHud.TreeOpen) return false;
        var canvas = GetComponentInParent<Canvas>();
        return canvas == null || canvas.enabled;
    }

    Camera UiCamera()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;
        return canvas.worldCamera;
    }

    bool PointerOverView()
    {
        if (scrollContent == null || Mouse.current == null) return false;
        var view = scrollContent.parent as RectTransform;
        if (view == null) return false;
        return RectTransformUtility.RectangleContainsScreenPoint(view, Mouse.current.position.ReadValue(), UiCamera());
    }

    void RaycastUnderPointer()
    {
        pointerHits.Clear();
        if (EventSystem.current == null || Mouse.current == null) return;
        var eventData = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };
        EventSystem.current.RaycastAll(eventData, pointerHits);
    }

    /// <summary>
    /// マウスの下の一番手前の UI が、スキルツリーの画面の中にあるか（何も無ければ true）。
    /// オプション・ステージ選択・結末の確認など、手前に別の画面が開いている間は、後ろのツリーを動かさないため。
    /// </summary>
    bool PointerOnTree()
    {
        RaycastUnderPointer();
        return pointerHits.Count == 0 || pointerHits[0].gameObject.transform.IsChildOf(transform);
    }

    bool PointerHitsSkillUnit()
    {
        for (int i = 0; i < pointerHits.Count; i++)
        {
            if (pointerHits[i].gameObject.GetComponentInParent<UI_SkillTreeUnit>() != null)
                return true;
        }
        return false;
    }

    void HandleZoom()
    {
        if (Mouse.current == null || scrollContent == null) return;
        if (!PointerOverView()) return;

        float wheel = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(wheel) < 0.01f) return;
        if (!PointerOnTree()) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            scrollContent,
            Mouse.current.position.ReadValue(),
            UiCamera(),
            out var localMousePos
        );

        float oldScale = scrollContent.localScale.x;
        float newScale = Mathf.Clamp(oldScale + wheel * zoomSpeed, minScale, maxScale);
        if (Mathf.Approximately(oldScale, newScale)) return;

        Vector2 posDelta = localMousePos * (oldScale - newScale);
        Vector2 targetPos = ClampPanPosition(scrollContent.anchoredPosition + posDelta, newScale);

        DOTween.Kill(scrollContent);
        scrollContent.localScale = Vector3.one * newScale;
        scrollContent.anchoredPosition = targetPos;
    }

    void HandlePan()
    {
        if (Mouse.current == null || scrollContent == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            lastMousePos = Mouse.current.position.ReadValue();
            // スキルのマスの上で押したときと、手前に別の画面があるときは、ドラッグしてもツリーを動かさない。
            panBlocked = !PointerOnTree() || PointerHitsSkillUnit();
        }

        if (!Mouse.current.leftButton.isPressed)
        {
            panBlocked = false;
            return;
        }

        if (panBlocked || !PointerOverView()) return;

        Vector2 current = Mouse.current.position.ReadValue();
        Vector2 delta = current - lastMousePos;
        DOTween.Kill(scrollContent);
        scrollContent.anchoredPosition = ClampPanPosition(scrollContent.anchoredPosition + delta * panSpeed);
        lastMousePos = current;
    }


    void Check_PositionReset()
    {
        if (scrollContent == null || Keyboard.current == null) return;
        if (!Keyboard.current.rKey.wasPressedThisFrame) return;
        if (!PointerOverView() || !PointerOnTree()) return;

        DOTween.Kill(scrollContent);
        DOTween.To(() => scrollContent.anchoredPosition, x => scrollContent.anchoredPosition = x, Vector2.zero, 0.2f)
            .SetTarget(scrollContent)
            .SetUpdate(true);
    }

    Vector2 ClampPanPosition(Vector2 pos, float? scaleOverride = null)
    {
        var view = (RectTransform)scrollContent.parent;
        float scale = scaleOverride ?? scrollContent.localScale.x;

        float overflowX = (scrollContent.rect.width * scale - view.rect.width) * 0.5f + panPadding;
        float overflowY = (scrollContent.rect.height * scale - view.rect.height) * 0.5f + panPadding;

        float minX = overflowX > 0f ? -overflowX : 0f;
        float maxX = overflowX > 0f ? overflowX : 0f;
        float minY = overflowY > 0f ? -overflowY : 0f;
        float maxY = overflowY > 0f ? overflowY : 0f;

        return new Vector2(
            Mathf.Clamp(pos.x, minX, maxX),
            Mathf.Clamp(pos.y, minY, maxY)
        );
    }
    #endregion

    private void OnMouseOver(bool isEnter, UI_SkillTreeUnit skillTreeUnit)
    {
        if (ui_skillTreeDetail == null) return;
        if (isEnter)
        {
            ui_skillTreeDetail.SetData(skillTreeUnit);
            ui_skillTreeDetail.SetPositionWithAutoFlip(skillTreeUnit.transform as RectTransform);
        }
        else if (ui_skillTreeDetail.IsShowing(skillTreeUnit))
        {
            ui_skillTreeDetail.Hide();
        }
    }


    private async void OnClick_Enhance(UI_SkillTreeUnit skillTreeUnit)
    {
        if (currentState != state.Idling) return;
        if (skillTreeUnit == null || skillTreeUnit.skillTree == null || skillTreeUnit.skillTreeUnit == null) return;
        if (skillTreeUnit.unlockState != SkillTreeUnlockState.EnhanceReady
            || skillTreeUnit.level >= Mathf.Max(1, skillTreeUnit.skillTree.maxLevel))
        {
            // 強化しきったスキルを押したとき。
            SoundManager.SE(SEType.UI_Error);
            return;
        }

        var table = SOLoader.SkillTreeData;
        var costRow = table != null
            ? table.GetSkillTreeUnitCost(skillTreeUnit.skillIndex, skillTreeUnit.level + 1)
            : null;
        if (costRow == null) return;

        // 思い出す／思い出さない（9990・9991）は、買う代わりに結末の流れへ渡す（EndingFlow が警告と保存をする）。
        var stat = skillTreeUnit.skillTree.paramStat;
        if (stat == SkillParamStat.EndingForget || stat == SkillParamStat.EndingRemember)
        {
            EndingFlow.Choose(skillTreeUnit, stat == SkillParamStat.EndingRemember);
            return;
        }

        var costs = costRow.CopyPositiveCosts();
        bool skipCost = DebugMenu.SkipSkillCost;
#if UNITY_EDITOR
        skipCost |= debugUpgradeWithoutCost;
#endif
        ConvertMine.Flush();
        if (!skipCost && !StaticManager.IsResourceEnough(costs))
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }

        currentState = state.Doing;
        bool spent = false;
        try
        {
            if (!skipCost)
            {
                ChangeResources(costs, -1);
                spent = true;
            }

            var newLevel = skillTreeUnit.level + 1;
            SaveLoader.Inst.Request_SaveSkillTreeData(skillTreeUnit.skillIndex, newLevel);
            var saved = await SaveLoader.Inst.Get_SkillTreeData(skillTreeUnit.skillIndex);
            if (saved == null || saved.level != newLevel)
            {
                if (spent)
                    ChangeResources(costs, 1);
                return;
            }

            var isLevelMax = newLevel >= Mathf.Max(1, skillTreeUnit.skillTree.maxLevel);
            SoundManager.SE(isLevelMax ? SEType.UI_PurchaseMax : SEType.UI_Purchase);

            await skillTreeUnit.CallBack_Enhance();
            if (ui_skillTreeDetail != null && ui_skillTreeDetail.IsShowing(skillTreeUnit))
                ui_skillTreeDetail.SetData_Enhanced(newLevel);

            if (newLevel == 1)
                GameEvent.AchieveEvent.PublishSkillTreeUnlock();

            // 取ったスキルどうしの線が色づく（初めて取ったときだけ線の色が変わる）。
            if (newLevel == 1)
                PlayLineFill(skillTreeUnit.skillIndex);

            if (skillTreeUnits != null)
            {
                // 隠れていて、今回出てきたスキルは、順に小さい所から出す。
                float delay = RevealFirstDelay;
                foreach (var unit in skillTreeUnits)
                {
                    if (unit == null || unit == skillTreeUnit) continue;
                    if (!unit.Requires(skillTreeUnit.skillIndex)) continue;
                    bool wasHidden = unit.unlockState == SkillTreeUnlockState.Hide;
                    await unit.Init();
                    if (!wasHidden || unit.unlockState == SkillTreeUnlockState.Hide) continue;
                    unit.PlayReveal(delay);
                    PlayLineReveal(skillTreeUnit.skillIndex, unit.skillIndex, delay);
                    delay += RevealStep;
                }
            }

            RefreshArrowsAndHeader();
            GameEvent.UI.PublishResourceMod_OutGame();
        }
        finally
        {
            currentState = state.Idling;
        }
    }

    /// <summary>買ったスキルが弾んだあと、隣が出てくるまでの秒数と、隣どうしの間の秒数。</summary>
    const float RevealFirstDelay = 0.15f;
    const float RevealStep = 0.12f;

    void PlayLineReveal(int from, int to, float delay)
    {
        if (nodeConts == null) return;
        foreach (var node in nodeConts)
        {
            if (node != null && node.Connects(from, to))
                node.PlayReveal(delay);
        }
    }

    void PlayLineFill(int skillIndex)
    {
        if (nodeConts == null) return;
        foreach (var node in nodeConts)
        {
            if (node != null && node.Touches(skillIndex))
                node.PlayFill(0f);
        }
    }

    static void ChangeResources(ResourceCount[] costs, int sign)
    {
        if (costs == null || SaveLoader.Inst == null) return;
        for (int i = 0; i < costs.Length; i++)
        {
            var resource = costs[i];
            if (resource == null || resource.requiredCount <= 0) continue;
            SaveLoader.Inst.Request_SaveResource(resource.resourceType, sign * resource.requiredCount);
        }
    }

    private void UpdateNodeState(int skillIndex, SkillTreeUnlockState unlockState, int level)
    {
        if (nodeConts == null) return;

        foreach (var node in nodeConts)
        {
            if (node == null || node.TargetSkillIndexes == null) continue;
            if (!Array.Exists(node.TargetSkillIndexes, idx => idx == skillIndex)) continue;

            var unlockStateRef = SkillTreeUnlockState.Hide;
            var levelRef = 0;
            foreach (var targetIndex in node.TargetSkillIndexes)
            {
                if (targetIndex == skillIndex) continue;
                var targetRefUnit = Array.Find(skillTreeUnits, x => x != null && x.skillIndex == targetIndex);
                if (targetRefUnit == null) continue;
                unlockStateRef = targetRefUnit.unlockState;
                levelRef = targetRefUnit.level;
            }
            node.Set_LineState(unlockState, level, unlockStateRef, levelRef);
        }
    }
}
