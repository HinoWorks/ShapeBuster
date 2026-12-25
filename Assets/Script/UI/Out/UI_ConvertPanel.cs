using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI_Convert の参照を ConvertMine につなぐ。
/// 払える額のボタンも速度の強化も、変換中でも押せる。
/// </summary>
public class UI_ConvertPanel : MonoBehaviour
{
    [SerializeField] TMP_Text rateFrom;
    [SerializeField] TMP_Text rateTo;
    [SerializeField] TMP_Text depositedLabel;
    [SerializeField] TMP_Text returnsLabel;
    [SerializeField] TMP_Text timeLabel;
    [Tooltip("預けた分全体の進みのバーの中身。親の枠の幅に対する割合で伸ばすので、親の大きさは自由に変えてよい")]
    [SerializeField] RectTransform progressFill;
    [SerializeField] TMP_Text speedLabel;
    [SerializeField] TMP_Text nextSpeedLabel;
    [SerializeField] HButton[] depositButtons;
    [SerializeField] TMP_Text[] depositLabels;
    [SerializeField] HButton upgradeButton;
    [Tooltip("速度を上げる値段。SO_ConvertData（シート Convert）の値を出す")]
    [SerializeField] TMP_Text upgradeCostLabel;
    [Tooltip("速度を上げる値段の資源アイコン。払う資源の絵を SO_ResourceData から入れる")]
    [SerializeField] Image upgradeCostIcon;

    CanvasGroup group;
    bool wired;

    void Awake()
    {
        EnsureGroup();
        Wire();
        ApplyVisible(false);
    }

    public void Setup()
    {
        RefreshUnlock();
        Show(false);
    }

    public void RefreshUnlock()
    {
        if (!SkillTreeBonus.ConvertUnlocked)
            Show(false);
    }

    public void Show(bool show)
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
        ApplyVisible(show && SkillTreeBonus.ConvertUnlocked);
    }

    void ApplyVisible(bool visible)
    {
        EnsureGroup();
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
        if (visible)
            Refresh();
    }

    void EnsureGroup()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();
        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();
    }

    void Update()
    {
        if (!SkillTreeBonus.ConvertUnlocked) return;
        ConvertMine.Tick(Time.unscaledDeltaTime);
        if (group != null && group.alpha > 0f)
            Refresh();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
            ConvertMine.Flush();
    }

    void OnApplicationQuit()
    {
        ConvertMine.Flush();
    }

    void Wire()
    {
        if (wired) return;
        wired = true;

        if (depositButtons != null)
        {
            for (int i = 0; i < depositButtons.Length; i++)
            {
                int index = i;
                var button = depositButtons[i];
                if (button == null) continue;
                if (depositLabels != null && index < depositLabels.Length && depositLabels[index] != null
                    && index < ConvertMine.DepositAmounts.Length)
                    depositLabels[index].text = AmountLabel(ConvertMine.DepositAmounts[index]);
                // 預けられたかどうかで音を変えるので、ボタンの押した音は鳴らさない。
                button.ClickSE = SEType.None;
                button.onClick.AddListener(() => OnDeposit(index));
            }
        }

        if (upgradeButton != null)
        {
            upgradeButton.ClickSE = SEType.None;
            upgradeButton.onClick.AddListener(OnUpgrade);
        }
    }

    void OnDeposit(int index)
    {
        if (index < 0 || index >= ConvertMine.DepositAmounts.Length) return;
        if (ConvertMine.TryDeposit(ConvertMine.DepositAmounts[index]))
        {
            SoundManager.SE(SEType.UI_Purchase);
            Refresh();
            // 初めて預けたときは DD の表示がまだ隠れているので、ここで出す。
            UI_OutGameManager.Inst?.RefreshResourceCounters();
        }
        else
            SoundManager.SE(SEType.UI_Error);
    }

    void OnUpgrade()
    {
        if (ConvertMine.TryUpgradeSpeed())
        {
            SoundManager.SE(SEType.UI_Purchase);
            Refresh();
        }
        else
            SoundManager.SE(SEType.UI_Error);
    }

    void Refresh()
    {
        // 1 個を変換すると、いくつになるか（1 → 0.001）。所持の小数とそろえる。
        if (rateFrom != null) rateFrom.text = "1";
        if (rateTo != null) rateTo.text = (1m / ConvertMine.BitsPerUnit).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
        // 変換していないときは、0 や 00:00 を出さない。
        bool converting = ConvertMine.Converting;
        if (depositedLabel != null) depositedLabel.text = converting ? ConvertMine.Deposited.ToString() : "-";
        // 左の所持欄と同じく、1 個に満たない分も小数で足して出す。
        if (returnsLabel != null) returnsLabel.text = ConvertMine.OwnedText();
        if (timeLabel != null) timeLabel.text = converting ? ConvertMine.TimeText() : "";
        if (progressFill != null)
            progressFill.anchorMax = new Vector2(ConvertMine.TotalProgress, progressFill.anchorMax.y);
        SetSpeed(speedLabel, ConvertMine.Speed);
        SetSpeed(nextSpeedLabel, ConvertMine.NextSpeed);

        var owned = SaveLoader.Inst != null ? SaveLoader.Inst.Get_ResourceCount(ResourceType.AA) : 0;
        if (owned < 0) owned = 0;
        if (depositButtons != null)
        {
            for (int i = 0; i < depositButtons.Length; i++)
            {
                if (depositButtons[i] == null || i >= ConvertMine.DepositAmounts.Length) continue;
                depositButtons[i].Set_Interactable(owned >= ConvertMine.DepositAmounts[i]);
            }
        }

        if (upgradeButton != null)
            upgradeButton.Set_Interactable(ConvertMine.CanUpgradeSpeed());
        if (upgradeCostLabel != null)
            upgradeCostLabel.text = ConvertMine.SpeedLevel >= ConvertMine.MaxLevel ? "MAX" : ConvertMine.UpgradeCost.ToString("N0");
        if (upgradeCostIcon != null)
        {
            var data = SOLoader.ResourceData != null ? SOLoader.ResourceData.GetResourceData(ConvertMine.UpgradeResource) : null;
            if (data != null && data.icon != null)
                upgradeCostIcon.sprite = data.icon;
        }
    }

    /// <summary>「5 / 秒」の「秒」は数字用のフォントに無いので、今の言語のフォントで出す。</summary>
    static void SetSpeed(TMP_Text label, long speed)
    {
        if (label == null) return;
        Loc.UseFont(label);
        label.text = Loc.Format("ui.convert.perSec", speed);
    }

    static string AmountLabel(int amount)
    {
        if (amount >= 1000000) return "1m";
        if (amount >= 1000) return $"{amount / 1000}k";
        return amount.ToString();
    }
}
