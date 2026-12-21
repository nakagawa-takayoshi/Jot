namespace Jot.App.Services;

/// <summary>
/// クリップボードへの書き込みを提供する
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// テキストをクリップボードに書き込む 失敗時は例外を投げることがある
    /// </summary>
    void SetText(string text);
}
