using System.Windows;
using AppResources = Jot.App.Properties.Resources;
using Jot.App.Services;
using Jot.App.ViewModels;
using Jot.App.Views;

namespace Jot.App;

/// <summary>
/// アプリケーション
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// 多重起動を防ぐミューテックスの名前
    /// </summary>
    private const string _mutexName = @"Local\" + AppInfo.Name + ".SingleInstance";

    /// <summary>
    /// 多重起動を防ぐミューテックス
    /// </summary>
    private Mutex? _singleInstanceMutex;

    /// <summary>
    /// ミューテックスを取得しているか
    /// </summary>
    private bool _ownsMutex;

    /// <summary>
    /// エディタ画面の ViewModel
    /// </summary>
    private EditorViewModel? _viewModel;

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, _mutexName, out _ownsMutex);
        if (!_ownsMutex)
        {
            MessageBox.Show(AppResources.AlreadyRunning, AppInfo.Name);
            Shutdown();

            return;
        }

        DraftStore store = new(DraftStore.DefaultRootDirectory);
        _viewModel = new EditorViewModel(store, new WpfClipboardService());
        _viewModel.Restore();

        EditorWindow window = new(_viewModel);
        MainWindow = window;
        window.Show();
    }

    /// <inheritdoc />
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _viewModel?.SaveAll();
        base.OnSessionEnding(e);
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        if (_ownsMutex)
        {
            _singleInstanceMutex?.ReleaseMutex();
        }

        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
