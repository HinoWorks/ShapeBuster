using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// アウトゲームの Start から開くステージ選択。クリア済みの次のステージまで選べる。
/// 段 14（アジト）はここに並べない。入口は別の「アジトへ」ボタン（<see cref="UI_RevengeStartButton"/>）。
/// 選べるステージが 1 つしかない（最初の段をまだクリアしていない）ときは開かずに、そのまま始める（<see cref="TryStartOnlyStage"/>）。
/// </summary>
public class UI_StageSelect : MonoBehaviour
{
    readonly List<int> stageIndexes = new();

    [SerializeField] TextMeshProUGUI tmp_stageLevel;
    [Tooltip("番号の下に出す場所の名前。名前は景色の設定（SO_FieldScenery の nameKey）から引く")]
    [SerializeField] TextMeshProUGUI tmp_placeName;
    [Tooltip("クリア済みのステージに付ける星")]
    [SerializeField] GameObject obj_clearStar;
    [SerializeField] HButton button_prev;
    [SerializeField] HButton button_next;
    [SerializeField] HButton button_start;
    [SerializeField] Button button_close;

    int selectedStageIndex;


    void Awake()
    {
        ResolveMissing();
        button_prev?.onClick.AddListener(OnClick_Prev);
        button_next?.onClick.AddListener(OnClick_Next);
        button_start?.onClick.AddListener(OnClick_Start);
        button_close?.onClick.AddListener(Close);
    }

    void OnEnable()
    {
        Loc.Changed += OnLanguage;
    }

    void OnDisable()
    {
        Loc.Changed -= OnLanguage;
    }

    void OnLanguage(GameLanguage _)
    {
        RefreshPlaceName(IndexOf(selectedStageIndex) >= 0);
    }

