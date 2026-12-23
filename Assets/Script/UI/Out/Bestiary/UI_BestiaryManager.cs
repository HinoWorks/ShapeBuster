using System.Collections.Generic;
using System.Text;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// アウトゲームのゾンビ図鑑タブ。左に雑魚とボスのカードを並べ、右に選んだ項目の詳細を出す。
/// 中身は SO_BestiaryData の並び順。進み具合は BestiaryRuntime から読む。
/// 敵の絵は Resources/Bestiary/bestiary_&lt;id&gt;（Tools → ゾンビ図鑑 → 敵の絵を書き出す で作る）。
/// 一覧の mobGrid・bossGrid にシーンで置いたカードは、編集用の仮置き。実行時にカードを作る前に消す。
/// 編集用のダミー文章は、インスペクターの右上メニュー「編集用のダミーを入れる」で入れ直せる。
/// </summary>
public class UI_BestiaryManager : MonoBehaviour
{
    [Header("一覧")]
    [SerializeField] RectTransform mobGrid;
    [SerializeField] RectTransform bossGrid;
    [SerializeField] UI_BestiaryCard cardPrefab;
    [SerializeField] TextMeshProUGUI tmp_mobTitle;
    [SerializeField] TextMeshProUGUI tmp_bossTitle;
    [Tooltip("「にっき」のカードを置く格子。空なら、ボスの見出しと格子を実行時に複製して一覧の一番下に作る")]
    [SerializeField] RectTransform journalGrid;
    [SerializeField] TextMeshProUGUI tmp_journalTitle;
    [SerializeField] ScrollRect scroll;

    [Header("詳細")]
    [SerializeField] Image image_portrait;
    [SerializeField] TextMeshProUGUI tmp_name;
    [SerializeField] TextMeshProUGUI tmp_level;
    [SerializeField] TextMeshProUGUI tmp_count;
    [Tooltip("次の研究までのゲージのまとまり。次の Lv がない項目（ボス・未発見・にっき・研究完了）では隠す")]
    [SerializeField] GameObject obj_gauge;
    [Tooltip("ゲージの中身。Image Type は Filled にする")]
    [SerializeField] Image image_gauge;
    [Tooltip("「次の研究まで」の文字")]
    [SerializeField] TextMeshProUGUI tmp_gaugeTitle;
    [Tooltip("現在値 / 目標値")]
    [SerializeField] TextMeshProUGUI tmp_gaugeCount;
    [SerializeField] TextMeshProUGUI tmp_effect;
    [SerializeField] TextMeshProUGUI tmp_diary;
    [Tooltip("観察日記のスクロール。項目を選び直したら一番上に戻す")]
    [SerializeField] ScrollRect diaryScroll;
    [Tooltip("研究のまとまり（「研究」の文字とボタン）。研究できない項目（ボス・未発見・にっき）ではまとめて隠す")]
    [SerializeField] GameObject obj_research;
    [SerializeField] HButton button_research;
    [Tooltip("「研究」という名前だけを出す。研究しきったら「研究完了」")]
    [SerializeField] TextMeshProUGUI tmp_research;
    [Tooltip("必要な資源の数だけを出す")]
    [SerializeField] TextMeshProUGUI tmp_cost;
    [Tooltip("払う資源のアイコン")]
    [SerializeField] Image image_researchCost;

    const string PortraitPath = "Bestiary/bestiary_";
    // 資源は変換などで増えるので、研究ボタンの状態をこの間隔で見直す。
    const float RefreshInterval = 0.5f;
    // 値段の文字の色。研究できる／条件か資源が足りない。
    static readonly Color ResearchReady = Color.black;
    static readonly Color ResearchShort = new Color(0.75f, 0.1f, 0.1f, 1f);

    readonly List<UI_BestiaryCard> cards = new();
    static readonly Dictionary<int, Sprite> portraits = new();
    int selectedId = -1;
    bool inited;
    float refreshWait;
    float countHeight = -1f;

    public static string NameOf(int id) => id == JournalRuntime.Id
        ? Loc.Text("journal.title")
        : Loc.Content("bestiary." + id + ".name", "#" + id);

    public static Sprite Portrait(int id)
    {
        if (!portraits.TryGetValue(id, out var sprite))
        {
            sprite = Resources.Load<Sprite>(id == JournalRuntime.Id ? JournalRuntime.PortraitPath : PortraitPath + id);
            portraits[id] = sprite;
        }
        return sprite;
    }

