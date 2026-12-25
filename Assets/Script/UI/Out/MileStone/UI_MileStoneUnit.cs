using System.Numerics;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// マイルストーン1件。mission に内容と進捗、reward に受け取るボーナスを出す。
/// 報酬欄は、受け取り済みの合計（tmp_paramNow）と、次に受け取ると増える量（tmp_delta）を出す。
/// claim は、いま表示している目標へ到達しているときだけ押せる。
/// まだ持っていないボールの項目は obj_locked で覆い、中身も書かない。
/// </summary>
public class UI_MileStoneUnit : MonoBehaviour
{
    [SerializeField] int milestoneId;
    [SerializeField] TextMeshProUGUI tmp_description;
    [SerializeField] TextMeshProUGUI tmp_now;
    [SerializeField] TextMeshProUGUI tmp_target;
    [SerializeField] Image image_fill;
    [SerializeField] Image image_icon; //何を数えるかの絵。SO_MilestoneData の icon
    [SerializeField] TextMeshProUGUI tmp_bonusName;
    [Tooltip("受け取り済みの段階の合計")]
    [SerializeField] TextMeshProUGUI tmp_paramNow;
    [Tooltip("次の段階を受け取ると増える量。全部受け取ったら MAX")]
    [SerializeField] TextMeshProUGUI tmp_delta;
    [SerializeField] HButton button_claim;
    [Tooltip("まだ持っていないボールの項目を覆う板")]
    [SerializeField] GameObject obj_locked;

    CompositeDisposable disposable;

    public int MilestoneId => milestoneId;

    void Awake()
    {
        Resolve();
        if (button_claim != null)
        {
            // 受け取れたかどうかで音を変えるので、ボタンの押した音は鳴らさない。
            button_claim.ClickSE = SEType.None;
            button_claim.onClick.AddListener(OnClickClaim);
        }
    }

    void OnEnable()
    {
        disposable?.Dispose();
        disposable = new CompositeDisposable();
        MilestoneRuntime.ProgressChanged.Subscribe(OnProgress).AddTo(disposable);
        Loc.Changed += OnLanguage;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= OnLanguage;
        disposable?.Dispose();
        disposable = null;
    }

    void OnLanguage(GameLanguage _)
    {
        Refresh();
    }

    public void SetMilestone(int id)
    {
        milestoneId = id;
        if (isActiveAndEnabled)
            Refresh();
    }

    public void Refresh()
    {
        if (!MilestoneRuntime.TryGetState(milestoneId, out var state))
        {
            ApplyEmpty();
            return;
        }

        Apply(state);
    }

    void OnProgress(MilestoneProgressChange change)
    {
        if (!MilestoneRuntime.TryGetState(milestoneId, out var state)) return;
        bool sameCounter = change.track == state.track && change.key == state.trackKey;
        bool claimed = change.track == MilestoneTrack.ClaimedTier && change.key == milestoneId;
        if (!sameCounter && !claimed) return;
        Apply(state);
    }

    void OnClickClaim()
    {
        if (!MilestoneRuntime.TryClaim(milestoneId))
        {
            SoundManager.SE(SEType.UI_Error);
            return;
        }
        SoundManager.SE(SEType.UI_Purchase);
        Refresh();
    }

    void Apply(MilestoneState state)
    {
        SetLocked(state.isLocked);
        if (state.isLocked)
        {
            // 板の下にも、名前や効果を残さない。
            ClearContents();
            return;
        }

        Loc.UseFont(tmp_description);
        Loc.UseFont(tmp_bonusName);
        tmp_description.SetText(Loc.Content(Loc.MilestoneTitle(state.id), state.title));
        tmp_now.SetText(FormatAmount(state.unit, state.progress));
        tmp_target.SetText(FormatAmount(state.unit, state.nextThreshold));
        image_fill.fillAmount = state.ratioToNext;
        tmp_bonusName.SetText(Loc.Content(Loc.MilestoneBonus(state.id), state.bonusLabel));
        // 単位の「個」「秒」「倍」は数字用のフォントに無いので、今の言語のフォントで出す。
        if (tmp_paramNow != null)
        {
            Loc.UseFont(tmp_paramNow);
            tmp_paramNow.SetText(state.FormatCurrent());
        }
        if (tmp_delta != null)
        {
            Loc.UseFont(tmp_delta);
            tmp_delta.SetText(state.isComplete ? "MAX" : state.FormatPerTier());
        }
        button_claim.Set_Interactable(state.canClaim);
        ApplyIcon(state.id);
    }

    void ApplyIcon(int id)
    {
        if (image_icon == null) return;
        Sprite icon = MilestoneCatalog.TryGet(id, out var def) ? def.icon : null;
        image_icon.sprite = icon;
        image_icon.enabled = icon != null;
    }

    void SetLocked(bool locked)
    {
        if (obj_locked != null)
            obj_locked.SetActive(locked);
    }

    void ApplyEmpty()
    {
        SetLocked(false);
        ClearContents();
    }

    void ClearContents()
    {
        tmp_description.SetText(string.Empty);
        tmp_now.SetText(string.Empty);
        tmp_target.SetText(string.Empty);
        image_fill.fillAmount = 0f;
        tmp_bonusName.SetText(string.Empty);
        if (tmp_paramNow != null)
            tmp_paramNow.SetText(string.Empty);
        if (tmp_delta != null)
            tmp_delta.SetText(string.Empty);
        button_claim.Set_Interactable(false);
        ApplyIcon(-1);
    }

    void Resolve()
    {
        if (tmp_description == null)
            tmp_description = FindText("mission/tmp_description");
        if (tmp_now == null)
            tmp_now = FindText("mission/gauge/tmp_now");
        if (tmp_target == null)
            tmp_target = FindText("mission/gauge/tmp_target");
        if (image_fill == null)
        {
            var fill = transform.Find("mission/gauge/fill");
            if (fill != null)
                image_fill = fill.GetComponent<Image>();
        }
        if (button_claim == null)
            button_claim = GetComponentInChildren<HButton>(true);
    }

    TextMeshProUGUI FindText(string path)
    {
        var child = transform.Find(path);
        return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
    }

    static string FormatAmount(MilestoneUnit unit, BigInteger value)
    {
        if (value < 0) value = BigInteger.Zero;
        if (unit == MilestoneUnit.Seconds)
            return FormatSeconds(value);
        // 値はクリアしたステージの数。0 から数えるステージ番号にして出す。
        if (unit == MilestoneUnit.Stage)
            return value <= 0 ? "-" : (value - 1).ToString();
        return StaticManager.Get_BigintegerToString(value);
    }

    static string FormatSeconds(BigInteger value)
    {
        if (value > int.MaxValue)
            return StaticManager.Get_BigintegerToString(value);

        int seconds = (int)value;
        if (seconds < 60) return seconds.ToString();

        int minutes = seconds / 60;
        int remain = seconds % 60;
        if (minutes < 60)
            return $"{minutes}:{remain:00}";

        int hours = minutes / 60;
        minutes %= 60;
        return $"{hours}:{minutes:00}:{remain:00}";
    }
}
