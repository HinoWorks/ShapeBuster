using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面の、結末の分岐による小さな変化（LevelDesign/TrueStory.md の 11 章「タイトルの見た目」）。
/// - 思い出したあと（バッドエンドのあとも）：画面にひびが 1 本残る（BGM を流さないのは SoundManager）。
/// - トゥルーエンドのあと：緑のしずくの印の隣に、小さな閉じた目の印（9990 のアイコンと同じ形）。
/// - どちらかの結末を見たあと：「選んだ日に戻る」ボタン。
/// UI_TItleManager が Awake で付ける。飾りはタイトルの Canvas の子に実行時に作るので、タイトルと一緒に出たり消えたりする。
/// </summary>
public class UI_EndingTitle : MonoBehaviour
{
    // ひびの起点（1920×1080 の画面の中で。タイトルの文字にかからない右上）。
    static readonly Vector2 CrackOrigin = new Vector2(560f, 300f);
    const int CrackSeed = 1991;

    RectTransform crackLayer;
    GameObject eyeMark;
    HButton restoreButton;
    bool built;

    void Awake()
    {
        EndingRuntime.Changed.Subscribe(_ => Refresh()).AddTo(this);
        GameEvent.GameState.SetGameState.Subscribe(_ => Refresh()).AddTo(this);
    }