    public void Init_Once()
    {
        if (inited) return;
        inited = true;

        BuildCards();
        // にっきの見出しに敷く帯。
        if (tmp_diary != null && tmp_diary.GetComponent<UI_JournalBands>() == null)
            tmp_diary.gameObject.AddComponent<UI_JournalBands>();
        if (button_research != null)
        {
            // 研究できたかどうかで音を変えるので、ボタンの押した音は鳴らさない。
            button_research.ClickSE = SEType.None;
            button_research.onClick.AddListener(OnClickResearch);
        }
        BestiaryRuntime.Changed
            .Subscribe(_ => { if (isActiveAndEnabled) RefreshAll(); })
            .AddTo(this);
        Loc.Changed += OnLanguageChanged;
    }

    void OnDestroy()
    {
        Loc.Changed -= OnLanguageChanged;
    }

    void OnLanguageChanged(GameLanguage _)
    {
        if (isActiveAndEnabled) RefreshAll();
    }

    public void Init(bool isActive)
    {
        gameObject.SetActive(isActive);
        if (isActive)
            Enter();
    }

    void Enter()
    {
        if (!inited) Init_Once();
        if (selectedId < 0 && cards.Count > 0)
            selectedId = cards[0].Id;
        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;
        if (selectedId >= 0)
            Select(selectedId);
        else
            RefreshAll();
    }

    void Update()
    {
        refreshWait -= Time.unscaledDeltaTime;
        if (refreshWait > 0f) return;
        refreshWait = RefreshInterval;
        RefreshResearch();
        foreach (var card in cards)
            card.Refresh(card.Id == selectedId);
    }

    void BuildCards()
    {
        var table = SOLoader.BestiaryData;
        var entries = table != null ? table.entries : null;
        if (entries == null) return;

        // シーンに仮置きしたカード（編集用）は消してから作る。
        ClearPlaceholders(mobGrid);
        ClearPlaceholders(bossGrid);

        foreach (var entry in entries)
        {
            if (entry == null || cardPrefab == null) continue;
            var parent = entry.boss ? bossGrid : mobGrid;
            if (parent == null) continue;
            var card = Instantiate(cardPrefab, parent);
            card.gameObject.SetActive(true);
            card.name = "card_" + entry.id;
            card.Setup(entry.id, Select);
            cards.Add(card);
        }
        BuildJournalCard();
    }

