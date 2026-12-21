using UnityEngine;
using DG.Tweening;
using System.Numerics;
using TMPro;
using UniRx;
using UnityEngine.EventSystems;
using UnityEngine.UI;


/// <summary>
/// 資源 1 種類の所持数の表示。アウトゲームでは、マウスを乗せると黄色の枠を付け、説明（UI_ResourceTooltip）を出す。
/// </summary>
public class UI_ResourceCounter : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] ResourceType resourceType;
    public ResourceType ResourceType => resourceType;

    [Space(10)]
    [SerializeField] Image icon;
    [SerializeField] TextMeshProUGUI tmp_resourceCount;
    [Tooltip("マウスが乗ったときに出す黄色の枠（下地の後ろに少し大きく敷いた板）。アウトゲームだけで使う")]
    [SerializeField] GameObject obj_hoverOutline;
    /// <summary>今、欄に出している数（数え上げの途中ならその数）。</summary>
    BigInteger shownCount;
    /// <summary>数え上げの行き先。</summary>
    BigInteger targetCount;
    /// <summary>欄に出したときの数字の表示（K・M か指数か）。オプションで変わったら出し直す。</summary>
    NumberNotation shownNotation;
    Tween modTween;
    Tween modScale;
    bool showOwnedConvert;
    bool showTooltip;

    public Transform targetPosition => icon.transform;


    /// <summary>インゲームの欄か（AwakeCall_Ingame で決まる）。</summary>
    bool ingame;
    bool HiddenInRevenge => ingame && EndingRuntime.RevengeStageSelected;

    public void AwakeCall_Ingame()
    {
        ingame = true;
        showOwnedConvert = false;
        IngameRecordManager.ResourceMod_Ingame.Subscribe(Set_ResourceMod).AddTo(this);
        icon.sprite = SOLoader.ResourceData.GetResourceData(resourceType).icon;
        ResourceUnlockCheck();
    }

    public void AwakeCall_OutGame()
    {
        showOwnedConvert = true;
        showTooltip = true;
        // 枠のどこにマウスを乗せても説明が出るように、アイコンと下地もマウスに反応させる。
        foreach (var image in GetComponentsInChildren<Image>(true))
        {
            if (obj_hoverOutline != null && image.transform.IsChildOf(obj_hoverOutline.transform)) continue;
            image.raycastTarget = true;
        }
        SetHoverOutline(false);
        GameEvent.UI.ResourceMod.Subscribe(Set_ResourceMod).AddTo(this);
        icon.sprite = SOLoader.ResourceData.GetResourceData(resourceType).icon;
        ResourceUnlockCheck();
    }



    /// <summary>
    /// リザルトなど、確定した所持数をそのまま出す。
    /// </summary>
    public void SetCount(BigInteger count)
    {
        var resourceData = SOLoader.ResourceData;
        if (icon != null && resourceData != null && resourceData.resourceDatas != null)
        {
            var data = resourceData.GetResourceData(resourceType);
            if (data != null && data.icon != null)
                icon.sprite = data.icon;
        }

        if (tmp_resourceCount == null) return;
        StopModTween();
        shownCount = targetCount = count;
        shownNotation = GameOptions.Notation;
        tmp_resourceCount.text = StaticManager.Get_BigintegerToString(count);
    }

    Tween countUp;

    /// <summary>
    /// リザルトで、0 から count まで数え上げる。delay 秒待ってから duration 秒かけて増やし、
    /// 数え終わったら数字を弾ませて音を鳴らす（pitch は音の高さ。後のものほど少し高くする）。
    /// </summary>
    public void PlayCountUp(BigInteger count, float delay, float duration, float pitch = 1f)
    {
        SetCount(count);
        if (tmp_resourceCount == null) return;
        StopCountUp();
        tmp_resourceCount.text = "0";
        float rate = 0f;
        countUp = DOTween.To(() => rate, x =>
            {
                rate = x;
                // 大きな数でも崩れないよう、割合は 1/1000 刻みにして BigInteger で掛ける。
                var shown = count * (BigInteger)Mathf.RoundToInt(rate * 1000f) / 1000;
                tmp_resourceCount.text = StaticManager.Get_BigintegerToString(shown);
            }, 1f, duration)
            .SetDelay(delay)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                countUp = null;
                tmp_resourceCount.text = StaticManager.Get_BigintegerToString(count);
                UIPopAnim.Play(tmp_resourceCount.transform);
                SoundManager.SE(SEType.ResourceCollect, 1f, pitch);
            });
    }

    /// <summary>数え上げを止めて、最後の数を出す（言語を変えたときなど）。</summary>
    public void StopCountUp()
    {
        if (countUp == null) return;
        countUp.Kill(true);
        countUp = null;
    }

    /// <summary>
    /// 主にインゲームでのカウンター初期化用
    /// </summary>
    public void Set_Init() // TODO here ここをつなぐ
    {
        StopModTween();
        shownCount = targetCount = BigInteger.Zero;
        shownNotation = GameOptions.Notation;
        tmp_resourceCount.text = "0";
        ResourceUnlockCheck();
    }
    private bool ResourceUnlockCheck()
    {
        // 段 14（アジト）のインゲームでは、ふつうの資源は落ちないので欄を出さない（にくしみの欄だけ。EndingHud）。
        if (HiddenInRevenge)
        {
            this.gameObject.SetActive(false);
            return false;
        }
        var isResourceUnlock = SaveLoader.Inst.Check_ResourceKeyExists(resourceType);
        // 初めての変換では、1 D がまるごと書かれるまで DD のキーがない。変換が始まっていれば端数でも出す。
        if (!isResourceUnlock && showOwnedConvert && resourceType == ResourceType.DD)
            isResourceUnlock = ConvertMine.HasProgress;
        this.gameObject.SetActive(isResourceUnlock);
        return isResourceUnlock;
    }

    /// <summary>
    /// カウンター更新チェック
    /// </summary>
    public void CounterUpdateCheck()
    {
        var isResourceUnlock = ResourceUnlockCheck();
        if (!isResourceUnlock) return;

        var resourceCount = SaveLoader.Inst.Get_ResourceCount(resourceType);
        Set_ResourceMod((resourceType, resourceCount));
    }
    void Update()
    {
        if (tmp_resourceCount == null || !gameObject.activeInHierarchy) return;
        if (showOwnedConvert && resourceType == ResourceType.DD)
        {
            tmp_resourceCount.text = ConvertMine.OwnedText();
            return;
        }
        // オプションで数字の表示を変えたら、次に増えるのを待たずに出し直す。
        if (shownNotation != GameOptions.Notation && countUp == null)
            ShowCount(shownCount);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!showTooltip) return;
        UI_ResourceTooltip.Show(this);
        SetHoverOutline(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        UI_ResourceTooltip.Hide(this);
        SetHoverOutline(false);
    }

    void OnDisable()
    {
        StopCountUp();
        // 数え上げの途中で隠れたら、行き先の数で止めておく。
        if (modTween != null)
        {
            StopModTween();
            ShowCount(targetCount);
        }
        UI_ResourceTooltip.Hide(this);
        SetHoverOutline(false);
    }

    void SetHoverOutline(bool on)
    {
        if (obj_hoverOutline != null && obj_hoverOutline.activeSelf != on)
            obj_hoverOutline.SetActive(on);
    }

    private void Set_ResourceMod((ResourceType, BigInteger) _resourceMod)
    {
        if (_resourceMod.Item1 != resourceType) return;
        if (HiddenInRevenge) return;
        if (!this.gameObject.activeSelf) this.gameObject.SetActive(true);

        if (showOwnedConvert && resourceType == ResourceType.DD)
        {
            tmp_resourceCount.text = ConvertMine.OwnedText();
            return;
        }

        StartModCount(_resourceMod.Item2);
    }

    /// <summary>
    /// 今の数から count まで、0.2 秒かけて数え上げる。数は BigInteger のまま動かし、書き方は Get_BigintegerToString に任せる
    /// （単位の境目で「999.9 M」のような桁違いの数が出ないように。オプションの指数の表示にも従う）。
    /// 続けて増えたときは、前の数え上げを止めて、今出している数から数え直す。
    /// </summary>
    void StartModCount(BigInteger count)
    {
        StopModTween();
        var from = shownCount;
        targetCount = count;
        float rate = 0f;
        modScale = tmp_resourceCount.transform.DOScale(1.05f, 0.05f).SetEase(Ease.OutSine);
        modTween = DOTween.To(() => rate, x =>
            {
                rate = x;
                // 割合は 1/1000 刻みにして BigInteger で掛ける（PlayCountUp と同じ）。
                ShowCount(from + (count - from) * (BigInteger)Mathf.RoundToInt(rate * 1000f) / 1000);
            }, 1f, 0.2f)
            .OnComplete(() =>
            {
                modTween = null;
                ShowCount(count);
                modScale?.Kill();
                modScale = tmp_resourceCount.transform.DOScale(1f, 0.05f).SetEase(Ease.OutSine);
            });
    }

    void ShowCount(BigInteger count)
    {
        shownCount = count;
        shownNotation = GameOptions.Notation;
        tmp_resourceCount.text = StaticManager.Get_BigintegerToString(count);
    }

    void StopModTween()
    {
        modTween?.Kill();
        modTween = null;
        modScale?.Kill();
        modScale = null;
        if (tmp_resourceCount != null)
            tmp_resourceCount.transform.localScale = UnityEngine.Vector3.one;
    }

}
