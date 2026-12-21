using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Jot.App.Interop;
using AppResources = Jot.App.Properties.Resources;
using Jot.App.ViewModels;

namespace Jot.App.Views;

/// <summary>
/// エディタ画面
/// </summary>
public partial class EditorWindow : Window
{
    /// <summary>
    /// 最大化時にはみ出す分の補正
    /// </summary>
    private const double _maximizedMargin = 8;

    /// <summary>
    /// タブ列の余白
    /// </summary>
    private const double _tabAreaSpacing = 24;

    /// <summary>
    /// ViewModel
    /// </summary>
    private readonly EditorViewModel _viewModel;

    /// <summary>
    /// ViewModel を指定して作成する
    /// </summary>
    public EditorWindow(EditorViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        WindowCorner.Apply(this);

        Closing += EditorWindow_Closing;
        StateChanged += EditorWindow_StateChanged;
        SizeChanged += EditorWindow_SizeChanged;
        PreviewKeyDown += EditorWindow_PreviewKeyDown;
        Loaded += EditorWindow_Loaded;
    }

    private void UpdateTabAreaMaxWidth()
    {
        double reserved = AppTitlePanel.ActualWidth
            + AddButtonWidth()
            + CaptionButtonsWidth()
            + _tabAreaSpacing;
        TabScrollViewer.MaxWidth = Math.Max(0, ActualWidth - reserved);
    }

    private double AddButtonWidth()
    {
        return AddButton.ActualWidth + AddButton.Margin.Left + AddButton.Margin.Right;
    }

    private double CaptionButtonsWidth()
    {
        return MinimizeButton.ActualWidth + MaximizeButton.ActualWidth + CloseButton.ActualWidth;
    }

    private void ClearEditorUndoHistory()
    {
        EditorTextBox.IsUndoEnabled = false;
        EditorTextBox.IsUndoEnabled = true;
    }

    private void EditorWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _viewModel.SaveAll();
    }

    private void EditorWindow_StateChanged(object? sender, EventArgs e)
    {
        bool isMaximized = WindowState == WindowState.Maximized;
        RootBorder.Margin = new Thickness(isMaximized ? _maximizedMargin : 0);
        MaximizeButton.Content = isMaximized ? "\uE923" : "\uE922";
        AutomationProperties.SetName(MaximizeButton, isMaximized ? AppResources.Restore : AppResources.Maximize);
    }

    private void EditorWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateTabAreaMaxWidth();
    }

    private void EditorWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Tab) return;
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;

        ICommand command = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
            ? _viewModel.PrevTabCommand
            : _viewModel.NextTabCommand;
        command.Execute(null);
        e.Handled = true;
    }

    private void EditorWindow_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateTabAreaMaxWidth();
        EditorTextBox.Focus();
    }

    private void TabListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TabListBox.SelectedItem is not null)
        {
            TabListBox.ScrollIntoView(TabListBox.SelectedItem);
        }

        EditorTextBox.Focus();
        ClearEditorUndoHistory();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        SystemCommands.MinimizeWindow(this);
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);

            return;
        }

        SystemCommands.MaximizeWindow(this);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        SystemCommands.CloseWindow(this);
    }
}
