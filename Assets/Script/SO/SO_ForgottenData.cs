using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>わすれもの（物）が見つかる条件。</summary>
public enum ForgottenCondition
{
    /// <summary>資源を払って調べる。値段が 0 なら、タブを開いたときから見つかっている。</summary>
    Cost,
    /// <summary>スキルツリーのスキルを、すべて上限まで取ったときに見つかる。</summary>
    AllSkills,
}

/// <summary>わすれもの 1 つ。シート Forgotten の 1 行。</summary>
[Serializable]
public class ForgottenItem
{
    public int id; //1 から順。見つかる順で、セーブと文の key（forgotten.<id>.*）につながる
    public ForgottenCondition condition; //見つかる条件
    public ResourceType costResource; //調べるときに払う資源。condition が Cost のときだけ使う
    public long cost; //値段。0 なら最初から見つかっている

    /// <summary>タブを開いたときから見つかっている。</summary>
    public bool Free => condition == ForgottenCondition.Cost && cost <= 0;
}

/// <summary>
/// わすれもの（真相を匂わせる物）の一覧。スプレッドシートの Forgotten シートから読み込み、Resources/SO/SO_ForgottenData に入れる。
/// 並び順が見つかる順。文は Locale の forgotten.&lt;id&gt;.name・.text・.comment。仕様は LevelDesign/TrueStory.md。
/// </summary>
[CreateAssetMenu(menuName = "SO/ForgottenData")]
public class SO_ForgottenData : ScriptableObject
{
    public ForgottenItem[] items = Array.Empty<ForgottenItem>();

    public int Count => items != null ? items.Length : 0;

    /// <summary>index 番目（0 から）の物。範囲の外は null。</summary>
    public ForgottenItem Get(int index)
    {
        if (items == null || index < 0 || index >= items.Length) return null;
        return items[index];
    }

    /// <summary>
    /// Forgotten シート（見出しは id・costResource・cost・condition）の行で置き換える。
    /// 間違いが 1 つでもあれば、何も変えずに false を返し、error に理由を入れる。
    /// gviz は無いシート名を頼むと先頭のシートを返すので、見出しで見分ける。
    /// </summary>
    public bool TryImport(List<string[]> rows, out string error)
    {
        error = null;
        int idCol = -1, resourceCol = -1, costCol = -1, conditionCol = -1;
        if (rows != null && rows.Count > 0)
        {
            for (int c = 0; c < rows[0].Length; c++)
            {
                switch (Cell(rows[0], c).Trim('﻿'))
                {
                    case "id": idCol = c; break;
                    case "costResource": resourceCol = c; break;
                    case "cost": costCol = c; break;
                    case "condition": conditionCol = c; break;
                }
            }
        }
        if (idCol < 0 || resourceCol < 0 || costCol < 0 || conditionCol < 0)
        {
            error = "Forgotten シートが無いか、見出し（id・costResource・cost・condition）が足りません。";
            return false;
        }

        var list = new List<ForgottenItem>();
        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            string idText = Cell(row, idCol);
            string resourceText = Cell(row, resourceCol);
            string costText = Cell(row, costCol);
            string conditionText = Cell(row, conditionCol);
            // 4 列とも空の行は飛ばす（下の余った行や、右のメモだけの行）。
            if (idText == "" && resourceText == "" && costText == "" && conditionText == "") continue;

            int next = list.Count + 1;
            if (!TryNumber(idText, out long id) || id != next)
            {
                error = $"{next} 番目の行の id が「{idText}」です。1 から順に、抜けなく並べてください。";
                return false;
            }

            var item = new ForgottenItem { id = next, costResource = ResourceType.AA };
            if (conditionText == "")
                item.condition = ForgottenCondition.Cost;
            else if (Enum.TryParse(conditionText, out ForgottenCondition condition) && condition.ToString() == conditionText)
                item.condition = condition;
            else
            {
                error = $"id {next} の condition「{conditionText}」が読めません。空か AllSkills にしてください。";
                return false;
            }

            if (item.condition == ForgottenCondition.Cost)
            {
                long cost = 0;
                if (costText != "" && (!TryNumber(costText, out cost)))
                {
                    error = $"id {next} の cost「{costText}」が、0 以上の整数ではありません。";
                    return false;
                }
                item.cost = cost;
                if (cost > 0)
                {
                    // 数字も Enum.TryParse を通るので、名前で書かれているかも確かめる。
                    if (!Enum.TryParse(resourceText, out ResourceType resource) || resource.ToString() != resourceText)
                    {
                        error = $"id {next} の costResource「{resourceText}」が、資源の名前（AA〜FF）ではありません。";
                        return false;
                    }
                    item.costResource = resource;
                }
            }
            list.Add(item);
        }

        if (list.Count == 0)
        {
            error = "Forgotten シートに物の行がありません。";
            return false;
        }
        items = list.ToArray();
        return true;
    }

    /// <summary>読み込んだ中身の気になるところ（読み込みは止めない）。</summary>
    public List<string> Warnings()
    {
        var warnings = new List<string>();
        if (items == null) return warnings;
        foreach (var item in items)
        {
            if (item == null || item.condition != ForgottenCondition.Cost || item.cost <= 0) continue;
            // FF はゲーム全体で約 13 個しか手に入らず、スキルツリーで 12 個使う。
            if (item.costResource == ResourceType.FF)
                warnings.Add($"id {item.id} の値段に FF が使われています。FF はスキルツリーでほぼ使い切るので、ほかの資源にしてください。");
        }
        return warnings;
    }

    static string Cell(string[] row, int col)
    {
        return row != null && col < row.Length && row[col] != null ? row[col].Trim() : "";
    }

    /// <summary>整数を読む。gviz は表示どおりの文字を返すので、「1,280,000」や「100.0」も読めるようにする。</summary>
    static bool TryNumber(string text, out long value)
    {
        value = 0;
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;
        if (!decimal.TryParse(text, style, CultureInfo.InvariantCulture, out decimal number)) return false;
        if (number != decimal.Truncate(number) || number < 0m || number > long.MaxValue) return false;
        value = (long)number;
        return true;
    }
}
