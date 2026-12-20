using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 復讐のツリー（裏スキルツリー）の中身。スプレッドシートの Revenge シートから読み込み、Resources/SO/SO_RevengeData に入れる。
/// 1 行が 1 スキル。名前と説明は Locale の revenge.&lt;id&gt;.name・.desc。仕様は LevelDesign/TrueStory.md の 11 章。
/// 取ったスキルは並びの番号でセーブするので、行の並び（id 順）は変えない。スキルを足すときは下に足す。
/// アセットが無いか空のときは、EndingRuntime.DefaultSkills（コードの中の値）を使う。
/// </summary>
[CreateAssetMenu(menuName = "SO/RevengeData")]
public class SO_RevengeData : ScriptableObject
{
    /// <summary>セーブはビット（int）なので、31 個まで。</summary>
    public const int MaxSkills = 31;

    public RevengeSkill[] skills = Array.Empty<RevengeSkill>();

    public bool IsValid => skills != null && skills.Length > 0;

    static readonly string[] Headers = { "id", "stat", "value", "cost", "x", "y", "parent", "needsAll" };

    /// <summary>
    /// Revenge シート（見出しは id・stat・value・cost・x・y・parent・needsAll）の行で置き換える。ほかの列は読まない（メモに使える）。
    /// 間違いが 1 つでもあれば、何も変えずに false を返し、error に理由を入れる。
    /// gviz は無いシート名を頼むと先頭のシートを返すので、見出しで見分ける。
    /// </summary>
    public bool TryImport(List<string[]> rows, out string error)
    {
        error = null;
        var cols = new Dictionary<string, int>();
        if (rows != null && rows.Count > 0)
        {
            for (int c = 0; c < rows[0].Length; c++)
            {
                string head = Cell(rows[0], c).Trim('\uFEFF');
                if (Array.IndexOf(Headers, head) >= 0 && !cols.ContainsKey(head)) cols[head] = c;
            }
        }
        foreach (var head in Headers)
        {
            if (!cols.ContainsKey(head))
            {
                error = "Revenge シートが無いか、見出し（" + string.Join("・", Headers) + "）が足りません。";
                return false;
            }
        }

        var list = new List<RevengeSkill>();
        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            bool empty = true;
            foreach (var head in Headers)
                if (Cell(row, cols[head]) != "") { empty = false; break; }
            // 読む列がどれも空の行は飛ばす（下の余った行や、メモだけの行）。
            if (empty) continue;

            int next = list.Count + 1;
            string Get(string head) => Cell(row, cols[head]);

            if (!TryInt(Get("id"), out int id) || id != next)
            {
                error = $"{next} 番目の行の id が「{Get("id")}」です。1 から順に、抜けなく並べてください（取ったスキルは並びの番号でセーブしています）。";
                return false;
            }
            var skill = new RevengeSkill { id = id };

            string statText = Get("stat");
            // 数字も Enum.TryParse を通るので、名前で書かれているかも確かめる。
            if (!Enum.TryParse(statText, out RevengeStat stat) || stat.ToString() != statText || stat == RevengeStat.None)
            {
                error = $"id {id} の stat「{statText}」が読めません。{StatNames()} のどれかにしてください。";
                return false;
            }
            skill.stat = stat;

            if (!TryFloat(Get("value"), out skill.value))
            {
                error = $"id {id} の value「{Get("value")}」が数ではありません（50% なら 0.5 と書く）。";
                return false;
            }
            if (!TryLong(Get("cost"), out skill.cost))
            {
                error = $"id {id} の cost「{Get("cost")}」が、0 以上の整数ではありません。";
                return false;
            }
            if (!TryInt(Get("x"), out skill.x, true) || !TryInt(Get("y"), out skill.y, true))
            {
                error = $"id {id} の x・y（「{Get("x")}」「{Get("y")}」）が整数ではありません。";
                return false;
            }
            string parentText = Get("parent");
            if (parentText == "") skill.parent = 0;
            else if (!TryInt(parentText, out skill.parent))
            {
                error = $"id {id} の parent「{parentText}」が整数ではありません（根は 0 か空）。";
                return false;
            }
            string allText = Get("needsAll").ToUpperInvariant();
            if (allText == "" || allText == "FALSE" || allText == "0") skill.needsAll = false;
            else if (allText == "TRUE" || allText == "1") skill.needsAll = true;
            else
            {
                error = $"id {id} の needsAll「{Get("needsAll")}」が読めません。TRUE か空にしてください。";
                return false;
            }
            list.Add(skill);
        }