    /// <summary>
    /// 一覧の一番下に「にっき」の段を作り、カードを 1 枚置く。
    /// シーンに格子が無ければ、ボスの見出しと格子を複製して作る（シーンを直さずに足すため）。
    /// </summary>
    void BuildJournalCard()
    {
        if (cardPrefab == null) return;
        if (journalGrid == null && bossGrid != null && bossGrid.parent != null)
        {
            var parent = bossGrid.parent;
            var header = tmp_bossTitle != null ? HeaderOf(tmp_bossTitle.transform, parent) : null;
            if (header != null)
            {
                var headerCopy = Instantiate(header.gameObject, parent);
                headerCopy.name = "header_journal";
                headerCopy.transform.SetAsLastSibling();
                tmp_journalTitle = headerCopy.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            var grid = Instantiate(bossGrid.gameObject, parent);
            grid.name = "journalGrid";
            grid.transform.SetAsLastSibling();
            journalGrid = (RectTransform)grid.transform;
            ClearPlaceholders(journalGrid);
        }
        if (journalGrid == null) return;
        ClearPlaceholders(journalGrid);
        var card = Instantiate(cardPrefab, journalGrid);
        card.gameObject.SetActive(true);
        card.name = "card_journal";
        card.Setup(JournalRuntime.Id, Select);
        cards.Add(card);
    }

    /// <summary>見出しの文字から、一覧の Content の直下にある見出しのまとまりをたどる。</summary>
    static Transform HeaderOf(Transform label, Transform content)
    {
        var t = label;
        while (t != null && t.parent != content)
            t = t.parent;
        return t;
    }

    static void ClearPlaceholders(RectTransform grid)
    {
        if (grid == null) return;
        for (int i = grid.childCount - 1; i >= 0; i--)
        {
            var child = grid.GetChild(i);
            if (child.GetComponent<UI_BestiaryCard>() == null) continue;
            // 同じフレームのうちにレイアウトから外すため、親から外してから消す。
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    public void Select(int id)
    {
        selectedId = id;
        // 新しいページがあるにっきは、いちばん下（新しいページ）を見せる。
        bool toBottom = id == JournalRuntime.Id && JournalRuntime.HasUnseen && JournalRuntime.SeenTotal > 0;
        // 詳細を開いたら「NEW」の印を消す。
        if (id == JournalRuntime.Id) JournalRuntime.MarkSeen();
        else BestiaryRuntime.MarkSeen(id);
        RefreshAll();
        if (diaryScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            diaryScroll.verticalNormalizedPosition = toBottom ? 0f : 1f;
        }
    }

    void RefreshAll()
    {
        if (tmp_mobTitle != null) { Loc.UseFont(tmp_mobTitle); tmp_mobTitle.SetText(Loc.Text("bestiary.section.mob")); }
        if (tmp_bossTitle != null) { Loc.UseFont(tmp_bossTitle); tmp_bossTitle.SetText(Loc.Text("bestiary.section.boss")); }
        if (tmp_journalTitle != null) { Loc.UseFont(tmp_journalTitle); tmp_journalTitle.SetText(Loc.Text("journal.section")); }
        foreach (var card in cards)
            card.Refresh(card.Id == selectedId);
        RefreshDetail();
    }

    void RefreshDetail()
    {
        // にっきには倒した数と効果が無いので、欄ごと隠して日記の欄を上に詰める。
        bool journal = selectedId == JournalRuntime.Id;
        SetVisible(tmp_count, !journal);
        SetVisible(tmp_effect, !journal);
        if (journal)
        {
            SetGauge(null, null);
            RefreshJournalDetail();
            return;
        }
        var data = BestiaryRuntime.Data(selectedId);
        var state = BestiaryRuntime.Get(selectedId);
        bool found = data != null && state.found;

        if (image_portrait != null)
        {
            image_portrait.sprite = Portrait(selectedId);
            image_portrait.enabled = image_portrait.sprite != null;
            image_portrait.preserveAspect = true;
            image_portrait.color = found ? Color.white : new Color(0f, 0f, 0f, 0.85f);
        }
        SetText(tmp_name, found ? NameOf(selectedId) : "???");

        if (!found)
        {
            SetText(tmp_level, "");
            SetCount("");
            SetGauge(null, null);
            SetText(tmp_effect, "");
            SetText(tmp_diary, Loc.Text("bestiary.notFound"));
            RefreshResearch();
            return;
        }

        if (data.boss)
        {
            SetText(tmp_level, Loc.Text("bestiary.boss.recordOnly"));
            SetCount(BossRecord(state));
            SetGauge(null, null);
            SetText(tmp_effect, "");
        }
        else
        {
            SetText(tmp_level, Loc.Format("bestiary.level", state.level, data.MaxLevel));
            SetCount(CountText(data, state));
            SetGauge(data, state);
            SetText(tmp_effect, EffectText(data, state.level));
        }
        SetText(tmp_diary, DiaryText(data, state, VaccineRuntime.Cleared));
        RefreshResearch();
    }

    /// <summary>「にっき」の詳細。読めるページの数と、ページの文を出す。</summary>
    void RefreshJournalDetail()
    {
        bool found = JournalRuntime.Found;
        if (image_portrait != null)
        {
            image_portrait.sprite = Portrait(selectedId);
            image_portrait.enabled = image_portrait.sprite != null;
            image_portrait.preserveAspect = true;
            image_portrait.color = found ? Color.white : new Color(0f, 0f, 0f, 0.85f);
        }
        SetText(tmp_name, found ? NameOf(selectedId) : "???");
        int total = JournalRuntime.PageCount + (JournalRuntime.AfterUnlocked ? 1 : 0);
        SetText(tmp_level, found ? Loc.Format("journal.pages", JournalRuntime.UnlockedTotal, total) : "");
        SetText(tmp_diary, JournalRuntime.Text());
        RefreshResearch();
    }

    void RefreshResearch()
    {
        if (button_research == null) return;
        var data = BestiaryRuntime.Data(selectedId);
        var state = BestiaryRuntime.Get(selectedId);
        bool show = data != null && !data.boss && state.found;
        var target = obj_research != null ? obj_research : button_research.gameObject;
        if (target.activeSelf != show)
            target.SetActive(show);
        if (!show) return;

        // 研究しきったら、ボタンを隠して「研究完了」とだけ出す。
        var block = BestiaryRuntime.CheckResearch(selectedId);
        bool max = block == BestiaryResearchBlock.MaxLevel;
        SetText(tmp_research, Loc.Text(max ? "bestiary.research.max" : "bestiary.research"));
        if (button_research.gameObject.activeSelf == max)
        {
            // 押した直後に隠れると、カーソルが離れた通知が来ない。次に出したときに枠が残らないよう、先に消す。
            if (max)
                button_research.Set_StateInit();
            button_research.gameObject.SetActive(!max);
        }
        if (max) return;

        // 押せない状態にすると鍵の絵で値段が隠れるので、ボタンはいつも押せるままにする。
        // 研究できないときは文字の色で知らせ、押したらエラー音を鳴らす（OnClickResearch）。
        ShowCost(data, state.level + 1);
        if (tmp_cost != null)
            tmp_cost.color = block == BestiaryResearchBlock.None ? ResearchReady : ResearchShort;
    }

    /// <summary>必要な資源の数と、その資源のアイコンを出す。位置はプレハブの配置のまま使う。</summary>
    void ShowCost(BestiaryData data, int level)
    {
        SetText(tmp_cost, StaticManager.Get_BigintegerToString(data.Cost(level)));
        var resources = SOLoader.ResourceData;
        var resource = resources != null ? resources.GetResourceData(data.costResource) : null;
        var icon = resource != null ? resource.icon : null;
        if (image_researchCost == null) return;
        image_researchCost.sprite = icon;
        image_researchCost.enabled = icon != null;
    }

    void OnClickResearch()
    {
        var data = BestiaryRuntime.Data(selectedId);
        if (!BestiaryRuntime.TryResearch(selectedId))
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }
        bool max = data != null && BestiaryRuntime.LevelOf(selectedId) >= data.MaxLevel;
        SoundManager.SE(max ? SEType.UI_PurchaseMax : SEType.UI_Purchase);
        RefreshAll();
    }

    static string CountText(BestiaryData data, BestiaryEntryState state)
    {
        string key = data.count == BestiaryCount.Hit ? "bestiary.count.hit" : "bestiary.count.kill";
        return Loc.Format(key, state.count.ToString("N0"));
    }

    /// <summary>倒した数（ボスは段とタイムの 2 行）を出す。欄の高さはプレハブの値を基本にし、入りきらないときだけ広げる。</summary>
    void SetCount(string text)
    {
        SetText(tmp_count, text);
        if (tmp_count == null || !tmp_count.TryGetComponent(out LayoutElement layout)) return;
        if (countHeight < 0f)
            countHeight = layout.preferredHeight;
        layout.preferredHeight = Mathf.Max(countHeight, tmp_count.preferredHeight);
    }

    /// <summary>次の研究までのゲージと「現在値 / 目標値」。data が null のときと、次の Lv がないときは隠す。条件を超えた分は、数字だけに出る。</summary>
    void SetGauge(BestiaryData data, BestiaryEntryState state)
    {
        bool show = data != null && state != null && state.level < data.MaxLevel;
        if (obj_gauge != null && obj_gauge.activeSelf != show)
            obj_gauge.SetActive(show);
        if (!show) return;

        long need = data.Requirement(state.level + 1);
        if (image_gauge != null)
            image_gauge.fillAmount = need > 0 ? Mathf.Clamp01((float)((double)state.count / need)) : 1f;
        SetText(tmp_gaugeTitle, Loc.Text("bestiary.nextLabel"));
        SetText(tmp_gaugeCount, state.count.ToString("N0") + " / " + need.ToString("N0"));
    }

    static string EffectText(BestiaryData data, int level)
    {
        string key = "bestiary.effect." + data.effect;
        var sb = new StringBuilder();
        sb.Append(Loc.Text("bestiary.effect.now")).Append("  ");
        sb.Append(Loc.Format(key, Percent(data.perLevel * level)));
        if (level < data.MaxLevel)
        {
            sb.Append('\n');
            sb.Append(Loc.Text("bestiary.effect.next")).Append("  ");
            sb.Append(Loc.Format(key, Percent(data.perLevel * (level + 1))));
        }
        return sb.ToString();
    }

    static string Percent(float value)
    {
        return (value * 100f).ToString("0.#");
    }

    static string BossRecord(BestiaryEntryState state)
    {
        if (state.bossStage < 0) return "";
        return Loc.Format("bestiary.boss.stage", state.bossStage) + "\n"
            + Loc.Format("bestiary.boss.time", state.bossSeconds.ToString("0.0"));
    }

    /// <summary>
    /// 観察日記。発見したときの日記に、研究 Lv の数だけ行を足していく。
    /// ワクチンを撒いたあとは、最後に「そのあと」の一行（bestiary.&lt;id&gt;.after）を足す。
    /// </summary>
    static string DiaryText(BestiaryData data, BestiaryEntryState state, bool withAfter)
    {
        var sb = new StringBuilder();
        int lines = data.boss ? 0 : Mathf.Min(state.level, data.MaxLevel);
        for (int i = 0; i <= lines; i++)
        {
            string line = Loc.Content("bestiary." + data.id + ".diary" + i, "");
            if (string.IsNullOrEmpty(line)) continue;
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append(line);
        }
        if (withAfter)
        {
            string after = Loc.Content("bestiary." + data.id + ".after", "");
            if (!string.IsNullOrEmpty(after))
            {
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("<b>").Append(Loc.Text("bestiary.afterTitle")).Append("</b>\n").Append(after);
            }
        }
        return sb.ToString();
    }

    static void SetVisible(Component target, bool visible)
    {
        if (target != null && target.gameObject.activeSelf != visible)
            target.gameObject.SetActive(visible);
    }

    static void SetText(TextMeshProUGUI label, string text)
    {
        if (label == null) return;
        Loc.UseFont(label);
        label.SetText(text);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 編集用。実際に出る文と同じ作りのダミーを、シーンの文字とカードに入れる（実行すると本物で上書きされる）。
    /// 詳細は、文が一番長くなる形（最初の雑魚の、最大の一つ手前の Lv。「そのあと」の一行つき）にする。
    /// </summary>
    [ContextMenu("編集用のダミーを入れる")]
    public void FillDummy()
    {
        var table = SOLoader.BestiaryData;
        var entries = table != null ? table.entries : null;
        if (entries == null) return;

        BestiaryData mob = null;
        var mobs = new List<BestiaryData>();
        var bosses = new List<BestiaryData>();
        foreach (var entry in entries)
        {
            if (entry == null) continue;
            if (entry.boss) bosses.Add(entry);
            else
            {
                mobs.Add(entry);
                if (mob == null && entry.MaxLevel > 0) mob = entry;
            }
        }
        if (mob == null) return;

        int level = Mathf.Max(1, mob.MaxLevel - 1);
        long now = mob.Requirement(level);
        long next = mob.Requirement(level + 1);
        var state = new BestiaryEntryState { id = mob.id, found = true, seen = true, level = level, count = now + (next - now) / 2 };

        var labels = new Object[] { tmp_mobTitle, tmp_bossTitle, tmp_name, tmp_level, tmp_count, tmp_gaugeTitle, tmp_gaugeCount, image_gauge, tmp_effect, tmp_diary, tmp_research, tmp_cost, image_portrait, image_researchCost };
        foreach (var label in labels)
            if (label != null) UnityEditor.Undo.RecordObject(label, "図鑑のダミー");

        if (tmp_mobTitle != null) SetText(tmp_mobTitle, Loc.Text("bestiary.section.mob"));
        if (tmp_bossTitle != null) SetText(tmp_bossTitle, Loc.Text("bestiary.section.boss"));
        if (image_portrait != null)
        {
            image_portrait.sprite = Portrait(mob.id);
            image_portrait.preserveAspect = true;
            image_portrait.color = Color.white;
        }
        SetText(tmp_name, NameOf(mob.id));
        SetText(tmp_level, Loc.Format("bestiary.level", state.level, mob.MaxLevel));
        SetText(tmp_count, CountText(mob, state));
        SetGauge(mob, state);
        SetText(tmp_effect, EffectText(mob, state.level));
        SetText(tmp_diary, DiaryText(mob, state, true));
        SetText(tmp_research, Loc.Text("bestiary.research"));
        if (tmp_cost != null)
            tmp_cost.color = ResearchReady;
        ShowCost(mob, state.level + 1);
        foreach (var label in labels)
        {
            if (label == null) continue;
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(label);
            UnityEditor.EditorUtility.SetDirty(label);
        }

        FillDummyCards(mobGrid, mobs);
        FillDummyCards(bossGrid, bosses);
    }

    /// <summary>仮置きのカードに、並び順どおりの敵を入れる。敵より多いカードは「???」（未発見）にする。</summary>
    static void FillDummyCards(RectTransform grid, List<BestiaryData> list)
    {
        if (grid == null) return;
        int index = 0;
        foreach (Transform child in grid)
        {
            var card = child.GetComponent<UI_BestiaryCard>();
            if (card == null) continue;
            var data = index < list.Count ? list[index] : null;
            int level = data != null && !data.boss ? Mathf.Clamp(index, 0, data.MaxLevel) : 0;
            card.EditorPreview(data, level);
            index++;
        }
    }
#endif
}
