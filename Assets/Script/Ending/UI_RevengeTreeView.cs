using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 復讐のツリーの画面（プレハブ Resources/Revenge/pf_ui_revengeTree）の部品の参照。動きは EndingHud が持つ。
/// ノードと線は、データ（EndingRuntime.Skills の x・y）に合わせて、ひな形（nodeTemplate・lineTemplate）から実行時に並べる。
/// ひな形は普通のスキルツリーのノードを写したもの。見た目を変えるときは、このプレハブの中のひな形と説明の箱を直す。
/// </summary>
public class UI_RevengeTreeView : MonoBehaviour
{
    [Header("上の欄")]
    public TextMeshProUGUI title;
    [Tooltip("にくしみの数")]
    public TextMeshProUGUI hate;
    public Button closeButton;
    public TextMeshProUGUI closeLabel;

    [Header("ツリー")]
    [Tooltip("線を置く親（ノードの後ろ）")]
    public RectTransform lineRoot;
    [Tooltip("ノードを置く親")]
    public RectTransform nodeRoot;
    [Tooltip("ノードのひな形（非表示のまま置いておく）。子の main に、普通のツリーのノードと同じ名前の部品（icon・obj_complete・obj_enhanceReady など）を持つ")]
    public RectTransform nodeTemplate;
    [Tooltip("線のひな形（非表示のまま置いておく）")]
    public Image lineTemplate;
    [Tooltip("ノードどうしの間隔（マス 1 つ分）")]
    public float nodeStep = 180f;
    [Tooltip("並び全体のずれ（上の見出しと重ならないように下げる）")]
    public Vector2 fieldOffset = new Vector2(0f, -190f);
    [Tooltip("取ったノードの枠と、取ったものどうしの線の色")]
    public Color learnedColor = new Color(0.86f, 0.2f, 0.18f, 1f);
    [Tooltip("まだ取っていない線の色")]
    public Color lineOff = Color.gray;

    [Header("説明の箱")]
    public RectTransform detail;
    public TextMeshProUGUI detailTitle;
    public TextMeshProUGUI detailDesc;
    [Tooltip("取ったときに出す「取った」の欄の文字")]
    public TextMeshProUGUI detailLevel;
    public Image detailLevelBack;
    public GameObject detailComplete;
    [Tooltip("値段の欄（にくしみのアイコンと数）")]
    public GameObject detailCost;
    public TextMeshProUGUI detailCostCount;
    public Color detailTitleColor = new Color(1f, 0.82f, 0.78f, 1f);
    [Tooltip("ワクチン（①・②）の名前の色")]
    public Color detailVaccineColor = new Color(0.65f, 1f, 0.7f, 1f);
    public Color detailTextColor = new Color(0.84f, 0.78f, 0.78f, 1f);
    [Tooltip("にくしみが足りないときの値段の色")]
    public Color detailShortOfColor = new Color(1f, 0.45f, 0.45f, 1f);
    public Color detailLearnedBack = new Color(0.45f, 0.12f, 0.11f, 1f);
}
