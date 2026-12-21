using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面の、結末の分岐による小さな変化（LevelDesign/TrueStory.md の 11 章「タイトルの見た目」）。
/// - 思い出したあと（バッドエンドのあとも）：画面にひびが 3 本残り、緑のしずくの印の隣に、見開いた目の印（9991 のアイコンと同じ形）。
///   BGM を流さないのは SoundManager。
/// - トゥルーエンドのあと：緑のしずくの印の隣に、小さな閉じた目の印（9990 のアイコンと同じ形）。
/// - どちらかの結末を見たあと：「選んだ日に戻る」ボタン。
/// UI_TItleManager が Awake で付ける。飾りはタイトルの Canvas の子に実行時に作るので、タイトルと一緒に出たり消えたりする。
/// </summary>
public class UI_EndingTitle : MonoBehaviour
{
    /// <summary>ひび 1 本分の決まり。起点は 1920×1080 の画面の中心からの位置。</summary>
    struct CrackDef
    {
        public Vector2 origin;
        public float angle;      // 長いほうへ伸びる向き（度）
        public int segments;     // 長いほうの節の数
        public float backAngle;  // 起点の反対側へ伸びる向き（度）
        public int backSegments;
        public int seed;
        public float scale;      // 太さの倍率（後から足した 2 本は少し細い）
        public CrackDef(Vector2 origin, float angle, int segments, float backAngle, int backSegments, int seed, float scale)
        {
            this.origin = origin; this.angle = angle; this.segments = segments;
            this.backAngle = backAngle; this.backSegments = backSegments; this.seed = seed; this.scale = scale;
        }
    }

    // ひびは 3 本。タイトルの文字（中央の上）、ボタン（中央の縦の列）、右下の印にかからない所から出す。
    static readonly CrackDef[] Cracks =
    {
        new CrackDef(new Vector2(560f, 300f), 200f, 9, 30f, 3, 1991, 1f),       // 右上から左へ長く（落ちる直前に割れた跡）
        new CrackDef(new Vector2(-760f, 380f), 285f, 6, 105f, 2, 2207, 0.85f),  // 左上から下へ
        new CrackDef(new Vector2(800f, -170f), 165f, 4, -15f, 2, 3301, 0.85f),  // 右のはしから左へ
    };

    RectTransform crackLayer;
    GameObject eyeMark;
    GameObject openEyeMark;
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
        if (openEyeMark != null) openEyeMark.SetActive(remembered);
        if (restoreButton != null) restoreButton.gameObject.SetActive(EndingRuntime.CanRestore);
    }

    void Build()
    {
        if (built) return;
        built = true;
        BuildCrack();
        eyeMark = BuildMark("ending_eyeMark", EyeSprite());
        openEyeMark = BuildMark("ending_openEyeMark", OpenEyeSprite());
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

        foreach (var def in Cracks)
            DrawCrack(def);
    }

    void DrawCrack(CrackDef def)
    {
        var random = new System.Random(def.seed);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        float w = def.scale;
        // 1 本の長いひびと、そこから出る短い枝。
        Vector2 p = def.origin;
        float angle = def.angle;
        for (int i = 0; i < def.segments; i++)
        {
            float seg = R(60f, 130f);
            angle += R(-26f, 26f);
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var next = p + dir * seg;
            Line(crackLayer, p, next, 5f * w, new Color(0f, 0f, 0f, 0.45f));
            Line(crackLayer, p, next, 3f * w, new Color(1f, 1f, 1f, 0.75f));
            if (random.NextDouble() < 0.45)
            {
                float b = angle + R(35f, 65f) * (random.NextDouble() < 0.5 ? -1f : 1f);
                var bdir = new Vector2(Mathf.Cos(b * Mathf.Deg2Rad), Mathf.Sin(b * Mathf.Deg2Rad));
                Line(crackLayer, next, next + bdir * R(30f, 70f), 2f * w, new Color(1f, 1f, 1f, 0.6f));
            }
            p = next;
        }
        // 起点の反対側にも、短く。
        p = def.origin;
        angle = def.backAngle;
        for (int i = 0; i < def.backSegments; i++)
        {
            float seg = R(40f, 90f);
            angle += R(-30f, 30f);
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var next = p + dir * seg;
            Line(crackLayer, p, next, 4f * w, new Color(0f, 0f, 0f, 0.45f));
            Line(crackLayer, p, next, 2.5f * w, new Color(1f, 1f, 1f, 0.7f));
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

    #region -- 目の印 --
    /// <summary>しずくの印の左隣に置く、目の印。閉じた目と見開いた目は同じ場所で、同時には出ない。</summary>
    GameObject BuildMark(string name, Sprite sprite)
    {
        var mark = transform.Find("obj_vaccineMark") as RectTransform;
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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
        image.sprite = sprite;
        image.raycastTarget = false;
        return go;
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

    static Sprite openEyeSprite;

    /// <summary>
    /// 9991「思い出す」のアイコンと同じ、見開いた目（IconGen/skill_icons.py の icon_9991）。
    /// 赤い瞳にひびが走り、白目に赤いすじ。タイトルは黒い背景なので、上まぶたの線は閉じた目と同じクリーム色にして、輪郭は付けない。
    /// </summary>
    static Sprite OpenEyeSprite()
    {
        if (openEyeSprite != null) return openEyeSprite;
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        var clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, clear);

        Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);
        var white = C(238, 234, 240);
        var whiteShade = C(206, 198, 212);
        var vein = C(226, 150, 160);
        var red = C(222, 58, 58);
        var redHi = C(255, 140, 120);
        var redDeep = C(150, 30, 40);
        var pupil = C(36, 10, 18);
        var crack = C(28, 22, 32);
        var lid = new Color(0.96f, 0.93f, 0.86f, 1f);
        void Put(int x, int y, Color c)
        {
            if (x >= 0 && x < size && y >= 0 && y < size)
                texture.SetPixel(x, size - 1 - y, c);
        }

        const float cx = 16f, cy = 16.5f, rx = 12.5f, ry = 7.5f;
        // 白目
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                    Put(x, y, dy < 0.35f ? white : whiteShade);
            }
        // 白目の赤いすじ（左右の端から）
        foreach (var (x, y) in new[] { (6, 16), (7, 16), (8, 15), (7, 18), (8, 18), (25, 15), (24, 16), (25, 18), (24, 18), (23, 19) })
            Put(x, y, vein);
        // 瞳
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                if (d > 5.6f) continue;
                float light = (x + 0.5f - cx) + (y + 0.5f - cy);
                Put(x, y, d <= 2.3f ? pupil : light > 4f ? redDeep : red);
            }
        Put(13, 13, redHi); Put(14, 13, redHi); Put(13, 14, redHi);
        // 瞳のひび（右上から左下へ。枝が 1 本）
        foreach (var (x, y) in new[] { (21, 11), (20, 12), (19, 13), (19, 14), (18, 15), (17, 16), (16, 17), (16, 18), (15, 19), (14, 20), (13, 21), (20, 15), (21, 16), (22, 16) })
            Put(x, y, crack);
        // 上まぶたの太い線
        for (int x = 4; x < 29; x++)
        {
            float t = (x + 0.5f - cx) / rx;
            int y = Mathf.RoundToInt(cy - ry * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)));
            Put(x, y, lid);
            Put(x, y - 1, lid);
        }

        texture.Apply();
        openEyeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return openEyeSprite;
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
