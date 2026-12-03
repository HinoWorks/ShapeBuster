using System.Collections.Generic;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// アウトゲームの「わすれもの」タブ。左に物のカードと「次を調べる」ボタン、右に選んだ物の字とひとことを出す。
/// 図鑑の画面（UI_BestiaryManager）を複製した作りで、カードは図鑑のカード（UI_BestiaryCard）を使う。
/// 物は SO_ForgottenData の並び順。進み具合は ForgottenRuntime から読む。仕様は LevelDesign/TrueStory.md の 6 章。
/// 一覧の grid にプレハブで置いたカードは、編集用の仮置き。実行時にカードを作る前に消す。
/// </summary>
public class UI_ForgottenManager : MonoBehaviour
{
    [Header("一覧")]
    [SerializeField] RectTransform grid;
    [SerializeField] UI_BestiaryCard cardPrefab;
    [Tooltip("「研究所の奥　n / 10」")]
    [SerializeField] TextMeshProUGUI tmp_header;
    [SerializeField] ScrollRect scroll;
    [Tooltip("「次を調べる」のまとまり（文字とボタン）。資源を払って調べる物が残っていないときは、まとめて隠す")]
    [SerializeField] GameObject obj_search;
    [SerializeField] HButton button_search;
    [SerializeField] TextMeshProUGUI tmp_search;
    [Tooltip("払う資源の数")]
    [SerializeField] TextMeshProUGUI tmp_cost;
    [Tooltip("払う資源のアイコン")]
    [SerializeField] Image image_cost;
    [Tooltip("「最後の 1 つ：スキルをすべて覚えると開く」。最後の物が見つかったら隠す")]
    [SerializeField] TextMeshProUGUI tmp_lastHint;

    [Header("詳細")]
    [SerializeField] Image image_portrait;
    [SerializeField] TextMeshProUGUI tmp_name;
    [Tooltip("「n / 10」")]
    [SerializeField] TextMeshProUGUI tmp_index;
    [Tooltip("物に書いてある字・声の枠（紙の色）。字の無い物では隠す")]
    [SerializeField] GameObject obj_paper;
    [SerializeField] TextMeshProUGUI tmp_text;
    [Tooltip("主人公のひとこと")]
    [SerializeField] TextMeshProUGUI tmp_comment;
    [Tooltip("ひとことのスクロール。物を選び直したら一番上に戻す")]
    [SerializeField] ScrollRect commentScroll;

    // 資源は変換などで増えるので、ボタンの状態をこの間隔で見直す。
    const float RefreshInterval = 0.5f;
    // 値段の文字の色。調べられる／資源が足りない。
    static readonly Color CostReady = Color.black;
    static readonly Color CostShort = new Color(0.75f, 0.1f, 0.1f, 1f);

    readonly List<UI_BestiaryCard> cards = new();
    static readonly Dictionary<int, Sprite> portraits = new();
    int selectedIndex = -1;
    bool inited;
    float refreshWait;

    static string Key(int index, string part)
    {
        var item = ForgottenRuntime.Item(index);
        return "forgotten." + (item != null ? item.id : index + 1) + "." + part;
    }

    static Sprite Portrait(int index)
    {
        var item = ForgottenRuntime.Item(index);
        int id = item != null ? item.id : index + 1;
        if (!portraits.TryGetValue(id, out var sprite))
        {
            sprite = Resources.Load<Sprite>(ForgottenRuntime.PortraitPath + id);
            portraits[id] = sprite;
        }
        return sprite;
    }

    public void Init_Once()
    {
        if (inited) return;
        inited = true;

        BuildCards();
        if (button_search != null)
        {
            // 調べられたかどうかで音を変えるので、ボタンの押した音は鳴らさない。
            button_search.ClickSE = SEType.None;
            button_search.onClick.AddListener(OnClickSearch);
        }
        ForgottenRuntime.Changed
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
        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;
        // 開いたときは、最後に見つけた物を出す。
        Select(ForgottenRuntime.FoundCount - 1);
    }

    void Update()
    {
        refreshWait -= Time.unscaledDeltaTime;
        if (refreshWait > 0f) return;
        refreshWait = RefreshInterval;
        RefreshSearch();
        RefreshCards();
    }

