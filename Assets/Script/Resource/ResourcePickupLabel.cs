using TMPro;
using UnityEngine;

/// <summary>拾った量の 1 行。位置と行は ResourcePickupLabels が決める。</summary>
public class ResourcePickupLabel : MonoBehaviour
{
    [SerializeField] SpriteRenderer icon;
    [SerializeField] TextMeshPro label;
    [Tooltip("最後に足してから、消え始めるまでの秒数")]
    [SerializeField] float holdTime = 0.7f;
    [SerializeField] float fadeTime = 0.3f;
    [Tooltip("消えるときに上へ動く距離（ワールド単位）")]
    [SerializeField] float rise = 0.25f;
    [Tooltip("足したときに膨らむ割合")]
    [SerializeField] float punch = 0.3f;
    [SerializeField] float punchTime = 0.12f;

    int total;
    float age;
    float baseScale = 1f;
    float punchLeft;

    public ResourceType Type { get; private set; }
    public bool ByCollector { get; private set; }
    /// <summary>にくしみ（段 14）を拾った行。絵はにくしみのものにする。</summary>
    public bool Hate { get; private set; }
    public int Row { get; private set; }
    public bool Playing { get; private set; }
    /// <summary>消えている途中。ここから足すことはなく、新しい行を出す。</summary>
    public bool Fading => age > holdTime;

    public void Play(ResourceType type, int amount, bool byCollector, int row, float scale, bool hate = false)
    {
        Type = type;
        Hate = hate;
        ByCollector = byCollector;
        Row = row;
        baseScale = scale;
        total = 0;
        Playing = true;
        var data = SOLoader.ResourceData != null ? SOLoader.ResourceData.GetResourceData(type) : null;
        var art = hate ? EndingArt.Hate : null;
        if (icon != null && art != null)
            icon.sprite = art;
        else if (icon != null && data != null)
            icon.sprite = data.icon;
        gameObject.SetActive(true);
        Add(amount);
        Refresh();
    }

    public void Add(int amount)
    {
        total += amount;
        age = 0f;
        punchLeft = punchTime;
        if (label != null)
            label.text = "+" + StaticManager.Get_BigintegerToString(total);
    }

    public void SetPosition(Vector2 point)
    {
        transform.position = new Vector3(point.x, point.y, 0f);
    }

    public void Stop()
    {
        Playing = false;
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (!Playing) return;

        age += Time.deltaTime;
        punchLeft = Mathf.Max(0f, punchLeft - Time.deltaTime);
        if (age >= holdTime + fadeTime)
        {
            Stop();
            return;
        }
        if (Fading)
            transform.position += Vector3.up * (rise / Mathf.Max(0.01f, fadeTime) * Time.deltaTime);
        Refresh();
    }

    void Refresh()
    {
        float scale = baseScale * (1f + punch * punchLeft / Mathf.Max(0.01f, punchTime));
        transform.localScale = new Vector3(scale, scale, 1f);
        float alpha = Fading ? Mathf.Clamp01(1f - (age - holdTime) / Mathf.Max(0.01f, fadeTime)) : 1f;
        if (icon != null)
            icon.color = new Color(1f, 1f, 1f, alpha);
        if (label != null)
            label.alpha = alpha;
    }
}
