using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面の、結末の分岐による小さな変化（LevelDesign/TrueStory.md の 11 章「タイトルの見た目」）。
/// - 思い出したあと（バッドエンドのあとも）：画面にひびが 1 本残る（BGM を流さないのは SoundManager）。
/// - トゥルーエンドのあと：緑のしずくの印の隣に、小さなボールの印。
/// - どちらかの結末を見たあと：「選んだ日に戻る」ボタン。
/// UI_TItleManager が Awake で付ける。飾りはタイトルの Canvas の子に実行時に作るので、タイトルと一緒に出たり消えたりする。
/// </summary>
public class UI_EndingTitle : MonoBehaviour
{
    // ひびの起点（1920×1080 の画面の中で。タイトルの文字にかからない右上）。
    static readonly Vector2 CrackOrigin = new Vector2(560f, 300f);
    const int CrackSeed = 1991;

    RectTransform crackLayer;
    GameObject ballMark;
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
        if (ballMark != null) ballMark.SetActive(EndingRuntime.Route == EndingRoute.Forget && EndingRuntime.TrueSeen);
        if (restoreButton != null) restoreButton.gameObject.SetActive(EndingRuntime.CanRestore);
    }

    void Build()
    {
        if (built) return;
        built = true;
        BuildCrack();
        BuildBallMark();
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

    #region -- ボールの印 --
    void BuildBallMark()
    {
        var mark = transform.Find("obj_vaccineMark") as RectTransform;
        var go = new GameObject("ending_ballMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(46f, 46f);
        // しずくの印の左隣。
        rect.anchoredPosition = mark != null ? mark.anchoredPosition + new Vector2(-84f, 4f) : new Vector2(-124f, 32f);
        var image = go.GetComponent<Image>();
        image.sprite = BallSprite();
        image.raycastTarget = false;
        ballMark = go;
    }

    static Sprite ballSprite;

    /// <summary>白いボールに、赤い縫い目を 2 本。画像を持たないので、起動中に一度だけ作る。</summary>
    static Sprite BallSprite()
    {
        if (ballSprite != null) return ballSprite;
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        float r = size * 0.5f - 1f;
        var center = new Vector2(size * 0.5f, size * 0.5f);
        var white = new Color(0.96f, 0.95f, 0.9f, 1f);
        var shade = new Color(0.8f, 0.79f, 0.74f, 1f);
        var seam = new Color(0.85f, 0.25f, 0.22f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Vector2.Distance(p, center);
                if (d > r)
                {
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    continue;
                }
                var c = (p.x + p.y < size * 0.75f) ? shade : white;
                // 左右に弧を描く縫い目。
                float left = Mathf.Abs(Vector2.Distance(p, new Vector2(-size * 0.35f, size * 0.5f)) - size * 0.62f);
                float right = Mathf.Abs(Vector2.Distance(p, new Vector2(size * 1.35f, size * 0.5f)) - size * 0.62f);
                if (left < 0.9f || right < 0.9f) c = seam;
                texture.SetPixel(x, y, c);
            }
        }
        texture.Apply();
        ballSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return ballSprite;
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
        if (restoreLabel != null)
            restoreLabel.SetText(Loc.Content("ending.restore", "選んだ日に戻る"));
    }

    void OnDestroy()
    {
        Loc.Changed -= SetRestoreLabel;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        ballSprite = null;
    }
}