    public void Open()
    {
        CollectStageIndexes();
        selectedStageIndex = HighestSelectable();
        Refresh();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    /// <summary>選べるステージが最初の段だけなら、選択を開かずにその段を始める。始めたら true。</summary>
    public bool TryStartOnlyStage()
    {
        CollectStageIndexes();
        if (!TryGetBounds(out int firstStageIndex, out int maxSelectable)) return false;
        if (maxSelectable > firstStageIndex) return false;
        selectedStageIndex = firstStageIndex;
        OnClick_Start();
        return true;
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }


    public void OnClick_Prev()
    {
        int index = IndexOf(selectedStageIndex);
        if (index <= 0) return;
        selectedStageIndex = stageIndexes[index - 1];
        Refresh();
    }

    public void OnClick_Next()
    {
        int index = IndexOf(selectedStageIndex);
        if (index < 0 || index + 1 >= stageIndexes.Count) return;

        int next = stageIndexes[index + 1];
        if (!CanSelect(next)) return;
        selectedStageIndex = next;
        Refresh();
    }

    public void OnClick_Start()
    {
        if (!CanSelect(selectedStageIndex)) return;
        if (StageTimeManager.Inst == null)
        {
            Debug.LogWarning("StageTimeManager がないため、ステージを開始できません。");
            return;
        }

        StageTimeManager.Inst.SetStageIndex(selectedStageIndex);
        Close();
        GameWatcher.Inst.ChangeScreen(GameStateType.InGame_Ready);
        Debug.Log($"<color=yellow> ========= Stage Select: {selectedStageIndex} ========= </color>");
    }


    void Refresh()
    {
        if (tmp_stageLevel != null)
            tmp_stageLevel.SetText(stageIndexes.Count == 0 ? "-" : selectedStageIndex.ToString());

        int index = IndexOf(selectedStageIndex);
        bool hasStage = index >= 0;
        RefreshPlaceName(hasStage);
        RefreshClearStar(hasStage);
        SetInteractable(button_prev, hasStage && index > 0);
        SetInteractable(button_next, hasStage && index + 1 < stageIndexes.Count && CanSelect(stageIndexes[index + 1]));
        SetInteractable(button_start, hasStage && CanSelect(selectedStageIndex));
    }

    /// <summary>選んでいるステージの場所の名前を出す。景色と同じ設定から引くので、絵と名前がずれない。名前が無ければ隠す。</summary>
    void RefreshPlaceName(bool hasStage)
    {
        if (tmp_placeName == null) return;
        var scenery = hasStage && SOLoader.FieldScenery != null ? SOLoader.FieldScenery.Find(selectedStageIndex) : null;
        bool hasName = scenery != null && Loc.Has(scenery.nameKey);
        tmp_placeName.gameObject.SetActive(hasName);
        if (!hasName) return;
        Loc.UseFont(tmp_placeName);
        tmp_placeName.text = Loc.Text(scenery.nameKey);
    }

    /// <summary>選んでいるステージがクリア済みなら、星を出す。</summary>
    void RefreshClearStar(bool hasStage)
    {
        var save = SaveLoader.Inst;
        if (obj_clearStar != null)
            obj_clearStar.SetActive(hasStage && save != null && selectedStageIndex <= save.ClearedStageIndex);
    }

    static void SetInteractable(HButton button, bool interactable)
    {
        if (button == null) return;
        button.Set_Interactable(interactable);
    }

    int HighestSelectable()
    {
        if (stageIndexes.Count == 0) return 0;
        if (!TryGetBounds(out _, out int maxSelectable))
            return stageIndexes[0];

        int chosen = stageIndexes[0];
        for (int i = 0; i < stageIndexes.Count; i++)
        {
            if (stageIndexes[i] <= maxSelectable)
                chosen = stageIndexes[i];
        }
        return chosen;
    }

    bool CanSelect(int stageIndex)
    {
        return TryGetBounds(out _, out int maxSelectable)
            && stageIndex <= maxSelectable
            && stageIndexes.Contains(stageIndex);
    }

    bool TryGetBounds(out int firstStageIndex, out int maxSelectable)
    {
        firstStageIndex = 0;
        maxSelectable = 0;
        if (stageIndexes.Count == 0)
            CollectStageIndexes();
        if (stageIndexes.Count == 0) return false;

        firstStageIndex = stageIndexes[0];
        maxSelectable = SaveLoader.Inst != null
            ? SaveLoader.Inst.GetMaxSelectableStageIndex(firstStageIndex)
            : firstStageIndex;
        return true;
    }

    int IndexOf(int stageIndex)
    {
        for (int i = 0; i < stageIndexes.Count; i++)
        {
            if (stageIndexes[i] == stageIndex)
                return i;
        }
        return -1;
    }

    void CollectStageIndexes()
    {
        stageIndexes.Clear();
        var data = SOLoader.StageData;
        if (data == null || data.stageDatas == null) return;

        for (int i = 0; i < data.stageDatas.Length; i++)
        {
            var stage = data.stageDatas[i];
            if (stage == null || stageIndexes.Contains(stage.stageIndex)) continue;
            stageIndexes.Add(stage.stageIndex);
        }
        stageIndexes.Sort();
    }


    void ResolveMissing()
    {
        if (tmp_stageLevel == null)
        {
            var label = transform.Find("main/tmp_stageLevel");
            if (label != null)
                tmp_stageLevel = label.GetComponent<TextMeshProUGUI>();
        }

        if (button_close == null)
        {
            var dim = transform.Find("base");
            if (dim != null)
            {
                button_close = dim.GetComponent<Button>();
                if (button_close == null)
                {
                    button_close = dim.gameObject.AddComponent<Button>();
                    button_close.transition = Selectable.Transition.None;
                    button_close.targetGraphic = dim.GetComponent<Graphic>();
                }
            }
        }

        if (button_prev != null && button_next != null && button_start != null) return;

        var buttons = GetComponentsInChildren<HButton>(true);
        if (button_start == null)
            button_start = LowestButton(buttons);

        HButton left = null;
        HButton right = null;
        float leftX = float.PositiveInfinity;
        float rightX = float.NegativeInfinity;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null || buttons[i] == button_start) continue;
            var rect = buttons[i].transform as RectTransform;
            if (rect == null) continue;
            if (rect.anchoredPosition.x <= leftX)
            {
                leftX = rect.anchoredPosition.x;
                left = buttons[i];
            }
            if (rect.anchoredPosition.x >= rightX)
            {
                rightX = rect.anchoredPosition.x;
                right = buttons[i];
            }
        }

        if (button_prev == null) button_prev = left;
        if (button_next == null) button_next = right;
    }

    static HButton LowestButton(HButton[] buttons)
    {
        HButton lowest = null;
        float lowestY = float.PositiveInfinity;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            var rect = buttons[i].transform as RectTransform;
            if (rect == null) continue;
            if (rect.anchoredPosition.y >= lowestY) continue;
            lowestY = rect.anchoredPosition.y;
            lowest = buttons[i];
        }
        return lowest;
    }
}
