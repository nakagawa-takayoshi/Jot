using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Jot.App.Models;
using Jot.App.Properties;
using Jot.App.Services;

namespace Jot.App.ViewModels;

/// <summary>
/// エディタ画面全体の状態と操作
/// </summary>
public sealed partial class EditorViewModel : ObservableObject
{
    /// <summary>
    /// 下書きの保存先
    /// </summary>
    private readonly DraftStore _store;

    /// <summary>
    /// クリップボード
    /// </summary>
    private readonly IClipboardService _clipboard;

    /// <summary>
    /// 下書きの保存先とクリップボードを指定して作成する
    /// </summary>
    public EditorViewModel(DraftStore store, IClipboardService clipboard)
    {
        _store = store;
        _clipboard = clipboard;
        Drafts.CollectionChanged += Drafts_CollectionChanged;
    }

    /// <summary>
    /// タブの左から順の下書き
    /// </summary>
    public ObservableCollection<DraftViewModel> Drafts { get; } = [];

    /// <summary>
    /// 選択中の下書き
    /// </summary>
    [ObservableProperty]
    public partial DraftViewModel? SelectedDraft { get; set; }

    /// <summary>
    /// 選択中の下書きの文字数
    /// </summary>
    public int CharCount => TextStats.CountChars(SelectedDraft?.Text ?? "");

    /// <summary>
    /// 選択中の下書きの行数
    /// </summary>
    public int LineCount => TextStats.CountLines(SelectedDraft?.Text ?? "");

    /// <summary>
    /// 下書きの件数
    /// </summary>
    public int DraftCount => Drafts.Count;

    /// <summary>
    /// 全文コピーボタンのラベル
    /// </summary>
    [ObservableProperty]
    public partial string CopyLabel { get; private set; } = Resources.CopyAll;

    /// <summary>
    /// 保存された下書きを復元する 起動時に1回だけ呼ぶ
    /// </summary>
    public void Restore()
    {
        SessionData session = _store.Load();

        Drafts.Clear();
        foreach (DraftData data in session.Drafts)
        {
            Drafts.Add(new DraftViewModel(data.Id, data.Text));
        }

        if (Drafts.Count < 1)
        {
            AddDraft();

            return;
        }

        SelectedDraft = Drafts.FirstOrDefault(draft => draft.Id == session.SelectedDraftId) ?? Drafts[0];
    }

    /// <summary>
    /// 全下書きとセッション情報を保存する
    /// </summary>
    public void SaveAll()
    {
        List<DraftData> drafts = Drafts.Select(draft => new DraftData(draft.Id, draft.Text)).ToList();
        _store.SaveAll(drafts, SelectedDraft?.Id);
    }

    [RelayCommand]
    private void AddDraft()
    {
        DraftViewModel draft = new(TextStats.NewDraftId(), "");
        Drafts.Add(draft);
        SelectedDraft = draft;
    }

    [RelayCommand]
    private void CloseDraft(DraftViewModel? draft)
    {
        if (draft is null) return;

        int index = Drafts.IndexOf(draft);
        if (index < 0) return;

        _store.Delete(draft.Id);
        bool wasSelected = ReferenceEquals(SelectedDraft, draft);
        Drafts.RemoveAt(index);

        if (Drafts.Count < 1)
        {
            AddDraft();

            return;
        }

        if (!wasSelected) return;

        SelectedDraft = Drafts[Math.Max(index - 1, 0)];
    }

    [RelayCommand]
    private void CloseCurrent()
    {
        CloseDraft(SelectedDraft);
    }

    [RelayCommand]
    private void NextTab()
    {
        MoveSelection(1);
    }

    [RelayCommand]
    private void PrevTab()
    {
        MoveSelection(-1);
    }

    [RelayCommand]
    private void CopyAll()
    {
        string text = SelectedDraft?.Text ?? "";
        if (text.Length < 1) return;

        try
        {
            _clipboard.SetText(text);
            CopyLabel = Resources.Copied;
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear()
    {
        if (SelectedDraft is null) return;

        SelectedDraft.Text = "";
    }

    private bool CanClear()
    {
        return 0 < SelectedDraft?.Text.Length;
    }

    partial void OnSelectedDraftChanged(DraftViewModel? oldValue, DraftViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.PropertyChanged -= SelectedDraft_PropertyChanged;
        }

        if (newValue is not null)
        {
            newValue.PropertyChanged += SelectedDraft_PropertyChanged;
        }

        NotifySelectedTextChanged();
    }

    private void MoveSelection(int step)
    {
        if (Drafts.Count < 2) return;
        if (SelectedDraft is null) return;

        int index = Drafts.IndexOf(SelectedDraft);
        int next = (index + step + Drafts.Count) % Drafts.Count;
        SelectedDraft = Drafts[next];
    }

    private void NotifySelectedTextChanged()
    {
        OnPropertyChanged(nameof(CharCount));
        OnPropertyChanged(nameof(LineCount));
        CopyLabel = Resources.CopyAll;
        ClearCommand.NotifyCanExecuteChanged();
    }

    private void Drafts_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        for (int index = 0; index < Drafts.Count; index++)
        {
            Drafts[index].Index = index;
        }

        OnPropertyChanged(nameof(DraftCount));
    }

    private void SelectedDraft_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DraftViewModel.Text)) return;

        NotifySelectedTextChanged();
    }
}
