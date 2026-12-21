using System.IO;
using Jot.App.Models;
using Jot.App.Services;

namespace Jot.App.Tests;

public sealed class DraftStoreTests : IDisposable
{
    private const string _idA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string _idB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string _idC = "cccccccccccccccccccccccccccccccc";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "JotTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    [Fact]
    public void SaveAll_Load_RoundTripsTextOrderAndSelection()
    {
        DraftStore store = new(_root);
        store.SaveAll([new DraftData(_idB, "二\n本文"), new DraftData(_idA, "一")], _idA);

        SessionData session = new DraftStore(_root).Load();

        Assert.Equal([_idB, _idA], session.Drafts.Select(draft => draft.Id));
        Assert.Equal(["二\n本文", "一"], session.Drafts.Select(draft => draft.Text));
        Assert.Equal(_idA, session.SelectedDraftId);
    }

    [Fact]
    public void Delete_RemovesFileFromLoad()
    {
        DraftStore store = new(_root);
        store.SaveAll([new DraftData(_idA, "a"), new DraftData(_idB, "b")], _idA);

        store.Delete(_idA);

        Assert.False(File.Exists(Path.Combine(_root, "drafts", _idA + ".txt")));
        Assert.DoesNotContain(store.Load().Drafts, draft => draft.Id == _idA);
    }

    [Fact]
    public void Load_WithoutSessionFile_ReturnsDraftsOldestFirst()
    {
        Directory.CreateDirectory(Path.Combine(_root, "drafts"));
        string newer = Path.Combine(_root, "drafts", _idA + ".txt");
        string older = Path.Combine(_root, "drafts", _idB + ".txt");
        File.WriteAllText(newer, "new");
        File.WriteAllText(older, "old");
        File.SetLastWriteTimeUtc(newer, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(older, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        SessionData session = new DraftStore(_root).Load();

        Assert.Equal([_idB, _idA], session.Drafts.Select(draft => draft.Id));
    }

    [Fact]
    public void Load_BrokenSessionJson_StillReturnsDraftFiles()
    {
        Directory.CreateDirectory(Path.Combine(_root, "drafts"));
        File.WriteAllText(Path.Combine(_root, "drafts", _idA + ".txt"), "a");
        File.WriteAllText(Path.Combine(_root, "session.json"), "{ broken");

        SessionData session = new DraftStore(_root).Load();

        Assert.Single(session.Drafts);
    }

    [Fact]
    public void Load_IgnoresListedIdWithoutFile()
    {
        DraftStore store = new(_root);
        store.SaveAll([new DraftData(_idA, "a"), new DraftData(_idC, "c")], _idA);
        File.Delete(Path.Combine(_root, "drafts", _idC + ".txt"));

        SessionData session = store.Load();

        Assert.Equal([_idA], session.Drafts.Select(draft => draft.Id));
    }

    [Fact]
    public void Load_IgnoresInvalidFileName()
    {
        Directory.CreateDirectory(Path.Combine(_root, "drafts"));
        File.WriteAllText(Path.Combine(_root, "drafts", "abc.txt"), "x");

        Assert.Empty(new DraftStore(_root).Load().Drafts);
    }

    [Fact]
    public void SaveAll_WritesUtf8WithoutBom()
    {
        new DraftStore(_root).SaveAll([new DraftData(_idA, "あ")], _idA);

        byte[] bytes = File.ReadAllBytes(Path.Combine(_root, "drafts", _idA + ".txt"));

        Assert.False(bytes is [0xEF, 0xBB, 0xBF, ..]);
        Assert.Equal([0xE3, 0x81, 0x82], bytes);
    }
}