        if (list.Count == 0)
        {
            error = "Revenge シートにスキルの行がありません。";
            return false;
        }
        if (list.Count > MaxSkills)
        {
            error = $"スキルが {list.Count} 個あります。セーブの都合で {MaxSkills} 個までです。";
            return false;
        }

        var cells = new HashSet<long>();
        foreach (var skill in list)
        {
            if (skill.parent == skill.id || skill.parent < 0 || skill.parent > list.Count)
            {
                error = $"id {skill.id} の parent「{skill.parent}」が、ほかのスキルの id ではありません。";
                return false;
            }
            long cell = ((long)skill.x << 32) ^ (uint)skill.y;
            if (!cells.Add(cell))
            {
                error = $"id {skill.id} の位置（{skill.x},{skill.y}）に、ほかのスキルがもう置いてあります。";
                return false;
            }
        }
        // 前提をたどって根に着かない（輪になっている）スキルがないか。
        foreach (var skill in list)
        {
            int at = skill.id, steps = 0;
            while (at != 0 && steps++ <= list.Count)
                at = list[at - 1].parent;
            if (at != 0)
            {
                error = $"id {skill.id} の前提をたどると、輪になっていて根に着きません。";
                return false;
            }
        }

        // 名前と説明は Locale にあるので、ここには持たない。Locale に無いときに出す日本語だけ、コードの値から引き継ぐ。
        foreach (var skill in list)
        {
            foreach (var basis in EndingRuntime.DefaultSkills)
            {
                if (basis.id != skill.id) continue;
                skill.jaName = basis.jaName;
                skill.jaDesc = basis.jaDesc;
            }
        }

        skills = list.ToArray();
        return true;
    }

    /// <summary>読み込んだ中身の気になるところ（読み込みは止めない）。</summary>
    public List<string> Warnings()
    {
        var warnings = new List<string>();
        if (!IsValid) return warnings;
        int roots = 0;
        bool hurt = false, mortal = false;
        foreach (var skill in skills)
        {
            if (skill.parent == 0 && !skill.needsAll) roots++;
            if (skill.stat == RevengeStat.VaccineHurt) hurt = true;
            if (skill.stat == RevengeStat.VaccineMortal) mortal = true;
            if (!skill.needsAll && (skill.parent > 0 && skill.parent <= skills.Length))
            {
                var parent = skills[skill.parent - 1];
                if (Mathf.Abs(parent.x - skill.x) > 1 || Mathf.Abs(parent.y - skill.y) > 1)
                    warnings.Add($"id {skill.id} は、前提の id {parent.id} の隣のマスにありません（線が長くなります）。");
            }
        }
        if (roots != 1)
            warnings.Add($"根（parent が 0 か空のスキル）が {roots} 個あります。ふつうは 1 個（ワクチン①）。");
        if (!hurt) warnings.Add("VaccineHurt（ワクチン①）がありません。段 14 で、ほとんど攻撃が効かないままになります。");
        if (!mortal) warnings.Add("VaccineMortal（ワクチン②）がありません。段 14 のボスが、倒してもよみがえり続けます。");
        return warnings;
    }

    static string StatNames()
    {
        var names = new List<string>();
        foreach (RevengeStat stat in Enum.GetValues(typeof(RevengeStat)))
            if (stat != RevengeStat.None) names.Add(stat.ToString());
        return string.Join("・", names);
    }

    static string Cell(string[] row, int col)
    {
        return row != null && col >= 0 && col < row.Length && row[col] != null ? row[col].Trim() : "";
    }

    const NumberStyles Style = NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;

    /// <summary>gviz は表示どおりの文字を返すので、「1,280」や「100.0」も読めるようにする。</summary>
    static bool TryDecimal(string text, out decimal number)
    {
        return decimal.TryParse(text, Style, CultureInfo.InvariantCulture, out number);
    }

    static bool TryInt(string text, out int value, bool allowNegative = false)
    {
        value = 0;
        if (!TryDecimal(text, out decimal number)) return false;
        if (number != decimal.Truncate(number) || number > int.MaxValue || number < int.MinValue) return false;
        if (!allowNegative && number < 0m) return false;
        value = (int)number;
        return true;
    }

    static bool TryLong(string text, out long value)
    {
        value = 0;
        if (!TryDecimal(text, out decimal number)) return false;
        if (number != decimal.Truncate(number) || number < 0m || number > long.MaxValue) return false;
        value = (long)number;
        return true;
    }

    static bool TryFloat(string text, out float value)
    {
        value = 0f;
        if (!TryDecimal(text, out decimal number)) return false;
        value = (float)number;
        return true;
    }
}
