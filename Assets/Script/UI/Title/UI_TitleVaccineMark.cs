using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトルの右下に出る、ワクチンのフラスコの印（ワクチンを撒いたあとだけ。出し入れは UI_TItleManager）。
/// - フラスコ：ゆらゆら傾き、上下に浮き、ときどき弾む（弾むときに光も強くなる）。
/// - 光：後ろと手前の 2 枚が、ゆっくり脈打つ。
/// - 粒：フラスコの口から、光る粒が昇る（コードで作る）。
/// </summary>
public class UI_TitleVaccineMark : MonoBehaviour
{
    [Tooltip("フラスコの絵。pivot は下の真ん中")]
    [SerializeField] RectTransform icon;
    [Tooltip("フラスコの後ろの光")]
    [SerializeField] Image glowBack;
    [Tooltip("フラスコの手前の光。重ねて、フラスコ自体を明るく見せる")]
    [SerializeField] Image glowFront;
    [SerializeField] Color backColor = new Color(0.4f, 1f, 0.58f, 0.75f);
    [SerializeField] Color frontColor = new Color(0.8f, 1f, 0.86f, 0.4f);
    [Tooltip("傾く角度（度）")]
    [SerializeField] float swayAngle = 6f;
    [Tooltip("浮き沈みの高さ（UI の単位）")]
    [SerializeField] float floatHeight = 5f;
    [Tooltip("弾む間隔（秒）")]
    [SerializeField] float hopInterval = 3.5f;
    [SerializeField] Color moteColor = new Color(0.7f, 1f, 0.78f, 1f);

    const float HopTime = 0.7f;
    const float HopSquash = 0.16f;
    const int MoteCount = 6;
    const float MoteLife = 2.2f;
    const float MoteRise = 80f;

    Image[] motes;
    Vector2 iconHome;
    float startTime;
    bool ready;

    void OnEnable()
    {
        if (icon == null) return;
        if (!ready)
        {
            ready = true;
            iconHome = icon.anchoredPosition;
            BuildMotes();
        }
        startTime = Time.unscaledTime;
        Apply(0f);
    }

    void Update()
    {
        if (ready) Apply(Time.unscaledTime - startTime);
    }

    void Apply(float t)
    {
        // 弾む：間隔ごとに、縮んで伸びる動きがおさまっていく。
        float hopT = Mathf.Repeat(t, Mathf.Max(HopTime, hopInterval)) / HopTime;
        float hop = hopT < 1f ? Mathf.Sin(hopT * Mathf.PI * 4f) * (1f - hopT) : 0f;
        float flash = hopT < 1f ? Mathf.Sin(hopT * Mathf.PI) : 0f;

        icon.anchoredPosition = iconHome + new Vector2(0f, Mathf.Sin(t * 1.7f) * floatHeight);
        icon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * swayAngle);
        icon.localScale = new Vector3(1f + hop * HopSquash, 1f - hop * HopSquash, 1f);

        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2f);
        SetGlow(glowBack, backColor, Mathf.Clamp01(0.55f + 0.3f * pulse + 0.3f * flash), 0.95f + 0.1f * pulse + 0.15f * flash);
        SetGlow(glowFront, frontColor, Mathf.Clamp01(0.3f + 0.4f * pulse + 0.5f * flash), 1f);
        ApplyMotes(t);
    }

    static void SetGlow(Image glow, Color color, float strength, float scale)
    {
        if (glow == null) return;
        color.a *= strength;
        glow.color = color;
        glow.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    void BuildMotes()
    {
        motes = new Image[MoteCount];
        for (int i = 0; i < motes.Length; i++)
        {
            var go = new GameObject("mote", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = icon.anchorMin;
            float size = i % 2 == 0 ? 4f : 6f;
            rt.sizeDelta = new Vector2(size, size);
            motes[i] = go.GetComponent<Image>();
            motes[i].raycastTarget = false;
        }
    }

    void ApplyMotes(float t)
    {
        float mouth = iconHome.y + icon.rect.height * 0.9f;
        for (int i = 0; i < motes.Length; i++)
        {
            float life = t / MoteLife - (float)i / motes.Length;
            float p = Mathf.Repeat(life, 1f);
            motes[i].rectTransform.anchoredPosition = new Vector2(
                iconHome.x + Mathf.Sin(p * 5f + i * 2.1f) * (4f + 10f * p),
                mouth + p * MoteRise);
            var c = moteColor;
            // 最初の 1 周は、口から順に出るまで隠しておく。
            c.a *= life < 0f ? 0f : Mathf.Clamp01(p / 0.1f) * (1f - p);
            motes[i].color = c;
        }
    }
}
