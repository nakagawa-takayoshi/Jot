using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Jot.App.Models;

namespace Jot.App.Services;

/// <summary>
/// 下書きと session.json をファイルに保存・復元する
/// </summary>
public sealed class DraftStore
{
    /// <summary>
    /// セッションファイル名
    /// </summary>
    private const string _sessionFileName = "session.json";

    /// <summary>
    /// 下書きフォルダ名
    /// </summary>
    private const string _draftsDirectoryName = "drafts";

    /// <summary>
    /// 本文ファイルの拡張子
    /// </summary>
    private const string _draftExtension = ".txt";

    /// <summary>
    /// session.json のバージョン
    /// </summary>
    private const int _sessionVersion = 1;

    /// <summary>
    /// BOM なし UTF-8
    /// </summary>
    private static readonly UTF8Encoding _utf8 = new(false);

    /// <summary>
    /// JSON の読み書き設定
    /// </summary>
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    /// <summary>
    /// 下書きフォルダのパス
    /// </summary>
    private readonly string _draftsDirectory;

    /// <summary>
    /// session.json のパス
    /// </summary>
    private readonly string _sessionPath;

    /// <summary>
    /// 保存フォルダを指定して作成する
    /// </summary>
    public DraftStore(string rootDirectory)
    {
        RootDirectory = rootDirectory;
        _draftsDirectory = Path.Combine(rootDirectory, _draftsDirectoryName);
        _sessionPath = Path.Combine(rootDirectory, _sessionFileName);
    }

    /// <summary>
    /// 既定の保存フォルダ
    /// </summary>
    public static string DefaultRootDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppInfo.Name);

    /// <summary>
    /// 保存フォルダ
    /// </summary>
    public string RootDirectory { get; }

    /// <summary>
    /// 保存された下書きを読み込む
    /// </summary>
    public SessionData Load()
    {
        List<DraftData> drafts = [];
        HashSet<string> loadedIds = [];

        SessionFile? session = ReadSessionFile();
        string? selectedDraftId = session?.SelectedDraftId;
        foreach (string id in session?.Drafts ?? [])
        {
            if (!TextStats.IsValidDraftId(id)) continue;
            if (!loadedIds.Add(id)) continue;

            string? text = ReadDraftText(DraftPath(id));
            if (text is null) continue;

            drafts.Add(new DraftData(id, text));
        }

        foreach (string path in FindUnlistedDraftPaths(loadedIds))
        {
            string? text = ReadDraftText(path);
            if (text is null) continue;

            drafts.Add(new DraftData(Path.GetFileNameWithoutExtension(path), text));
        }

        return new SessionData(drafts, selectedDraftId);
    }

    /// <summary>
    /// 下書きとセッション情報を保存する
    /// </summary>
    public void SaveAll(IReadOnlyList<DraftData> drafts, string? selectedDraftId)
    {
        foreach (DraftData draft in drafts)
        {
            if (!TextStats.IsValidDraftId(draft.Id)) continue;

            WriteAtomically(DraftPath(draft.Id), draft.Text);
        }

        SessionFile session = new()
        {
            Version = _sessionVersion,
            Drafts = drafts.Select(draft => draft.Id).ToList(),
            SelectedDraftId = selectedDraftId,
        };
        WriteAtomically(_sessionPath, JsonSerializer.Serialize(session, _jsonOptions));
    }

    /// <summary>
    /// 下書きの本文ファイルを削除する
    /// </summary>
    public void Delete(string draftId)
    {
        if (!TextStats.IsValidDraftId(draftId)) return;

        try
        {
            File.Delete(DraftPath(draftId));
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }

    private string DraftPath(string draftId)
    {
        return Path.Combine(_draftsDirectory, draftId + _draftExtension);
    }

    private SessionFile? ReadSessionFile()
    {
        try
        {
            if (!File.Exists(_sessionPath)) return null;

            string json = File.ReadAllText(_sessionPath, _utf8);

            return JsonSerializer.Deserialize<SessionFile>(json, _jsonOptions);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);

            return null;
        }
    }

    private static string? ReadDraftText(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;

            return File.ReadAllText(path, _utf8);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);

            return null;
        }
    }

    private List<string> FindUnlistedDraftPaths(HashSet<string> loadedIds)
    {
        try
        {
            if (!Directory.Exists(_draftsDirectory)) return [];

            return Directory
                .EnumerateFiles(_draftsDirectory, "*" + _draftExtension)
                .Where(path => TextStats.IsValidDraftId(Path.GetFileNameWithoutExtension(path)))
                .Where(path => !loadedIds.Contains(Path.GetFileNameWithoutExtension(path)))
                .OrderBy(path => File.GetLastWriteTimeUtc(path))
                .ToList();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);

            return [];
        }
    }

    private static void WriteAtomically(string destination, string content)
    {
        try
        {
            string? directory = Path.GetDirectoryName(destination);
            if (directory is not null)
            {
                Directory.CreateDirectory(directory);
            }

            string temporary = destination + ".tmp";
            File.WriteAllText(temporary, content, _utf8);
            File.Move(temporary, destination, overwrite: true);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }

    /// <summary>
    /// session.json の内容
    /// </summary>
    private sealed class SessionFile
    {
        public int Version { get; set; }

        public List<string> Drafts { get; set; } = [];

        public string? SelectedDraftId { get; set; }
    }
}
