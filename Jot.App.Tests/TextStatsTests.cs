using Jot.App.Services;

namespace Jot.App.Tests;

public class TextStatsTests
{
    [Theory]
    [InlineData("", 0)]
    [InlineData("あいう", 3)]
    [InlineData("a b\tc\r\nd", 4)]
    [InlineData("\u3000", 0)]
    [InlineData("😀", 1)]
    public void CountChars_ReturnsNonWhitespaceCount(string text, int expected)
    {
        Assert.Equal(expected, TextStats.CountChars(text));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("a", 1)]
    [InlineData("a\n", 2)]
    [InlineData("a\r\nb\r\nc", 3)]
    [InlineData("\n", 2)]
    public void CountLines_ReturnsLineCount(string text, int expected)
    {
        Assert.Equal(expected, TextStats.CountLines(text));
    }

    [Fact]
    public void MakeLabel_EmptyText_ReturnsUntitled()
    {
        Assert.Equal("無題 1", TextStats.MakeLabel("", 0));
    }

    [Fact]
    public void MakeLabel_WhitespaceOnly_ReturnsUntitledWithPosition()
    {
        Assert.Equal("無題 3", TextStats.MakeLabel("  \n\t\n", 2));
    }

    [Fact]
    public void MakeLabel_UsesFirstNonBlankLineTrimmed()
    {
        Assert.Equal("見出し", TextStats.MakeLabel("\n  見出し  \n本文", 0));
    }

    [Fact]
    public void MakeLabel_FourteenElements_IsKept()
    {
        string text = new('あ', 14);

        Assert.Equal(text, TextStats.MakeLabel(text, 0));
    }

    [Fact]
    public void MakeLabel_FifteenElements_IsTruncated()
    {
        Assert.Equal(new string('あ', 14) + "…", TextStats.MakeLabel(new string('あ', 15), 0));
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef", true)]
    [InlineData("0123456789ABCDEF0123456789abcdef", false)]
    [InlineData("0123456789abcdef0123456789abcde", false)]
    [InlineData("../x", false)]
    public void IsValidDraftId_ChecksFormat(string id, bool expected)
    {
        Assert.Equal(expected, TextStats.IsValidDraftId(id));
    }
}
