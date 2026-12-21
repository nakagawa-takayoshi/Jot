using System.Windows;

namespace Jot.App.Services;

/// <summary>
/// WPF のクリップボードを使う実装
/// </summary>
public sealed class WpfClipboardService : IClipboardService
{
    /// <inheritdoc />
    public void SetText(string text)
    {
        Clipboard.SetText(text);
    }
}
