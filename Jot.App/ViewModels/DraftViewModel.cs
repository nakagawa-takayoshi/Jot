using CommunityToolkit.Mvvm.ComponentModel;
using Jot.App.Services;

namespace Jot.App.ViewModels;

/// <summary>
/// タブ1枚ぶんの下書き
/// </summary>
public sealed partial class DraftViewModel : ObservableObject
{
    /// <summary>
    /// 下書きを作成する
    /// </summary>
    public DraftViewModel(string id, string text)
    {
        Id = id;
        Text = text;
    }

    /// <summary>
    /// ドラフト ID
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// 本文
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial string Text { get; set; }

    /// <summary>
    /// 0 始まりのタブの位置
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial int Index { get; set; }

    /// <summary>
    /// タブに表示するラベル
    /// </summary>
    public string Label => TextStats.MakeLabel(Text, Index);
}
