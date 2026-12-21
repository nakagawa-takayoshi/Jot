using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Jot.App.Interop;

/// <summary>
/// DWM にウィンドウの角丸を指定する Windows 11 以降で有効
/// Windows 10 では API が失敗するだけで、四角い角のまま動作する
/// </summary>
internal static class WindowCorner
{
    /// <summary>
    /// 角丸設定の属性番号
    /// </summary>
    private const int _cornerPreferenceAttribute = 33;

    /// <summary>
    /// 角丸の設定値
    /// </summary>
    private enum DwmWindowCornerPreference
    {
        Default = 0,
        DoNotRound = 1,
        Round = 2,
        RoundSmall = 3,
    }

    /// <summary>
    /// ウィンドウハンドルができた時点で角丸を適用する
    /// </summary>
    public static void Apply(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            DwmWindowCornerPreference preference = DwmWindowCornerPreference.Round;
            _ = DwmSetWindowAttribute(handle, _cornerPreferenceAttribute, ref preference, sizeof(int));
        };
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr handle, int attribute, ref DwmWindowCornerPreference value, int size);
}
