using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// カーソルの見た目を替える。
/// - ふだん：OS のカーソル（ハードウェアカーソル）の絵を替える。OS が描くので、手の動きにすぐ付いてくる。
///   インゲームで照準の輪が出ている間は、矢印の代わりに真ん中の点（Resources/Cursor/ui_cursor_dot）を出す。輪と×はゲームの中で描いて後を追わせる。
/// - 録画のとき（SoftwareMode。デバッグメニューの「プレイ」）：OS のカーソルは Unity Recorder に写らないので、ゲームの中に UI として描く。
///   ゲームの中で描くと、画面に出るまでの数フレーム分だけ遅れて見える（2026-12-21 にふだんは OS のカーソルへ戻した）。
/// OS のカーソルの絵は Read/Write を有効にし、圧縮しない RGBA32 で取り込む。
/// </summary>
public class CursorManager : MonoBehaviour
{
    public static CursorManager Inst;

    const string DefaultResourcePath = "Cursor/GameCursor";
    const string DotPath = "Cursor/ui_cursor_dot";
    const string DotBlockedPath = "Cursor/ui_cursor_dot_blocked";
    static readonly Vector2 DotHotspot = new Vector2(8f, 8f);

    static bool softwareMode;
    /// <summary>true の間は、カーソルをゲームの中に UI として描く（録画用）。ふだんは false（OS のカーソル）。</summary>
    public static bool SoftwareMode
    {
        get => softwareMode;
        set
        {
            if (softwareMode == value) return;
            softwareMode = value;
            if (Inst != null) Inst.Refresh();
        }
    }

    [SerializeField] Texture2D cursorTexture;
    [SerializeField] Vector2 hotspot = Vector2.zero;
    [SerializeField] string resourcePath = DefaultResourcePath;

    RectTransform canvasRect;
    RectTransform cursorRect;
    Image cursorImage;
    Sprite cursorSprite;
    Texture2D hiddenCursorTexture;
    bool isSoftwareCursorActive;
    // インゲームで照準の輪（UI_BlockCursorInfo）が出ている間は、矢印を隠す。輪と矢印が重なって見えにくいため。
    bool pointerHidden;
    // 発射できないとき、真ん中の点を赤にする（輪・×と同じ）。
    bool aimBlocked;
    Texture2D pointerTexture;
    Texture2D dotTexture;
    Texture2D dotBlockedTexture;
    // 今 OS に渡しているカーソル。同じものを毎フレーム渡し直さない。
    Texture2D appliedTexture;
    CursorMode appliedMode;
    bool hasApplied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureInstance()
    {
        if (Inst != null) return;
        if (FindFirstObjectByType<CursorManager>() != null) return;
        var go = new GameObject("===CursorManager");
        go.AddComponent<CursorManager>();
    }

    void Awake()
    {
        if (Inst == null) { Inst = this; }
        else { Destroy(this); return; }

        ApplyCustomCursor();
    }

    void LateUpdate()
    {
        if (!isSoftwareCursorActive || !softwareMode) return;
        UpdateCursorPosition();
    }

    // ほかのアプリから戻ったときに OS のカーソルが元に戻っていることがあるので、渡し直す。
    void OnApplicationFocus(bool focus)
    {
        if (!focus || !isSoftwareCursorActive) return;
        hasApplied = false;
        Refresh();
    }

    void OnDestroy()
    {
        if (cursorSprite != null) Destroy(cursorSprite);
        if (hiddenCursorTexture != null) Destroy(hiddenCursorTexture);
        if (Inst != this) return;

        Inst = null;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        Cursor.visible = true;
    }

    public void ApplyCustomCursor()
    {
        var texture = ResolveTexture();
        if (texture == null) return;

        pointerTexture = texture;
        if (dotTexture == null) dotTexture = Resources.Load<Texture2D>(DotPath);
        if (dotBlockedTexture == null) dotBlockedTexture = Resources.Load<Texture2D>(DotBlockedPath);
        EnsureCursorView(texture);

        isSoftwareCursorActive = true;
        hasApplied = false;
        Refresh();
        UpdateCursorPosition();
    }

    public void ResetCursor()
    {
        isSoftwareCursorActive = false;
        hasApplied = false;
        if (cursorImage != null) cursorImage.enabled = false;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        Cursor.visible = true;
    }

