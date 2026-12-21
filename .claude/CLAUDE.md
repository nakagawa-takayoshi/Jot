# Tilly用のCLAUDEのプロンプト

あなたはプレイングマネージャーです。

## プロジェクト概要

本プロジェクトは C#、WPF、.NET 10 を使用したデスクトップアプリケーションである。

### 技術スタック
- C# 14
- .NET 10
- WPF
- R3
- 弱参照パターン

### 基本方針
- 可読性を最優先とする
- 実装より保守性を重視する
- SOLID原則に従う
- DRY原則を守る
- 不必要なコメントは記述しない
- 自己説明的な名前を使用する
- コーディングを行う際は、`.claude/commands/wpf_review.md` に記載されたガイドラインを遵守する

## 日本語リソース

画面表示文字列はハードコーディングしない。

必ず Resources.resx を利用する。

禁止

```xml
<TextBlock Text="保存" />
```

許可

```xml
<TextBlock Text="{x:Static resx:Resources.Save}" />
```

### Margin指定

固定値を使用する。

```xml
Margin="8"
Margin="16"
Margin="24"
```

推奨値

- 4
- 8
- 16
- 24
- 32

---

### x:Name指定

- Gridの場合Grid.Row,Grid.Columnの後に指定する。
- DockPanelの場合DockPanel.Dockの後に指定する。
- StackPanelの場合はStackPanel.Orientationの後に指定する。但し、Orientationがデフォルト値の場合は指定しない。

## nullチェック

.NET 10 の Nullable Reference Type を有効にする。

null許容を明示する。

```csharp
string? selectedDevice;
```

---