    void BuildCards()
    {
        if (grid == null || cardPrefab == null) return;
        // プレハブに仮置きしたカード（編集用）は消してから作る。
        for (int i = grid.childCount - 1; i >= 0; i--)
        {
            var child = grid.GetChild(i);
            if (child.GetComponent<UI_BestiaryCard>() == null) continue;
            // 同じフレームのうちにレイアウトから外すため、親から外してから消す。
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
        for (int i = 0; i < ForgottenRuntime.Count; i++)
        {
            var card = Instantiate(cardPrefab, grid);
            card.gameObject.SetActive(true);
            card.name = "card_" + (i + 1);
            card.Setup(i, Portrait(i), OnClickCard);
            cards.Add(card);
        }
    }

    void OnClickCard(int index)
    {
        // まだ見つけていない物は開けない。
        if (index >= ForgottenRuntime.FoundCount) return;
        Select(index);
    }

    void Select(int index)
    {
        selectedIndex = Mathf.Clamp(index, -1, ForgottenRuntime.FoundCount - 1);
        // 詳細を開いたら「NEW」の印を消す。
        if (selectedIndex >= 0)
            ForgottenRuntime.MarkSeen(selectedIndex);
        RefreshAll();
        if (commentScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            commentScroll.verticalNormalizedPosition = 1f;
        }
    }

    void RefreshAll()
    {
        SetText(tmp_header, Loc.Format("forgotten.header", ForgottenRuntime.FoundCount, ForgottenRuntime.Count));
        RefreshCards();
        RefreshDetail();
        RefreshSearch();
    }

    void RefreshCards()
    {
        int found = ForgottenRuntime.FoundCount;
        bool canSearch = ForgottenRuntime.CanSearch();
        string unknown = Loc.Text("forgotten.unknown");
        for (int i = 0; i < cards.Count; i++)
        {
            bool revealed = i < found;
            cards[i].Show(
                revealed ? Loc.Text(Key(i, "name")) : unknown,
                revealed,
                ForgottenRuntime.IsUnseen(i),
                i == found && canSearch,
                i == selectedIndex);
        }
    }

    void RefreshDetail()
    {
        bool found = selectedIndex >= 0;
        if (image_portrait != null)
        {
            image_portrait.sprite = found ? Portrait(selectedIndex) : null;
            image_portrait.enabled = image_portrait.sprite != null;
            image_portrait.preserveAspect = true;
        }
        SetText(tmp_name, found ? Loc.Text(Key(selectedIndex, "name")) : Loc.Text("forgotten.unknown"));
        SetText(tmp_index, found ? (selectedIndex + 1) + " / " + ForgottenRuntime.Count : "");

        string text = found ? Loc.Content(Key(selectedIndex, "text"), "") : "";
        if (obj_paper != null && obj_paper.activeSelf != !string.IsNullOrEmpty(text))
            obj_paper.SetActive(!string.IsNullOrEmpty(text));
        SetText(tmp_text, text);
        // ひとことの無い物（黒こげの部屋など）は、空の枠を出さない。
        string comment = found ? Loc.Content(Key(selectedIndex, "comment"), "") : "";
        SetText(tmp_comment, comment);
        if (commentScroll != null && commentScroll.gameObject.activeSelf == string.IsNullOrEmpty(comment))
            commentScroll.gameObject.SetActive(!string.IsNullOrEmpty(comment));
    }

    /// <summary>「次を調べる」のボタンと、最後の物の案内。</summary>
    void RefreshSearch()
    {
        var next = ForgottenRuntime.NextItem;
        bool show = next != null && next.condition == ForgottenCondition.Cost && next.cost > 0;
        if (obj_search != null && obj_search.activeSelf != show)
        {
            // 押した直後に隠れると、カーソルが離れた通知が来ない。次に出したときに枠が残らないよう、先に消す。
            if (!show && button_search != null)
                button_search.Set_StateInit();
            obj_search.SetActive(show);
        }
        if (show)
        {
            SetText(tmp_search, Loc.Text("forgotten.search"));
            SetText(tmp_cost, StaticManager.Get_BigintegerToString(next.cost));
            if (tmp_cost != null)
                tmp_cost.color = ForgottenRuntime.CanSearch() ? CostReady : CostShort;
            var resources = SOLoader.ResourceData;
            var resource = resources != null ? resources.GetResourceData(next.costResource) : null;
            var icon = resource != null ? resource.icon : null;
            if (image_cost != null)
            {
                image_cost.sprite = icon;
                image_cost.enabled = icon != null;
            }
        }

        // 最後の物（スキルをすべて取ると開く）が残っているあいだは、案内を出しておく。
        bool hint = false;
        for (int i = ForgottenRuntime.FoundCount; i < ForgottenRuntime.Count; i++)
        {
            var item = ForgottenRuntime.Item(i);
            if (item != null && item.condition == ForgottenCondition.AllSkills) { hint = true; break; }
        }
        if (tmp_lastHint != null)
        {
            if (tmp_lastHint.gameObject.activeSelf != hint)
                tmp_lastHint.gameObject.SetActive(hint);
            if (hint)
                SetText(tmp_lastHint, Loc.Text("forgotten.lastHint"));
        }
    }

    void OnClickSearch()
    {
        int index = ForgottenRuntime.FoundCount;
        if (!ForgottenRuntime.TrySearch())
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }
        SoundManager.SE(SEType.UI_Purchase);
        // 見つけた物を右に出す。
        Select(index);
    }

    static void SetText(TextMeshProUGUI label, string text)
    {
        if (label == null) return;
        Loc.UseFont(label);
        label.SetText(text);
    }
}
