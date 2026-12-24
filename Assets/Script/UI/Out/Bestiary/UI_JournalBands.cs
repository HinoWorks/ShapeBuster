using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「にっき」のページの見出しに、横いっぱいの薄い帯を敷く。日ごとの区切りを、スクロール中もひと目で分かるようにする。
/// 図鑑の日記の欄（tmp_diary）と、ワクチンの記録の欄（UI_VaccineManager の tmp_log）に実行時に付ける。見出しは文の中の link（<see cref="JournalRuntime.TitleLink"/>）で見つけるので、
/// 図鑑のほかの項目の文には何も出ない。
/// 日記の欄はスクロールの中身そのものなので、帯は文字の子にして一緒に動かす（文字の上に重なるぶん、色を薄くする）。
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class UI_JournalBands : MonoBehaviour
{
    // 帯の濃さ。色は見出しの文字の色に合わせる。
    const float BandAlpha = 0.13f;
    // 見出しの文字の上下に足す幅。
    const float PadY = 3f;

    TextMeshProUGUI label;
    readonly List<RectTransform> bands = new();
    bool dirty = true;

    void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
    }

    void OnEnable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        dirty = true;
    }

    void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
    }

    // 文字の組み直しの最中に部品を足すと Unity が警告を出すので、ここでは印だけ付けて LateUpdate で置く。
    void OnTextChanged(Object changed)
    {
        if (changed == label) dirty = true;
    }

    void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        Place();
    }

    void Place()
    {
        var info = label.textInfo;
        int used = 0;
        for (int i = 0; info != null && i < info.linkCount; i++)
        {
            var link = info.linkInfo[i];
            if (link.linkTextLength <= 0 || link.GetLinkID() != JournalRuntime.TitleLink) continue;
            var first = info.characterInfo[link.linkTextfirstCharacterIndex];
            var band = Band(used++);
            Color color = first.color;
            color.a = BandAlpha;
            band.GetComponent<Image>().color = color;
            // 欄の上端からの位置で置く（欄の高さが変わってもずれない）。
            float top = first.ascender - label.rectTransform.rect.yMax + PadY;
            float bottom = first.descender - label.rectTransform.rect.yMax - PadY;
            band.anchoredPosition = new Vector2(0f, top);
            band.sizeDelta = new Vector2(band.sizeDelta.x, top - bottom);
        }
        for (int i = 0; i < bands.Count; i++)
            bands[i].gameObject.SetActive(i < used);
    }

    RectTransform Band(int index)
    {
        while (bands.Count <= index)
        {
            var go = new GameObject("band_" + bands.Count, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            // 欄の左右の余白まで届かせる。はみ出したぶんは欄の枠で切れる。
            rect.sizeDelta = new Vector2(12f, 0f);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            bands.Add(rect);
        }
        return bands[index];
    }
}