    /// <summary>
    /// 矢印を隠す／戻す。隠している間、ふだんは真ん中の点を OS のカーソルとして出す。
    /// 録画のとき（SoftwareMode）は何も出さない（輪だけが見える）。
    /// </summary>
    public void SetPointerHidden(bool hidden)
    {
        if (pointerHidden == hidden) return;
        pointerHidden = hidden;
        Refresh();
    }

    /// <summary>発射できないかどうか。真ん中の点の色を替える。</summary>
    public void SetAimBlocked(bool blocked)
    {
        if (aimBlocked == blocked) return;
        aimBlocked = blocked;
        if (pointerHidden) Refresh();
    }

    /// <summary>今の状態に合わせて、OS のカーソルとゲームの中の矢印を出し分ける。</summary>
    void Refresh()
    {
        if (!isSoftwareCursorActive) return;

        if (softwareMode)
        {
            if (cursorImage != null) cursorImage.enabled = !pointerHidden;
            ApplyHardware(GetHiddenCursorTexture(), Vector2.zero, CursorMode.ForceSoftware);
            return;
        }

        if (cursorImage != null) cursorImage.enabled = false;
        if (!pointerHidden)
        {
            ApplyHardware(pointerTexture, hotspot, CursorMode.Auto);
            return;
        }

        var dot = aimBlocked && dotBlockedTexture != null ? dotBlockedTexture : dotTexture;
        if (dot != null)
            ApplyHardware(dot, DotHotspot, CursorMode.Auto);
        else
            ApplyHardware(GetHiddenCursorTexture(), Vector2.zero, CursorMode.ForceSoftware);
    }

    void ApplyHardware(Texture2D texture, Vector2 spot, CursorMode mode)
    {
        if (hasApplied && appliedTexture == texture && appliedMode == mode) return;
        Cursor.SetCursor(texture, spot, mode);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        appliedTexture = texture;
        appliedMode = mode;
        hasApplied = true;
    }

    void EnsureCursorView(Texture2D texture)
    {
        if (cursorRect == null)
        {
            var canvasGO = new GameObject("CursorCanvas");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            canvasRect = canvasGO.GetComponent<RectTransform>();

            var imageGO = new GameObject("CursorImage");
            imageGO.transform.SetParent(canvasGO.transform, false);
            cursorImage = imageGO.AddComponent<Image>();
            cursorImage.raycastTarget = false;
            cursorRect = cursorImage.rectTransform;
            cursorRect.anchorMin = new Vector2(0.5f, 0.5f);
            cursorRect.anchorMax = new Vector2(0.5f, 0.5f);
        }

        ApplySprite(texture);
    }

    void ApplySprite(Texture2D texture)
    {
        if (cursorSprite != null) Destroy(cursorSprite);

        var pivot = new Vector2(
            texture.width > 0 ? hotspot.x / texture.width : 0f,
            texture.height > 0 ? 1f - hotspot.y / texture.height : 1f);

        cursorSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            pivot,
            100f,
            0,
            SpriteMeshType.FullRect);

        cursorImage.sprite = cursorSprite;
        cursorImage.SetNativeSize();
        cursorRect.pivot = pivot;
    }

    Texture2D GetHiddenCursorTexture()
    {
        if (hiddenCursorTexture != null) return hiddenCursorTexture;

        const int size = 32;
        hiddenCursorTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        hiddenCursorTexture.name = "HiddenCursor";
        hiddenCursorTexture.filterMode = FilterMode.Point;
        hiddenCursorTexture.wrapMode = TextureWrapMode.Clamp;
        hiddenCursorTexture.hideFlags = HideFlags.HideAndDontSave;

        var pixels = new Color[size * size];
        pixels[0] = new Color(1f, 1f, 1f, 1f / 255f);
        hiddenCursorTexture.SetPixels(pixels);
        hiddenCursorTexture.Apply();
        return hiddenCursorTexture;
    }

    void UpdateCursorPosition()
    {
        if (cursorRect == null || canvasRect == null) return;
        if (Mouse.current == null) return;

        var screenPos = Mouse.current.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPos, null, out var localPoint);
        cursorRect.localPosition = localPoint;
    }

    Texture2D ResolveTexture()
    {
        if (cursorTexture != null) return cursorTexture;
        if (string.IsNullOrEmpty(resourcePath)) return null;

        var loaded = Resources.Load<Texture2D>(resourcePath);
        if (loaded == null)
        {
            Debug.LogWarning($"CursorManager: cursor texture not found. Place a Texture2D at Resources/{resourcePath}");
        }
        return loaded;
    }
}
