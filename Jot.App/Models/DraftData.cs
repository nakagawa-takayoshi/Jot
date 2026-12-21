namespace Jot.App.Models;

/// <summary>
/// 保存対象の下書き1件
/// </summary>
/// <param name="Id">ドラフト ID</param>
/// <param name="Text">本文</param>
public sealed record DraftData(string Id, string Text);
