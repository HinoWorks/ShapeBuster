using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// マイルストーン一覧。カタログの件数に合わせてユニットを並べ、表示時に進捗を読み直す。
/// 並びは、進行中（次の目標に近い順。受け取れるものが先頭）→ 全部受け取ったもの → ロック中。
/// 並べ替えるのは画面を開いたときだけ。受け取った直後に行が動くと、続けて押すときに押し間違えるため。
/// </summary>
public class UI_MileStoneManager : MonoBehaviour
{
    [SerializeField] RectTransform content;
    [SerializeField] UI_MileStoneUnit unitPrefab;
    [SerializeField] ScrollRect scroll;

    UI_MileStoneUnit[] units = System.Array.Empty<UI_MileStoneUnit>();
    readonly List<MilestoneState> states = new();
    readonly List<int> order = new();
    bool inited;

    public void Init_Once()
    {
        if (inited) return;
        inited = true;

        Resolve();
        RefreshUnits();
    }

    public void Init(bool isActive)
    {
        gameObject.SetActive(isActive);
        if (isActive)
            Enter();
    }

    public void RefreshUnits()
    {
        if (!inited)
            Init_Once();

        Resolve();
        SortStates();
        EnsureCount(order.Count);

        for (int i = 0; i < units.Length; i++)
        {
            var unit = units[i];
            if (unit == null) continue;

            bool show = i < order.Count;
            unit.gameObject.SetActive(show);
            if (show)
                unit.SetMilestone(states[order[i]].id);
        }

        if (content != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    void SortStates()
    {
        MilestoneRuntime.CopyStates(states);
        order.Clear();
        for (int i = 0; i < states.Count; i++)
            order.Add(i);
        order.Sort(Compare);
    }

    int Compare(int a, int b)
    {
        int group = Group(states[a]).CompareTo(Group(states[b]));
        if (group != 0) return group;

        // 進行中だけ、次の目標に近い順にする。同じならデータの順。
        if (Group(states[a]) == 0)
        {
            int ratio = states[b].ratioToNext.CompareTo(states[a].ratioToNext);
            if (ratio != 0) return ratio;
        }
        return a.CompareTo(b);
    }

    /// <summary>0 進行中、1 全部受け取ったもの、2 ロック中。</summary>
    static int Group(MilestoneState state)
    {
        if (state.isLocked) return 2;
        return state.isComplete ? 1 : 0;
    }

    void Awake()
    {
        Init_Once();
    }

    void Enter()
    {
        RefreshUnits();
        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;
    }

    void Resolve()
    {
        if (content == null)
        {
            var layout = GetComponentInChildren<VerticalLayoutGroup>(true);
            if (layout != null)
                content = layout.transform as RectTransform;
        }

        if (scroll == null)
            scroll = GetComponentInChildren<ScrollRect>(true);

        if (units == null || units.Length == 0)
            CollectUnits();
    }

    void CollectUnits()
    {
        var found = new List<UI_MileStoneUnit>();
        if (content != null)
        {
            for (int i = 0; i < content.childCount; i++)
            {
                var unit = content.GetChild(i).GetComponent<UI_MileStoneUnit>();
                if (unit != null)
                    found.Add(unit);
            }
        }
        units = found.ToArray();
    }

    void EnsureCount(int count)
    {
        if (units == null)
            units = System.Array.Empty<UI_MileStoneUnit>();
        if (units.Length >= count || content == null)
            return;

        var template = unitPrefab;
        if (template == null && units.Length > 0)
            template = units[0];
        if (template == null)
            return;

        var list = new List<UI_MileStoneUnit>(units);
        while (list.Count < count)
        {
            var created = Instantiate(template, content);
            created.gameObject.SetActive(true);
            list.Add(created);
        }
        units = list.ToArray();
    }
}
