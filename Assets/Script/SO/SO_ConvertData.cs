using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>変換速度の 1 段。シート Convert の列名とフィールド名をそろえる。</summary>
[Serializable]
public class ConvertLevel
{
    public int level; //段。0 から順に並ぶ（配列の番号と同じ）
    public long speed; //1 秒に変換する AA の量
    public ResourceType costResource; //この段に上げるときに払う資源。0 段では使わない
    public long cost; //この段に上げる値段。0 段は 0
}

/// <summary>
/// 変換速度の段の一覧。スプレッドシートの Convert シートから読み込み、Resources/SO/SO_ConvertData に入れる。
/// 最大の段は、最後の行で決まる。
/// </summary>
[CreateAssetMenu(menuName = "SO/ConvertData")]
public class SO_ConvertData : ScriptableObject
{
    public ConvertLevel[] levels = Array.Empty<ConvertLevel>();

    /// <summary>上げられる最大の段。</summary>
    public int MaxLevel => Mathf.Max(0, levels != null ? levels.Length - 1 : 0);

    /// <summary>level 段の中身。範囲の外は、いちばん近い段。空なら null。</summary>
    public ConvertLevel Get(int level)
    {
        if (levels == null || levels.Length == 0) return null;
        return levels[Mathf.Clamp(level, 0, levels.Length - 1)];
    }

    /// <summary>
    /// Convert シート（見出しは level・speed・costResource・cost）の行で置き換える。
    /// 間違いが 1 つでもあれば、何も変えずに false を返し、error に理由を入れる。
    /// gviz は無いシート名を頼むと先頭のシートを返すので、見出しで見分ける。
    /// </summary>
    public bool TryImport(List<string[]> rows, out string error)
    {
        error = null;
        int levelCol = -1, speedCol = -1, resourceCol = -1, costCol = -1;
        if (rows != null && rows.Count > 0)
        {
            for (int c = 0; c < rows[0].Length; c++)
            {
                switch (Cell(rows[0], c).Trim('﻿'))
                {
                    case "level": levelCol = c; break;
                    case "speed": speedCol = c; break;
                    case "costResource": resourceCol = c; break;
                    case "cost": costCol = c; break;
                }
            }
        }
        if (levelCol < 0 || speedCol < 0 || resourceCol < 0 || costCol < 0)
        {
            error = "Convert シートが無いか、見出し（level・speed・costResource・cost）が足りません。";
            return false;
        }

        var list = new List<ConvertLevel>();
        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            string levelText = Cell(row, levelCol);
            string speedText = Cell(row, speedCol);
            string resourceText = Cell(row, resourceCol);
            string costText = Cell(row, costCol);
            // 4 列とも空の行は飛ばす（下の余った行や、右のメモだけの行）。
            if (levelText == "" && speedText == "" && resourceText == "" && costText == "") continue;

            int next = list.Count;
            if (!TryNumber(levelText, out long level) || level != next)
            {
                error = $"{next} 段の行があるはずの所の level が「{levelText}」です。0 から順に、抜けなく並べてください。";
                return false;
            }
            if (!TryNumber(speedText, out long speed) || speed <= 0)
            {
                error = $"{next} 段の speed「{speedText}」が、1 以上の整数ではありません。";
                return false;
            }

            var data = new ConvertLevel { level = next, speed = speed, costResource = ResourceType.EE };
            // 0 段は始めの速度なので、値段は要らない。
            if (next > 0)
            {
                if (!TryNumber(costText, out long cost) || cost <= 0)
                {
                    error = $"{next} 段の cost「{costText}」が、1 以上の整数ではありません。";
                    return false;
                }
                // 数字も Enum.TryParse を通るので、名前で書かれているかも確かめる。
                if (!Enum.TryParse(resourceText, out ResourceType resource) || resource.ToString() != resourceText)
                {
                    error = $"{next} 段の costResource「{resourceText}」が、資源の名前（AA〜FF）ではありません。";
                    return false;
                }
                data.cost = cost;
                data.costResource = resource;
            }
            list.Add(data);
        }

        if (list.Count == 0)
        {
            error = "Convert シートに段の行がありません。";
            return false;
        }
        levels = list.ToArray();
        return true;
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
