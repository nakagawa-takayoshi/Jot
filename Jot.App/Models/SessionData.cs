namespace Jot.App.Models;

/// <summary>
/// 保存対象のセッション情報
/// </summary>
/// <param name="Drafts">タブの左から順の下書き</param>
/// <param name="SelectedDraftId">選択中の下書きのドラフト ID</param>
public sealed record SessionData(IReadOnlyList<DraftData> Drafts, string? SelectedDraftId);
