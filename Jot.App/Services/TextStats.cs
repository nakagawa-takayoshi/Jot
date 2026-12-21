using System.Globalization;
using System.Text;
using Jot.App.Properties;

namespace Jot.App.Services;

/// <summary>
/// 本文から統計値やラベルを求める
/// </summary>
public static class TextStats
{
    /// <summary>
    /// ラベルに表示するテキスト要素数の上限
    /// </summary>
    private const int _maxLabelElements = 14;

    /// <summary>
    /// ドラフト ID の桁数
    /// </summary>
    private const int _draftIdLength = 32;

    /// <summary>
    /// 空白を除いた文字数を数える
    /// </summary>
    public static int CountChars(string text)
    {
        int count = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune)) continue;

            count++;
        }

        return count;
    }

    /// <summary>
    /// 行数を数える
    /// </summary>
    public static int CountLines(string text)
    {
        if (text.Length < 1) return 0;

        return text.Count(character => character == '\n') + 1;
    }

    /// <summary>
    /// タブのラベルを作る
    /// </summary>
    /// <param name="text">本文</param>
    /// <param name="index">0 始まりのタブの位置</param>
    public static string MakeLabel(string text, int index)
    {
        string? firstLine = text
            .Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => 0 < line.Length);

        if (firstLine is null)
        {
            return string.Format(CultureInfo.CurrentCulture, Resources.UntitledLabel, index + 1);
        }

        return Truncate(firstLine);
    }

    /// <summary>
    /// ドラフト ID の形式として正しいか判定する
    /// </summary>
    public static bool IsValidDraftId(string id)
    {
        if (id.Length != _draftIdLength) return false;

        return id.All(character => character is (>= '0' and <= '9') or (>= 'a' and <= 'f'));
    }

    /// <summary>
    /// 新しいドラフト ID を作る
    /// </summary>
    public static string NewDraftId()
    {
        return Guid.NewGuid().ToString("N");
    }

    private static string Truncate(string line)
    {
        StringInfo info = new(line);
        if (info.LengthInTextElements <= _maxLabelElements) return line;

        return info.SubstringByTextElements(0, _maxLabelElements) + "…";
    }
}