    void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        Build();
        bool remembered = EndingRuntime.Remembered;
        if (crackLayer != null) crackLayer.gameObject.SetActive(remembered);
        if (eyeMark != null) eyeMark.SetActive(EndingRuntime.Route == EndingRoute.Forget && EndingRuntime.TrueSeen);
        if (restoreButton != null) restoreButton.gameObject.SetActive(EndingRuntime.CanRestore);
    }

    void Build()
    {
        if (built) return;
        built = true;
        BuildCrack();
        BuildEyeMark();
        BuildRestoreButton();
    }

    #region -- ひび --
    void BuildCrack()
    {
        var go = new GameObject("ending_crack", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        crackLayer = (RectTransform)go.transform;
        EndingFlow.Stretch(crackLayer);
        // ボタンより後ろ、背景より前。
        var back = transform.Find("back");
        crackLayer.SetSiblingIndex(back != null ? back.GetSiblingIndex() + 1 : 0);

        var random = new System.Random(CrackSeed);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        // 1 本の長いひびと、そこから出る短い枝。
        Vector2 p = CrackOrigin;
        float angle = 200f;
        for (int i = 0; i < 9; i++)
        {
            float seg = R(60f, 130f);
            angle += R(-26f, 26f);
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var next = p + dir * seg;
            Line(crackLayer, p, next, 5f, new Color(0f, 0f, 0f, 0.45f));
            Line(crackLayer, p, next, 3f, new Color(1f, 1f, 1f, 0.75f));
            if (random.NextDouble() < 0.45)
            {
                float b = angle + R(35f, 65f) * (random.NextDouble() < 0.5 ? -1f : 1f);
                var bdir = new Vector2(Mathf.Cos(b * Mathf.Deg2Rad), Mathf.Sin(b * Mathf.Deg2Rad));
                Line(crackLayer, next, next + bdir * R(30f, 70f), 2f, new Color(1f, 1f, 1f, 0.6f));
            }
            p = next;
        }
        // 起点の反対側にも、短く。
        p = CrackOrigin;
        angle = 30f;
        for (int i = 0; i < 3; i++)
        {
            float seg = R(40f, 90f);
            angle += R(-30f, 30f);
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var next = p + dir * seg;
            Line(crackLayer, p, next, 4f, new Color(0f, 0f, 0f, 0.45f));
            Line(crackLayer, p, next, 2.5f, new Color(1f, 1f, 1f, 0.7f));
            p = next;
        }
    }

    static void Line(RectTransform layer, Vector2 a, Vector2 b, float width, Color color)
    {
        var go = new GameObject("crack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(layer, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        var d = b - a;
        rect.anchoredPosition = a;
        rect.sizeDelta = new Vector2(d.magnitude, width);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }
    #endregion

    #region -- 閉じた目の印 --
    void BuildEyeMark()
    {
        var mark = transform.Find("obj_vaccineMark") as RectTransform;
        var go = new GameObject("ending_eyeMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        // しずくの印（右下を基準に置いてある）の左隣に、同じ高さでそろえる。
        rect.pivot = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(80f, 80f);
        rect.anchoredPosition = mark != null
            ? mark.anchoredPosition + new Vector2(-mark.sizeDelta.x - 20f, (mark.sizeDelta.y - 80f) * 0.5f)
            : new Vector2(-132f, 36f);
        var image = go.GetComponent<Image>();
        image.sprite = EyeSprite();
        image.raycastTarget = false;
        eyeMark = go;
    }

    static Sprite eyeSprite;

    /// <summary>
    /// 9990「思い出さない」のアイコンと同じ、閉じた目（IconGen/skill_icons.py の icon_9990）。
    /// タイトルは黒い背景なので、線を明るいクリーム色にして、輪郭は付けない。画像を持たず、起動中に一度だけ作る。
    /// </summary>
    static Sprite EyeSprite()
    {
        if (eyeSprite != null) return eyeSprite;
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        var clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, clear);

        var lid = new Color(0.96f, 0.93f, 0.86f, 1f);
        var cheek = new Color(1f, 0.69f, 0.73f, 1f);
        var glow = new Color(1f, 0.98f, 0.86f, 1f);
        // 上から数えた座標で塗る（Texture2D は下から数えるので反転する）。
        void Put(int x, int y, Color c)
        {
            if (x >= 0 && x < size && y >= 0 && y < size)
                texture.SetPixel(x, size - 1 - y, c);
        }

        const float cx = 16f, top = 13f, half = 11f, depth = 4.5f;
        var seam = new int[size];
        for (int x = 5; x <= 27; x++)
        {
            float t = (x + 0.5f - cx) / half;
            seam[x] = Mathf.RoundToInt(top + depth * (1f - t * t));
            Put(x, seam[x], lid);
            Put(x, seam[x] + 1, lid);
        }
        // まつ毛（弧から下へ、外向きに少し開く）
        foreach (var (x0, lean) in new[] { (10, -1), (16, 0), (22, 1) })
        {
            int y0 = seam[x0] + 2;
            Put(x0, y0, lid);
            Put(x0 + lean, y0 + 1, lid);
        }
        // ほお
        Put(6, 22, cheek); Put(7, 22, cheek); Put(25, 22, cheek); Put(26, 22, cheek);
        // 小さなきらめき
        Put(27, 6, glow); Put(26, 6, glow); Put(28, 6, glow); Put(27, 5, glow); Put(27, 7, glow);

        texture.Apply();
        eyeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return eyeSprite;
    }
    #endregion

    #region -- 選んだ日に戻る --
    void BuildRestoreButton()
    {
        var exit = transform.Find("button_exit");
        if (exit == null) return;
        var go = Instantiate(exit.gameObject, transform);
        go.name = "button_restoreChoice";
        var rect = (RectTransform)go.transform;
        var exitRect = (RectTransform)exit;
        rect.anchoredPosition = exitRect.anchoredPosition + new Vector2(0f, -110f);

        // 複製元の文言の差し替えとクリックを外して、こちらのものにする。
        foreach (var localized in go.GetComponentsInChildren<UI_LocalizedText>(true))
            Destroy(localized);
        restoreLabel = go.GetComponentInChildren<TextMeshProUGUI>(true);
        SetRestoreLabel(Loc.Language);
        Loc.Changed += SetRestoreLabel;

        restoreButton = go.GetComponent<HButton>();
        if (restoreButton != null)
        {
            restoreButton.onClick = new Button.ButtonClickedEvent();
            restoreButton.onClick.AddListener(() => EndingFlow.RequestRestore(Refresh));
        }
        go.SetActive(false);
    }
    #endregion

    TextMeshProUGUI restoreLabel;

    void SetRestoreLabel(GameLanguage _)
    {
        if (restoreLabel == null) return;
        // 複製元の「終了」と同じく、言語に合わせてフォントも替える（替えないと、英語のフォントに日本語が入って四角になる）。
        Loc.UseFont(restoreLabel);
        restoreLabel.SetText(Loc.Content("ending.restore", "選んだ日に戻る"));
    }

    void OnDestroy()
    {
        Loc.Changed -= SetRestoreLabel;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        eyeSprite = null;
    }
}
