using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ワクチンを撒いたあと、アウトゲーム全体に重ねる演出。どのタブでも出る。
/// - 淡い緑の光の粒が、ゆっくり揺れながら昇る（インゲームの左右の帯と同じ、明るい雰囲気）。
/// - 画面のふちが、うっすら緑に光って、ゆっくり明るさが変わる。
/// 文字が読めるように薄くする。クリックは受けない。
/// 毎フレーム動かすので、専用の Canvas に分けて、ほかの UI を作り直させない。粒とふちはコードで作る。
/// </summary>
[RequireComponent(typeof(Canvas))]
public class UI_CuredEffect : MonoBehaviour
{
    [Tooltip("ぼんやり光る粒の絵（ui_vaccine_glow）。空なら四角い粒だけになる")]
    [SerializeField] Sprite glowSprite;
    [SerializeField, Range(0, 100)] int moteCount = 44;
    [Tooltip("ぼんやり光る丸の大きさ（最小・最大。UI の単位）。この間でランダムに決まる")]
    [SerializeField] Vector2 softSize = new Vector2(30f, 64f);
    [Tooltip("四角いドットの大きさ（UI の単位）。粒ごとに、この中から 1 つ選ぶ。同じ数を並べると、その大きさが出やすくなる")]
    [SerializeField] float[] dotSizes = { 4f, 8f };
    [Tooltip("粒が昇る速さ（UI の単位/秒）")]
    [SerializeField] Vector2 riseSpeed = new Vector2(22f, 55f);
    [Tooltip("粒が左右に揺れる幅（UI の単位）")]
    [SerializeField] float swayWidth = 26f;
    [SerializeField] Color moteColor = new Color(0.6f, 1f, 0.7f, 0.55f);
    [Tooltip("ふちの光。A は一番明るいときの濃さ")]
    [SerializeField] Color edgeColor = new Color(0.35f, 1f, 0.55f, 0.05f);
    [Tooltip("出るときに、だんだん濃くなる秒数")]
    [SerializeField] float fadeInTime = 1.2f;

    const int EdgeTexW = 96;
    const int EdgeTexH = 54;

    class Mote
    {
        public Image image;
        public bool soft;
        public float x;
        public float y;
        public float speed;
        public float phase;
        public float alpha;
        public float sizeRoll; // 大きさを決める乱数（0〜1）
    }

    Canvas canvas;
    Canvas screen;
    Mote[] motes;
    Image edge;
    Texture2D edgeTexture;
    Sprite edgeSprite;
    float level;

    void Awake()
    {
        canvas = GetComponent<Canvas>();
        canvas.enabled = false;
        if (transform.parent != null)
            screen = transform.parent.GetComponentInParent<Canvas>();
    }

    void OnDestroy()
    {
        if (edgeSprite != null) Destroy(edgeSprite);
        if (edgeTexture != null) Destroy(edgeTexture);
    }

    void Update()
    {
        bool show = VaccineRuntime.Cleared && screen != null && screen.enabled;
        if (canvas.enabled != show)
        {
            canvas.enabled = show;
            level = 0f;
            if (show) Build();
        }
        if (!show) return;

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        level = Mathf.MoveTowards(level, 1f, dt / Mathf.Max(0.01f, fadeInTime));

        var edgeNow = edgeColor;
        edgeNow.a *= level * (0.7f + 0.3f * Mathf.Sin(t * 0.9f));
        edge.color = edgeNow;

        var size = ((RectTransform)transform).rect.size;
        foreach (var mote in motes)
        {
            mote.y += mote.speed * dt / Mathf.Max(1f, size.y);
            if (mote.y > 1f) Reset(mote, 0f);
            mote.image.rectTransform.anchoredPosition = new Vector2(
                mote.x * size.x + Mathf.Sin(t * 0.7f + mote.phase) * swayWidth,
                mote.y * size.y);

            // 下で現れ、上で消える。途中は、粒ごとにずらして瞬く。
            float fade = Mathf.Clamp01(mote.y / 0.12f) * Mathf.Clamp01((1f - mote.y) / 0.3f);
            float twinkle = 0.65f + 0.35f * Mathf.Sin(t * 1.8f + mote.phase * 3f);
            var c = moteColor;
            c.a *= level * fade * twinkle * mote.alpha;
            mote.image.color = c;

            // インスペクターで変えた大きさが、すぐ反映されるようにする。
            float moteSize = SizeOf(mote);
            var rect = mote.image.rectTransform;
            if (rect.sizeDelta.x != moteSize)
                rect.sizeDelta = new Vector2(moteSize, moteSize);
        }
    }

    float SizeOf(Mote mote)
    {
        if (mote.soft) return Mathf.Max(0f, Mathf.Lerp(softSize.x, softSize.y, mote.sizeRoll));
        if (dotSizes == null || dotSizes.Length == 0) return 0f;
        int index = Mathf.Min((int)(mote.sizeRoll * dotSizes.Length), dotSizes.Length - 1);
        return Mathf.Max(0f, dotSizes[index]);
    }

    void Build()
    {
        if (motes != null) return;

        edge = MakeImage("edge");
        var edgeRect = edge.rectTransform;
        edgeRect.anchorMin = Vector2.zero;
        edgeRect.anchorMax = Vector2.one;
        edgeRect.offsetMin = Vector2.zero;
        edgeRect.offsetMax = Vector2.zero;
        edge.sprite = EdgeSprite();

        motes = new Mote[moteCount];
        for (int i = 0; i < motes.Length; i++)
        {
            var mote = new Mote { image = MakeImage("mote"), soft = glowSprite != null && i % 3 == 0 };
            var rt = mote.image.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            if (mote.soft) mote.image.sprite = glowSprite;
            // はじめから画面全体に散らしておく。
            Reset(mote, Random.value);
            motes[i] = mote;
        }
    }

    void Reset(Mote mote, float y)
    {
        mote.x = Random.value;
        mote.y = y;
        mote.phase = Random.Range(0f, Mathf.PI * 2f);
        mote.speed = Random.Range(riseSpeed.x, riseSpeed.y);
        mote.alpha = mote.soft ? Random.Range(0.4f, 0.8f) : Random.Range(0.5f, 1f);
        mote.sizeRoll = Random.value;
    }

    Image MakeImage(string objectName)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = Color.clear;
        return image;
    }

    /// <summary>ふちほど濃く、内側は透明な絵。</summary>
    Sprite EdgeSprite()
    {
        edgeTexture = new Texture2D(EdgeTexW, EdgeTexH, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        var pixels = new Color[EdgeTexW * EdgeTexH];
        const float width = EdgeTexH * 0.3f;
        for (int y = 0; y < EdgeTexH; y++)
        {
            for (int x = 0; x < EdgeTexW; x++)
            {
                float dx = Mathf.Clamp01(1f - Mathf.Min(x, EdgeTexW - 1 - x) / width);
                float dy = Mathf.Clamp01(1f - Mathf.Min(y, EdgeTexH - 1 - y) / width);
                // 縦と横のふちを重ねる（角が急に濃くならないようにする）。
                float a = 1f - (1f - dx * dx) * (1f - dy * dy);
                pixels[y * EdgeTexW + x] = new Color(1f, 1f, 1f, a);
            }
        }
        edgeTexture.SetPixels(pixels);
        edgeTexture.Apply();
        edgeSprite = Sprite.Create(edgeTexture, new Rect(0, 0, EdgeTexW, EdgeTexH), new Vector2(0.5f, 0.5f), 100f);
        return edgeSprite;
    }
}
