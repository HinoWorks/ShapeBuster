using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 発射できるボール数と合計を、カーソル位置に出す。
/// 発射できない場所（ブロックの上、発射エリアより上）で F を押したら、tmp_notLaunch を点滅させて知らせる。
/// 初めて遊ぶ人への案内（TutorialHints）も、tmp_notLaunch の下に出す。
/// </summary>
public class UI_BlockCursorInfo : MonoBehaviour
{
    [SerializeField] Image imageCNT;
    [SerializeField] RectTransform rect;
    [SerializeField] TextMeshProUGUI label;
    [Tooltip("発射できない場所で F を押したときに点滅させる文")]
    [SerializeField] TextMeshProUGUI tmp_notLaunch;

    public static readonly Color BlockedColor = new Color(1f, 0.28f, 0.28f, 1f);

    int shownLaunch = -1;
    int shownTotal = -1;

    const float NotLaunchDuration = 0.9f;
    const int NotLaunchBlinks = 3;
    /// <summary>点滅を始めてからの秒数。-1 は出していない。</summary>
    float notLaunchTime = -1f;

    [Tooltip("初めて遊ぶ人への案内。空なら tmp_notLaunch を複製して、その下に置く")]
    [SerializeField] TextMeshProUGUI tmp_hint;
    const float HintGap = 34f;
    const float HintPulseSpeed = 3f;
    string hintKey;

    void Awake()
    {
        if (rect == null)
            rect = transform as RectTransform;
        if (label == null)
            label = GetComponentInChildren<TextMeshProUGUI>(true);
        StopNotLaunch();
        BuildHint();
    }

    void BuildHint()
    {
        if (tmp_hint == null && tmp_notLaunch != null)
        {
            tmp_hint = Instantiate(tmp_notLaunch, tmp_notLaunch.transform.parent);
            tmp_hint.name = "tmp_hint";
            var hintRect = tmp_hint.rectTransform;
            hintRect.anchoredPosition = tmp_notLaunch.rectTransform.anchoredPosition + new Vector2(0f, -HintGap);
            hintRect.sizeDelta = new Vector2(Mathf.Max(hintRect.sizeDelta.x, 520f), hintRect.sizeDelta.y);
            tmp_hint.color = Color.white;
            tmp_hint.textWrappingMode = TextWrappingModes.NoWrap;
            tmp_hint.raycastTarget = false;
        }
        if (tmp_hint != null)
            tmp_hint.gameObject.SetActive(false);
    }

    /// <summary>案内の文を出す（Locale のキー）。null なら消す。</summary>
    public void SetHint(string key)
    {
        if (tmp_hint == null) return;
        if (key == hintKey) return;
        hintKey = key;
        bool show = !string.IsNullOrEmpty(key);
        tmp_hint.gameObject.SetActive(show);
        if (!show) return;
        Loc.UseFont(tmp_hint);
        tmp_hint.text = Loc.Text(key);
    }

    void TickHint()
    {
        if (tmp_hint == null || !tmp_hint.gameObject.activeSelf) return;
        // ゆっくり明滅させて、目に入るようにする。
        var c = tmp_hint.color;
        c.a = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * HintPulseSpeed));
        tmp_hint.color = c;
    }

    // 輪が出ている間は、マウスの矢印を隠す（輪の中心が狙う点なので、矢印が重なると見えにくい）。
    void OnEnable()
    {
        if (CursorManager.Inst != null) CursorManager.Inst.SetPointerHidden(true);
        Loc.Changed += OnLanguage;
    }

    // 言語が変わったら、案内の文を出し直す。
    void OnLanguage(GameLanguage _)
    {
        var key = hintKey;
        hintKey = null;
        SetHint(key);
    }

    void OnDisable()
    {
        if (CursorManager.Inst != null) CursorManager.Inst.SetPointerHidden(false);
        Loc.Changed -= OnLanguage;
    }

    /// <summary>発射できない場所で F を押した。文を点滅させて、少したったら消す。</summary>
    public void FlashNotLaunch()
    {
        if (tmp_notLaunch == null) return;
        notLaunchTime = 0f;
        tmp_notLaunch.gameObject.SetActive(true);
        TickNotLaunch();
    }

    void Update()
    {
        TickHint();
        if (notLaunchTime >= 0f)
        {
            notLaunchTime += Time.unscaledDeltaTime;
            TickNotLaunch();
        }
    }

    void TickNotLaunch()
    {
        if (tmp_notLaunch == null) return;
        if (notLaunchTime >= NotLaunchDuration)
        {
            StopNotLaunch();
            return;
        }
        // 点いている時間を長めにして、NotLaunchBlinks 回点滅させる。
        float phase = Mathf.Repeat(notLaunchTime / NotLaunchDuration * NotLaunchBlinks, 1f);
        tmp_notLaunch.enabled = phase < 0.65f;
    }

    void StopNotLaunch()
    {
        notLaunchTime = -1f;
        if (tmp_notLaunch != null)
            tmp_notLaunch.gameObject.SetActive(false);
    }

    public void Show(int launchable, int total, Vector2 screen, bool cannotFire, bool noBalls)
    {
        if (label == null || rect == null)
        {
            Hide();
            return;
        }

        gameObject.SetActive(true);
        if (imageCNT != null)
            imageCNT.color = cannotFire ? BlockedColor : Color.white;
        label.color = noBalls ? BlockedColor : Color.white;
        if (launchable != shownLaunch || total != shownTotal)
        {
            shownLaunch = launchable;
            shownTotal = total;
            label.text = $"{launchable}/{total}";
        }

        var canvas = rect.GetComponentInParent<Canvas>();
        var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        var parent = rect.parent as RectTransform;
        if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, cam, out var local))
            rect.anchoredPosition = local;
    }

    public void Hide()
    {
        SetHint(null);
        shownLaunch = -1;
        shownTotal = -1;
        StopNotLaunch();
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }
}
