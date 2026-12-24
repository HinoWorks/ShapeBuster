using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 結末の分岐の演出。仕様は LevelDesign/TrueStory.md の 11 章。
/// - 9990「思い出さない」：オープニングと同じ見せ方で、ゾンビのお母さんとのキャッチボールを綴り、タイトルへ。
/// - 9991「思い出す」：警告を 2 回出す。それでも選ぶと、セーブを書いてから BGM を切り、画面にひびが走り、ゲームを終了する。
/// - 段 14 の攻略：自分にもワクチンを打つ文を出して、タイトルへ（バッドエンド）。
/// - 「選んだ日に戻る」：確かめてから、画面が一瞬白くなり、選ぶ前の状態に戻る（ゲームは落とさない）。
/// 演出の画面は実行時に作る（StoryIntro・VaccineEnding と同じ）。
/// </summary>
public static class EndingFlow
{
    // 画面の幕（TransitionCurtain は 32000）より下、ほかの UI より上。
    const int SortingOrder = 31000;
    const int TrueLines = 6;
    const int BadLines = 8;
    const float FadeOutDuration = 1.2f;
    const float BlackHold = 0.5f;
    const float FadeInDuration = 0.8f;

    public static bool Playing { get; private set; }

    #region -- 選ぶ --
    /// <summary>スキルツリーで 9990・9991 を押した。unit はそのノード。</summary>
    public static void Choose(UI_SkillTreeUnit unit, bool remember)
    {
        if (Playing || unit == null) return;
        var watcher = GameWatcher.Inst;
        if (watcher == null || watcher.IsChangingScreen || watcher.currentGameState != GameStateType.OutGame) return;
        if (EndingRuntime.Route != EndingRoute.None) return;
        // 値段（SkillCost の 9990・9991。資源は 1 種類）が足りなければ選べない。
        ConvertMine.Flush();
        if (!StaticManager.IsResourceEnough(CostOf(unit)))
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }
        ChooseAsync(unit, remember).Forget();
    }

    static ResourceCount[] CostOf(UI_SkillTreeUnit unit)
    {
        var table = SOLoader.SkillTreeData;
        var row = table != null ? table.GetSkillTreeUnitCost(unit.skillIndex, 1) : null;
        return row != null ? row.CopyPositiveCosts() : Array.Empty<ResourceCount>();
    }

    static async UniTaskVoid ChooseAsync(UI_SkillTreeUnit unit, bool remember)
    {
        Playing = true;
        try
        {
            if (remember)
            {
                bool first = await EndingDialog.Ask(
                    Loc.Content("ending.warn1", "この世界の人々が望んだ結果にならないかもしれません。\nそれでも思い出す？"),
                    Loc.Content("ending.warn.yes", "思い出す"),
                    Loc.Content("ending.warn.no", "やめる"));
                if (!first) return;
                bool second = await EndingDialog.Ask(
                    Loc.Content("ending.warn2", "本当に思い出す？"),
                    Loc.Content("ending.warn.yes", "思い出す"),
                    Loc.Content("ending.warn.no", "やめる"));
                if (!second) return;
            }

            var save = SaveLoader.Inst;
            if (save == null) return;
            // 警告のあいだに足りなくなっていないか、もう一度見てから払う。
            ConvertMine.Flush();
            var costs = CostOf(unit);
            if (!StaticManager.IsResourceEnough(costs))
            {
                SoundManager.SE(SEType.UI_Error);
                return;
            }
            var paidType = ResourceType.FF;
            int paidCount = 0;
            foreach (var cost in costs)
            {
                save.Request_SaveResource(cost.resourceType, -cost.requiredCount);
                paidType = cost.resourceType;
                paidCount = cost.requiredCount;
            }
            GameEvent.UI.PublishResourceMod_OutGame();
            save.Request_SaveSkillTreeData(unit.skillIndex, 1);
            SoundManager.SE(SEType.UI_PurchaseMax);

            if (remember)
            {
                EndingRuntime.ChooseRemember(paidType, paidCount);
                // 落とす前に、思い出したことを書き終える。
                save.SaveNow();
                await PlayCrackAndQuit();
            }
            else
            {
                EndingRuntime.ChooseForget(paidType, paidCount);
                save.SaveNow();
                await PlayTrueEnding();
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            Playing = false;
        }
    }
    #endregion

    #region -- トゥルーエンド --
    static async UniTask PlayTrueEnding()
    {
        var root = BuildCanvas("TrueEnding", out var black);
        var token = root.GetCancellationTokenOnDestroy();
        try
        {
            if (SoundManager.Inst != null)
                SoundManager.Inst.SetCurtainMuffle(true, FadeOutDuration);
            black.DOFade(1f, FadeOutDuration).SetEase(Ease.InQuad).SetUpdate(true);
            await VaccineEnding.Wait(FadeOutDuration, token);
            black.color = Color.black;
            await VaccineEnding.Wait(BlackHold, token);

            await PlayLinesWithFallback(root.transform, "ending.true", TrueFallback, token);
            EndingRuntime.MarkTrueSeen();

            await ToTitle(black, token);
        }
        finally
        {
            Destroy(root);
        }
    }

    static readonly string[] TrueFallback =
    {
        "思い出さないことにした。",
        "次の日、お母さんがボールを持って玄関に立っていた。",
        "公園でお母さんとキャッチボールをした。",
        "投げたボールは、ふんわり手の中に返ってきた。",
        "冬はお母さんの手がつめたい。あったかいジュースを二本買って帰った。",
        "もうだれもきずつかない。",
    };
    #endregion

    #region -- 思い出す：ひび割れて落ちる --
    const float CrackHoldBefore = 0.35f;
    const float CrackSmallTime = 0.18f;
    const float CrackBetween = 0.7f;
    const float CrackHoldAfter = 1.1f;

    static async UniTask PlayCrackAndQuit()
    {
        Vector2 origin = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        // 今の画面を写し取って、その上で割る（破片をずらすため）。
        await UniTask.WaitForEndOfFrame();
        var shot = ScreenCapture.CaptureScreenshotAsTexture();

        var root = BuildCanvas("CrackEnding", out var black);
        var token = root.GetCancellationTokenOnDestroy();
        black.color = new Color(0f, 0f, 0f, 0f);

        // BGM をぷつっと切る。
        if (SoundManager.Inst != null)
        {
            SoundManager.Inst.StopAllSE();
            SoundManager.Inst.StopBGM(0.02f);
        }

        var shards = BuildShards(root.transform, shot, origin);
        var cracks = new GameObject("cracks", typeof(RectTransform));
        cracks.transform.SetParent(root.transform, false);
        Stretch((RectTransform)cracks.transform);

        await VaccineEnding.Wait(CrackHoldBefore, token);

        // ピシッ：押した場所から、細いひびが少し走る。
        var canvasRect = (RectTransform)root.transform;
        Vector2 local = ScreenToCanvas(canvasRect, origin);
        DrawCracks((RectTransform)cracks.transform, local, 5, 160f, 340f, 2.5f, CrackSmallTime);
        SoundManager.SE(SEType.GlassHit, 1f, 0.8f);
        if (CameraManager.Inst != null)
            CameraManager.Inst.Shake(CameraShakeLevel.Small);

        await VaccineEnding.Wait(CrackBetween, token);

        // パキッ：大きく割れて、破片が少しずれる。
        DrawCracks((RectTransform)cracks.transform, local, 11, 500f, 1400f, 4f, 0.12f);
        SoundManager.SE(SEType.GlassHit, 1f, 0.55f);
        SoundManager.SE(SEType.BlockBreak, 0.7f, 0.5f);
        foreach (var shard in shards)
        {
            var dir = shard.anchoredPosition;
            shard.DOAnchorPos(shard.anchoredPosition + new Vector2(Random.Range(-14f, 14f), Random.Range(-14f, 6f)), 0.12f).SetUpdate(true);
            shard.DORotate(new Vector3(0f, 0f, Random.Range(-1.2f, 1.2f)), 0.12f).SetUpdate(true);
        }

        await VaccineEnding.Wait(CrackHoldAfter, token);

        UI_Options.QuitGame();
    }

    /// <summary>写し取った画面を、押した場所から放射状に 4 枚（上下左右）に分けて並べる。並べた時点では元の画面と同じに見える。</summary>
    static List<RectTransform> BuildShards(Transform parent, Texture2D shot, Vector2 originScreen)
    {
        var list = new List<RectTransform>();
        if (shot == null) return list;
        float ox = Mathf.Clamp01(originScreen.x / Mathf.Max(1, Screen.width));
        float oy = Mathf.Clamp01(originScreen.y / Mathf.Max(1, Screen.height));
        // 左下・右下・左上・右上の 4 枚。uv と、画面の中での位置（アンカー）を同じにする。
        var rects = new[]
        {
            new Rect(0f, 0f, ox, oy),
            new Rect(ox, 0f, 1f - ox, oy),
            new Rect(0f, oy, ox, 1f - oy),
            new Rect(ox, oy, 1f - ox, 1f - oy),
        };
        foreach (var r in rects)
        {
            if (r.width <= 0.001f || r.height <= 0.001f) continue;
            var go = new GameObject("shard", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(r.xMin, r.yMin);
            rect.anchorMax = new Vector2(r.xMax, r.yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<RawImage>();
            image.texture = shot;
            image.uvRect = r;
            image.raycastTarget = false;
            list.Add(rect);
        }
        return list;
    }

    /// <summary>origin から count 本のひびを、折れ曲がりながら伸ばす。ひびは細い白い線（少し暗い縁付き）。</summary>
    static void DrawCracks(RectTransform layer, Vector2 origin, int count, float minLength, float maxLength, float width, float time)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (360f / count) * i + Random.Range(-18f, 18f);
            float length = Random.Range(minLength, maxLength);
            Vector2 p = origin;
            float left = length;
            float delay = 0f;
            while (left > 0f)
            {
                float seg = Mathf.Min(left, Random.Range(40f, 120f));
                angle += Random.Range(-28f, 28f);
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                var next = p + dir * seg;
                Line(layer, p, next, width + 2f, new Color(0f, 0f, 0f, 0.55f), delay, time);
                Line(layer, p, next, width, new Color(1f, 1f, 1f, 0.92f), delay, time);
                // ときどき細い枝を出す。
                if (Random.value < 0.35f)
                {
                    float branch = angle + Random.Range(35f, 70f) * (Random.value < 0.5f ? -1f : 1f);
                    var bdir = new Vector2(Mathf.Cos(branch * Mathf.Deg2Rad), Mathf.Sin(branch * Mathf.Deg2Rad));
                    Line(layer, next, next + bdir * Random.Range(25f, 70f), width * 0.6f, new Color(1f, 1f, 1f, 0.8f), delay, time);
                }
                p = next;
                left -= seg;
                delay += time * 0.35f;
            }
        }
    }

    static void Line(RectTransform layer, Vector2 a, Vector2 b, float width, Color color, float delay, float time)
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
        // 根元から先へ伸ばす。
        rect.localScale = new Vector3(0f, 1f, 1f);
        rect.DOScaleX(1f, time).SetDelay(delay).SetUpdate(true);
    }

    static Vector2 ScreenToCanvas(RectTransform canvasRect, Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
        return local;
    }
    #endregion

    #region -- バッドエンド --
    /// <summary>段 14 を攻略した（ボスを倒し、締めが終わった）。StageTimeManager から呼ぶ。</summary>
    public static void OnRevengeCleared()
    {
        EndingRuntime.MarkRevengeCleared();
        if (SaveLoader.Inst != null)
            SaveLoader.Inst.SaveNow();
        PlayBadEnding().Forget();
    }

    static async UniTaskVoid PlayBadEnding()
    {
        Playing = true;
        var root = BuildCanvas("BadEnding", out var black);
        var token = root.GetCancellationTokenOnDestroy();
        try
        {
            black.DOFade(1f, FadeOutDuration).SetEase(Ease.InQuad).SetUpdate(true);
            await VaccineEnding.Wait(FadeOutDuration, token);
            black.color = Color.black;
            await VaccineEnding.Wait(BlackHold, token);

            await PlayLinesWithFallback(root.transform, "ending.bad", BadFallback, token);

            // リザルトの裏で流しているので、いったんアウトゲームへ抜けてから（インゲームの片付けを通す）タイトルへ。
            var watcher = GameWatcher.Inst;
            if (watcher != null && watcher.currentGameState == GameStateType.Result)
            {
                watcher.SetGameState(GameStateType.ResultEnd_ToOutGame);
                await UniTask.DelayFrame(3, cancellationToken: token);
            }
            await ToTitle(black, token);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            Playing = false;
            Destroy(root);
        }
    }

    static readonly string[] BadFallback =
    {
        "アジトにはだれもいなくなった。",
        "いちばんきらいな大人に自分がなっていた。",
        "帰り道、涙が止まらなかった。",
        "・・・",
        "町ではだれもきずつけあっていなかった。",
        "きずつけたいと思っていたのは自分だけだった。",
        "研究所で、みんなにまいたワクチンを自分にも打った。",
        "お母さんは何も聞かずに頭をなでてくれた。",
    };
    #endregion

    #region -- 選んだ日に戻る --
    /// <summary>メインメニューの「選んだ日に戻る」を押した。</summary>
    public static void RequestRestore(Action onRestored)
    {
        if (Playing || !EndingRuntime.CanRestore) return;
        RestoreAsync(onRestored).Forget();
    }

    static async UniTaskVoid RestoreAsync(Action onRestored)
    {
        Playing = true;
        try
        {
            // 消えるもの（アジトと裏のスキル）があるのは思い出したときだけなので、その一文は思い出していたときだけ足す。
            string message = Loc.Content("ending.restore.confirm", "思い出す／思い出さないを選ぶ前の日に戻ります。");
            if (EndingRuntime.Remembered)
                message += "\n" + Loc.Content("ending.restore.lost", "アジトと裏のスキルの進み具合は消えます。");
            bool ok = await EndingDialog.Ask(
                message,
                Loc.Content("ending.restore.yes", "選んだ日に戻る"),
                Loc.Content("ending.restore.no", "やめる"));
            if (!ok) return;

            var root = BuildCanvas("RestoreFlash", out var white);
            var token = root.GetCancellationTokenOnDestroy();
            try
            {
                white.color = new Color(1f, 1f, 1f, 0f);
                SoundManager.SE(SEType.Transition, 0.8f, 1.2f);
                white.DOFade(1f, 0.18f).SetUpdate(true);
                await VaccineEnding.Wait(0.25f, token);

                EndingRuntime.Restore();
                // もう一度思い出したときに、タイトルの一言をまた出す。
                if (SaveLoader.Inst != null)
                    SaveLoader.Inst.Request_ForgetTutorials(StoryIntro.RevengeShownIndex);
                if (SaveLoader.Inst != null)
                    SaveLoader.Inst.SaveNow();
                onRestored?.Invoke();
                // BGM を戻す（思い出したあとは止めていた）。
                if (SoundManager.Inst != null && GameWatcher.Inst != null && GameWatcher.Inst.currentGameState == GameStateType.Title)
                    SoundManager.Inst.PlayBGM(BGMType.Title);

                await VaccineEnding.Wait(0.35f, token);
                white.DOFade(0f, 0.9f).SetEase(Ease.OutQuad).SetUpdate(true);
                await VaccineEnding.Wait(0.9f, token);
            }
            finally
            {
                Destroy(root);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            Playing = false;
        }
    }
    #endregion

    #region -- 共通 --
    /// <summary>文を 1 行ずつ出す。Locale に keyPrefix1〜 が無ければ、コードの文を使う。</summary>
    static async UniTask PlayLinesWithFallback(Transform root, string keyPrefix, string[] fallback, CancellationToken token)
    {
        if (Loc.Has(keyPrefix + "1"))
        {
            await VaccineEnding.PlayLines(root, keyPrefix, fallback.Length, token);
            return;
        }
        await PlayFallbackLines(root, fallback, token);
    }

    static async UniTask PlayFallbackLines(Transform root, string[] lines, CancellationToken token)
    {
        var box = new GameObject("epilogue", typeof(RectTransform), typeof(VerticalLayoutGroup));
        box.transform.SetParent(root, false);
        var rect = (RectTransform)box.transform;
        rect.anchorMin = new Vector2(0.15f, 0.2f);
        rect.anchorMax = new Vector2(0.85f, 0.8f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var layout = box.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.spacing = 26f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var labels = new List<TextMeshProUGUI>();
        foreach (var text in lines)
        {
            var label = Label(box.transform, text, 40f, TextAlignmentOptions.Left);
            label.color = new Color(1f, 1f, 1f, 0f);
            labels.Add(label);
        }

        bool skipped = false;
        foreach (var label in labels)
        {
            if (skipped) break;
            label.DOFade(1f, 0.8f).SetUpdate(true);
            skipped = await VaccineEnding.WaitOrSkip(1.9f, token);
        }
        if (skipped)
        {
            foreach (var label in labels)
            {
                label.DOKill();
                label.DOFade(1f, 0.25f).SetUpdate(true);
            }
            await VaccineEnding.Wait(0.3f, token);
        }
        await VaccineEnding.WaitOrSkip(2.5f, token);
        foreach (var label in labels)
        {
            label.DOKill();
            label.DOFade(0f, 0.8f).SetUpdate(true);
        }
        await VaccineEnding.Wait(0.8f, token);
    }

    /// <summary>暗いうちにタイトルへ切り替え、明るく戻す。</summary>
    static async UniTask ToTitle(Image black, CancellationToken token)
    {
        if (GameWatcher.Inst != null)
            GameWatcher.Inst.SetGameState(GameStateType.Title);
        await UniTask.DelayFrame(2, cancellationToken: token);
        if (SoundManager.Inst != null)
            SoundManager.Inst.SetCurtainMuffle(false, FadeInDuration);
        black.DOFade(0f, FadeInDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        await VaccineEnding.Wait(FadeInDuration, token);
    }

    public static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align)
    {
        var go = new GameObject("label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        Loc.UseFont(label);
        label.fontSize = size;
        label.alignment = align;
        label.color = Color.white;
        label.raycastTarget = false;
        label.SetText(text);
        return label;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>画面いっぱいの演出用の Canvas。下の画面は押せないようにする。black は最前面の板（色は呼んだ側が決める）。</summary>
    public static GameObject BuildCanvas(string name, out Image black, int sortingOrder = SortingOrder)
    {
        var root = new GameObject(name);
        UnityEngine.Object.DontDestroyOnLoad(root);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var blocker = VaccineEnding.FullScreen("blocker", root.transform);
        blocker.color = new Color(0f, 0f, 0f, 0f);
        blocker.raycastTarget = true;

        black = VaccineEnding.FullScreen("black", root.transform);
        black.color = new Color(0f, 0f, 0f, 0f);
        return root;
    }

    static void Destroy(GameObject root)
    {
        if (root == null) return;
        DOTween.Kill(root.transform, true);
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            graphic.DOKill();
            graphic.rectTransform.DOKill();
        }
        UnityEngine.Object.Destroy(root);
    }
    #endregion

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        Playing = false;
    }
}

/// <summary>はい／いいえを聞く小さな画面。実行時に作る。</summary>
public static class EndingDialog
{
    const int SortingOrder = 31500;

    public static async UniTask<bool> Ask(string message, string yes, string no)
    {
        var root = EndingFlow.BuildCanvas("EndingDialog", out var dim, SortingOrder);
        var token = root.GetCancellationTokenOnDestroy();
        int answer = -1;
        try
        {
            dim.color = new Color(0f, 0f, 0f, 0f);
            dim.DOFade(0.72f, 0.2f).SetUpdate(true);

            var panel = new GameObject("panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var prect = (RectTransform)panel.transform;
            prect.sizeDelta = new Vector2(1240f, 420f);
            var pimg = panel.GetComponent<Image>();
            pimg.color = new Color(0.08f, 0.08f, 0.09f, 0.96f);

            var text = EndingFlow.Label(panel.transform, message, 38f, TextAlignmentOptions.Center);
            var trect = text.rectTransform;
            trect.anchorMin = new Vector2(0.06f, 0.4f);
            trect.anchorMax = new Vector2(0.94f, 0.92f);
            trect.offsetMin = Vector2.zero;
            trect.offsetMax = Vector2.zero;

            Button(panel.transform, no, new Vector2(-190f, -130f), () => answer = 0);
            Button(panel.transform, yes, new Vector2(190f, -130f), () => answer = 1);

            SoundManager.SE(SEType.UI_PopupOpen);
            prect.localScale = Vector3.one * 0.92f;
            prect.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);

            await UniTask.WaitUntil(() => answer >= 0
                || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame), cancellationToken: token);
            if (answer < 0) answer = 0;
            SoundManager.SE(answer == 1 ? SEType.UI_Click : SEType.UI_Cancel);
            return answer == 1;
        }
        finally
        {
            if (root != null)
            {
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                {
                    graphic.DOKill();
                    graphic.rectTransform.DOKill();
                }
                UnityEngine.Object.Destroy(root);
            }
        }
    }

    public static Button Button(Transform parent, string text, Vector2 position, Action onClick, float width = 320f)
    {
        var go = new GameObject("button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(width, 86f);
        rect.anchoredPosition = position;
        var image = go.GetComponent<Image>();
        image.color = new Color(0.22f, 0.22f, 0.24f, 1f);
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;
        button.onClick.AddListener(() => onClick?.Invoke());
        var label = EndingFlow.Label(go.transform, text, 34f, TextAlignmentOptions.Center);
        EndingFlow.Stretch(label.rectTransform);
        return button;
    }
}
