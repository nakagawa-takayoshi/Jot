using System.ComponentModel;
using System.IO;
using Jot.App.Services;
using Jot.App.ViewModels;

namespace Jot.App.Tests;

public sealed class EditorViewModelTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "JotTests", Guid.NewGuid().ToString("N"));

    private readonly FakeClipboard _clipboard = new();

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private EditorViewModel CreateRestored()
    {
        EditorViewModel viewModel = new(new DraftStore(_root), _clipboard);
        viewModel.Restore();

        return viewModel;
    }

    private static EditorViewModel WithThreeDrafts(EditorViewModel viewModel)
    {
        viewModel.AddDraftCommand.Execute(null);
        viewModel.AddDraftCommand.Execute(null);

        return viewModel;
    }

    [Fact]
    public void Restore_EmptyStore_HasOneSelectedDraft()
    {
        EditorViewModel viewModel = CreateRestored();

        Assert.Single(viewModel.Drafts);
        Assert.Same(viewModel.Drafts[0], viewModel.SelectedDraft);
    }

    [Fact]
    public void AddDraft_AppendsAndSelects()
    {
        EditorViewModel viewModel = CreateRestored();

        viewModel.AddDraftCommand.Execute(null);

        Assert.Equal(2, viewModel.DraftCount);
        Assert.Same(viewModel.Drafts[1], viewModel.SelectedDraft);
    }

    [Fact]
    public void CloseCurrent_Middle_SelectsLeftNeighbor()
    {
        EditorViewModel viewModel = WithThreeDrafts(CreateRestored());
        viewModel.SelectedDraft = viewModel.Drafts[1];

        viewModel.CloseCurrentCommand.Execute(null);

        Assert.Equal(2, viewModel.DraftCount);
        Assert.Same(viewModel.Drafts[0], viewModel.SelectedDraft);
    }

    [Fact]
    public void CloseCurrent_First_SelectsNewFirst()
    {
        EditorViewModel viewModel = WithThreeDrafts(CreateRestored());
        viewModel.SelectedDraft = viewModel.Drafts[0];
        DraftViewModel second = viewModel.Drafts[1];

        viewModel.CloseCurrentCommand.Execute(null);

        Assert.Same(second, viewModel.SelectedDraft);
    }

    [Fact]
    public void CloseCurrent_LastRemaining_LeavesEmptyDraft()
    {
        EditorViewModel viewModel = CreateRestored();
        string oldId = viewModel.Drafts[0].Id;

        viewModel.CloseCurrentCommand.Execute(null);

        Assert.Single(viewModel.Drafts);
        Assert.NotEqual(oldId, viewModel.Drafts[0].Id);
        Assert.Same(viewModel.Drafts[0], viewModel.SelectedDraft);
    }

    [Fact]
    public void CloseDraft_DeletesDraftFile()
    {
        EditorViewModel viewModel = WithThreeDrafts(CreateRestored());
        viewModel.SaveAll();
        DraftViewModel target = viewModel.Drafts[0];
        string path = Path.Combine(_root, "drafts", target.Id + ".txt");
        Assert.True(File.Exists(path));

        viewModel.CloseDraftCommand.Execute(target);

        Assert.False(File.Exists(path));
    }

    [Fact]
    public void NextTab_PrevTab_WrapAround()
    {
        EditorViewModel viewModel = WithThreeDrafts(CreateRestored());

        viewModel.NextTabCommand.Execute(null);
        Assert.Same(viewModel.Drafts[0], viewModel.SelectedDraft);

        viewModel.PrevTabCommand.Execute(null);
        Assert.Same(viewModel.Drafts[2], viewModel.SelectedDraft);
    }

    [Fact]
    public void TextChange_RaisesCountNotifications()
    {
        EditorViewModel viewModel = CreateRestored();
        List<string?> raised = [];
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        viewModel.SelectedDraft!.Text = "abc";

        Assert.Contains(nameof(EditorViewModel.CharCount), raised);
        Assert.Contains(nameof(EditorViewModel.LineCount), raised);
        Assert.Equal(3, viewModel.CharCount);
    }

    [Fact]
    public void Clear_CanExecuteFollowsText()
    {
        EditorViewModel viewModel = CreateRestored();
        Assert.False(viewModel.ClearCommand.CanExecute(null));

        viewModel.SelectedDraft!.Text = "a";

        Assert.True(viewModel.ClearCommand.CanExecute(null));
    }

    [Fact]
    public void CopyAll_Success_ChangesLabelUntilTextChanges()
    {
        EditorViewModel viewModel = CreateRestored();
        viewModel.SelectedDraft!.Text = "abc";

        viewModel.CopyAllCommand.Execute(null);

        Assert.Equal("コピーしました", viewModel.CopyLabel);
        Assert.Equal("abc", _clipboard.LastText);

        viewModel.SelectedDraft.Text = "abcd";

        Assert.Equal("全文コピー", viewModel.CopyLabel);
    }

    [Fact]
    public void CopyAll_ClipboardThrows_KeepsLabel()
    {
        EditorViewModel viewModel = CreateRestored();
        viewModel.SelectedDraft!.Text = "abc";
        _clipboard.ShouldThrow = true;

        viewModel.CopyAllCommand.Execute(null);

        Assert.Equal("全文コピー", viewModel.CopyLabel);
    }

    [Fact]
    public void SaveAll_Restore_RestoresTextOrderAndSelection()
    {
        EditorViewModel first = WithThreeDrafts(CreateRestored());
        first.Drafts[0].Text = "一";
        first.Drafts[1].Text = "二";
        first.Drafts[2].Text = "三";
        first.SelectedDraft = first.Drafts[1];
        first.SaveAll();

        EditorViewModel second = CreateRestored();

        Assert.Equal(["一", "二", "三"], second.Drafts.Select(draft => draft.Text));
        Assert.Equal("二", second.SelectedDraft?.Text);
    }

    [Fact]
    public void Label_UntitledNumberIsRenumberedWhenPreviousTabClosed()
    {
        EditorViewModel viewModel = CreateRestored();
        viewModel.AddDraftCommand.Execute(null);
        Assert.Equal("無題 2", viewModel.Drafts[1].Label);

        viewModel.CloseDraftCommand.Execute(viewModel.Drafts[0]);

        Assert.Equal("無題 1", viewModel.Drafts[0].Label);
    }

    private sealed class FakeClipboard : IClipboardService
    {
        public string? LastText { get; private set; }

        public bool ShouldThrow { get; set; }

        public void SetText(string text)
        {
            if (ShouldThrow) throw new InvalidOperationException();

            LastText = text;
        }
    }
}
