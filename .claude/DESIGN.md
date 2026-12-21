# Jot 実装設計書

> **この文書の読み手**：実装を担当する Claude（Claude Code）。
> **この文書の使い方**
> 1. 本書に書かれたことは **すべて決定事項** として、そのとおりに実装する。
> 2. 「10. 未決事項」に載っているものは **実装しない**。
> 3. 本書に書かれていない判断が必要になったら、推測で実装せず **質問する**。ただし、本書の意図から一意に決まる細部（private メソッドの分け方、ローカル変数名など）は任せる。
> 4. クラス名・プロパティ名・コマンド名・ファイル名・リソースキーは **本書の綴りどおり** にする（XAML とテストが名前で参照するため）。
> 5. 作業は「11. 実装手順」の順で進め、各ステップの完了条件を満たしてから次へ進む。

---

## 0. 用語

| 用語 | 意味 |
|---|---|
| 下書き（Draft） | タブ1枚ぶんのテキスト。1つの下書き = 1つのタブ = 1つの一時ファイル |
| 選択中の下書き | 今エディタに表示されているタブの下書き |
| 保存フォルダ | `%LOCALAPPDATA%\Jot\`（`AppInfo.Name` を使って組み立てる） |
| ドラフト ID | 下書きを識別する GUID 文字列。`Guid.NewGuid().ToString("N")`（ハイフンなし小文字32桁） |

---

## 1. 概要

- 下書きを書くための、シンプルな Windows 用テキストエディタ。アプリ名「Jot」は **仮称**。
- タブで下書きを複数持てる。
- 「名前を付けて保存」「開く」は **ない**。下書きはアプリ終了時に一時ファイルへ自動保存され、次回起動時に復元される。
- タブを閉じると、その下書きの一時ファイルは即座に削除される。

---

## 2. 開発環境・技術スタック

| 項目 | 内容 |
|---|---|
| IDE | Visual Studio 2026（.NET 11 SDK を含む最新版） |
| 言語 | C# 15（.NET 11 の既定。`LangVersion` は原則指定しない。例外は 2.2） |
| UI | WPF |
| ターゲット | `net11.0-windows` |
| 対象 OS | Windows 11（主対象）。Windows 10 でも動作する（ウィンドウの角が丸くならないだけ） |
| アーキテクチャ | MVVM（CommunityToolkit.Mvvm のソースジェネレーターを使う） |
| ソリューション形式 | `Jot.slnx` |

### 2.1 NuGet パッケージ

| プロジェクト | パッケージ | 備考 |
|---|---|---|
| `Jot` | `CommunityToolkit.Mvvm` | 追加時点の最新安定版（8.4 以降）を **固定バージョン** で指定する |
| `Jot.Tests` | xUnit 一式 | Visual Studio 2026 の「xUnit テスト プロジェクト」テンプレートが入れるものをそのまま使う |

- 上記以外のパッケージは **追加しない**（DI コンテナ、R3、ReactiveProperty、Microsoft.Xaml.Behaviors、MahApps、ModernWpf などを入れない）。
- WPF 組み込みの Fluent テーマ（`ThemeMode`）は **使わない**。見た目はすべて本書のスタイルで定義する。

### 2.2 CommunityToolkit.Mvvm の書き方（統一ルール）

- `[ObservableProperty]` は **partial プロパティ** に付ける（フィールドには付けない）。

  ```csharp
  [ObservableProperty]
  public partial string Text { get; set; } = "";
  ```

- ビルドで `MVVMTK0041`（言語バージョンが preview でない）が出た場合に限り、`Jot.csproj` に `<LangVersion>preview</LangVersion>` を追加する。出なければ追加しない。
- コマンドは `[RelayCommand]` で生成する。生成されるプロパティ名は「メソッド名 + `Command`」（例：`AddDraft()` → `AddDraftCommand`）。
- ViewModel は `ObservableObject` を継承する `partial class` にする。
- `INotifyPropertyChanged` の手書き実装、自前の `RelayCommand` / `ICommand` 実装は **作らない**。
- 計算で決まるプロパティ（ラベル、文字数など）は get 専用の普通のプロパティにし、元の値が変わったときに `[NotifyPropertyChangedFor]` または `OnPropertyChanged(nameof(...))` で変更を通知する。

---

## 3. スコープ

### 3.1 やること
- タブによる下書きの追加・切り替え・削除
- プレーンテキストの入力
- 文字数・行数・下書き件数の表示
- 全文コピー、クリア
- 終了時の一時保存と起動時の復元
- タイトルバーにタブを統合したカスタムウィンドウ（Windows 11 では角丸）
- 多重起動の防止

### 3.2 やらないこと（実装禁止）
- 名前を付けて保存 / ファイルを開く / 印刷
- リッチテキスト、Markdown、シンタックスハイライト
- 検索・置換
- 設定画面、テーマ切り替え、ダークモード
- ウィンドウ位置・サイズの記憶
- タブごとのカーソル位置・スクロール位置・元に戻す（Undo）履歴の保持
- クラウド同期

---

## 4. ソリューション構成

```
Jot.slnx
├── Jot/                                  … WPF アプリ本体（WinExe）
│   ├── Jot.csproj
│   ├── app.manifest
│   ├── App.xaml
│   ├── App.xaml.cs
│   ├── AppInfo.cs
│   ├── Models/
│   │   ├── DraftData.cs
│   │   └── SessionData.cs
│   ├── Services/
│   │   ├── TextStats.cs
│   │   ├── DraftStore.cs
│   │   ├── IClipboardService.cs
│   │   └── WpfClipboardService.cs
│   ├── ViewModels/
│   │   ├── DraftViewModel.cs
│   │   └── EditorViewModel.cs
│   ├── Views/
│   │   ├── EditorWindow.xaml
│   │   └── EditorWindow.xaml.cs
│   ├── Interop/
│   │   └── WindowCorner.cs
│   └── Themes/
│       ├── Colors.xaml
│       └── Styles.xaml
└── Jot.Tests/                            … xUnit
    ├── Jot.Tests.csproj
    ├── TextStatsTests.cs
    ├── DraftStoreTests.cs
    └── EditorViewModelTests.cs
```

- 名前空間はフォルダに合わせる：`Jot`, `Jot.Models`, `Jot.Services`, `Jot.ViewModels`, `Jot.Views`, `Jot.Interop`, `Jot.Tests`。
- `Views` 以外のフォルダのクラスは WPF の型（`System.Windows.*`）に依存させない。例外は `WpfClipboardService` と `WindowCorner` だけ。これにより ViewModel をテストから直接使える。

### 4.1 Jot.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>Jot</RootNamespace>
    <AssemblyName>Jot</AssemblyName>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>

  <ItemGroup>
    <!-- バージョンは追加時点の最新安定版に置き換える -->
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.0" />
  </ItemGroup>

</Project>
```

### 4.2 app.manifest

- `dpiAware` = `true/pm`、`dpiAwareness` = `PerMonitorV2`。
- `supportedOS` に Windows 10/11 の GUID（`{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}`）を入れる。

### 4.3 Jot.Tests.csproj

- `TargetFramework` は `net11.0-windows`。
- `Jot` プロジェクトをプロジェクト参照する。

---

## 5. 画面仕様

画面は `EditorWindow` の1枚だけ。上から順に3つの領域で構成する。

```
┌───────────────────────────────────────────────────────────────────────────┐
│ [J] Jot │ タブ1 × │ タブ2 × │ タブ3 × │ ＋ │   （ドラッグ領域）   │ ─ │ □ │ × │ ← タイトルバー 44px
├───────────────────────────────────────────────────────────────────────────┤
│                                                                           │
│   本文（選択中の下書き）                                                     │ ← エディタ領域（残り全部）
│                                                                           │
├───────────────────────────────────────────────────────────────────────────┤
│ 12 文字   3 行   下書き 3 件   終了時に一時保存・次回復元     [全文コピー][クリア] │ ← ステータスバー 32px
└───────────────────────────────────────────────────────────────────────────┘
```

- サイズの単位はすべて WPF の DIP（論理ピクセル）。

### 5.1 ウィンドウ

| 項目 | 値 |
|---|---|
| `Title` | `Jot`（タスクバー表示用。画面上には描かない） |
| 初期サイズ | `Width="1280" Height="800"` |
| 最小サイズ | `MinWidth="640" MinHeight="520"` |
| 初期位置 | `WindowStartupLocation="CenterScreen"` |
| リサイズ | `ResizeMode="CanResize"` |
| 標準タイトルバー | 使わない（`WindowChrome`、8章） |
| 角丸・影 | DWM に任せる（8章） |
| `AllowsTransparency` | **使わない**（`False` のまま） |
| キーボード | `KeyboardNavigation.ControlTabNavigation="None"`（`Ctrl+Tab` をタブ切り替えに使うため） |

### 5.2 タイトルバー（高さ 44、背景 `ChromeBackgroundBrush`）

`Grid` で次の列を左から並べる。

| 列 | 幅 | 中身 |
|---|---|---|
| 0 | Auto | アプリアイコン + アプリ名 |
| 1 | Auto（最大で残り幅） | タブ列 |
| 2 | Auto | 「＋」ボタン |
| 3 | `*` | ドラッグ領域（何も置かない） |
| 4 | Auto | キャプションボタン3つ |

> **列1の幅**：タブが多くなっても「＋」とキャプションボタンが押し出されないよう、列1は `Width="Auto"` とし、タブ列の `ScrollViewer` に `MaxWidth` を設定する。`MaxWidth` は「ウィンドウ幅 − 列0・2・4 の幅 − 24」をコードビハインドで `SizeChanged` 時に計算して設定する。

**① アプリアイコン + アプリ名**
- 左余白 12、高さ 40、下揃え。
- アイコン：18×18、角丸 4（`Border CornerRadius="4"`）、背景 `AccentBrush`、中央に白の「J」（Segoe UI、12、Bold）。仮アイコン。
- 右に 8 空けて「Jot」（12、`TextPrimaryBrush`）。`AppInfo.Name` をバインドする。
- 右余白 8。

**② タブ列**
- `ScrollViewer`（`HorizontalScrollBarVisibility="Hidden"`、`VerticalScrollBarVisibility="Disabled"`）の中に `ListBox`。
- `ListBox`：`ItemsSource="{Binding Drafts}"`、`SelectedItem="{Binding SelectedDraft, Mode=TwoWay}"`、`ItemsPanel` は横向き `StackPanel`、背景透明、枠線なし。`ListBox` 自体のスクロールは `ScrollViewer.HorizontalScrollBarVisibility="Disabled"` にして、外側の `ScrollViewer` だけでスクロールさせる。
- タブ間の間隔 2、下揃え。
- タブ（`ListBoxItem` のスタイル `TabItemStyle` で見た目を作る）

| 項目 | 選択中 | 非選択 |
|---|---|---|
| サイズ | 幅 200、高さ 36 | 同左 |
| 角丸 | 上だけ 8（`CornerRadius="8,8,0,0"`） | 同左 |
| 背景 | `EditorBackgroundBrush` | 透明（ホバー時 `HoverBrush`） |
| 枠線 | `BorderBrush` 1（下辺なし：`BorderThickness="1,1,1,0"`） | なし |
| ラベル文字 | 12、SemiBold、`TextPrimaryBrush` | 12、Normal、`TabInactiveTextBrush` |

- タブの中身：左余白 12 でラベル（`Label` をバインド、`TextTrimming="CharacterEllipsis"`）、右に「×」閉じるボタン（24×24、角丸 4、右余白 8、スタイル `TabCloseButtonStyle`）。
- 「×」ボタン：
  - `Command="{Binding DataContext.CloseDraftCommand, RelativeSource={RelativeSource AncestorType=Window}}"`
  - `CommandParameter="{Binding}"`
  - `ToolTip="閉じる (Ctrl+W)"`、`AutomationProperties.Name="閉じる"`
  - アイコンは `Segoe Fluent Icons, Segoe MDL2 Assets` の `&#xE8BB;`、サイズ 10、色 `TextSecondaryBrush`
- 選択が変わったら、そのタブが見えるように `ListBox.ScrollIntoView` を呼ぶ（コードビハインド）。

**③「＋」ボタン**
- 32×32、角丸 4、下余白 4、スタイル `FlatIconButtonStyle`。
- `Command="{Binding AddDraftCommand}"`、`ToolTip="新しい下書き (Ctrl+T)"`、`AutomationProperties.Name="新しい下書き"`。
- アイコン `&#xE710;`（サイズ 12）。

**④ ドラッグ領域**
- 何も置かない。`WindowChrome` によりドラッグでウィンドウ移動、ダブルクリックで最大化/元に戻すが効く。

**⑤ キャプションボタン**
- 各 46×32、上揃え（`VerticalAlignment="Top"`）、角丸なし。
- アイコンフォント `Segoe Fluent Icons, Segoe MDL2 Assets`、サイズ 10。

| ボタン | アイコン | 動作 | スタイル |
|---|---|---|---|
| 最小化 | `&#xE921;` | `SystemCommands.MinimizeWindow(this)` | `CaptionButtonStyle` |
| 最大化 / 元に戻す | 通常時 `&#xE922;`、最大化時 `&#xE923;` | 状態に応じて `MaximizeWindow` / `RestoreWindow` | `CaptionButtonStyle` |
| 閉じる | `&#xE8BB;` | `SystemCommands.CloseWindow(this)` | `CloseCaptionButtonStyle` |

- `AutomationProperties.Name` はそれぞれ「最小化」「最大化」（最大化時は「元に戻す」）「閉じる」。

> タイトルバー内のクリックできる要素（`ListBox`、「×」、「＋」、キャプションボタン）には **必ず** `WindowChrome.IsHitTestVisibleInChrome="True"` を付ける。付けないとクリックがウィンドウのドラッグとして扱われる。

### 5.3 エディタ領域

| 項目 | 値 |
|---|---|
| コントロール | `TextBox`（`x:Name="EditorTextBox"`） |
| バインド | `Text="{Binding SelectedDraft.Text, UpdateSourceTrigger=PropertyChanged}"` |
| 主な設定 | `AcceptsReturn="True"`, `AcceptsTab="True"`, `TextWrapping="Wrap"`, `VerticalScrollBarVisibility="Auto"`, `HorizontalScrollBarVisibility="Disabled"`, `SpellCheck.IsEnabled="False"` |
| 背景 | `EditorBackgroundBrush`。上辺に `BorderBrush` の 1 の線（外側の `Border` で引く） |
| 内側余白 | `Padding="28,20,28,20"` |
| 枠線・フォーカス枠 | なし（`BorderThickness="0"`、`FocusVisualStyle="{x:Null}"`） |
| フォント | `EditorFontFamily`、サイズ 15、`TextPrimaryBrush` |
| 行間 | WPF の `TextBox` は行間を指定できないため既定のまま |

- **プレースホルダー**：`TextBox` と同じ `Grid` セルに `TextBlock`「ここに書きはじめる…」を重ねる。色 `PlaceholderBrush`、`IsHitTestVisible="False"`、余白は `TextBox` の `Padding` に合わせる（左右に 2 足す：`Margin="30,20,30,0"`）。表示するのは `SelectedDraft.Text` が空文字のときだけ（`DataTrigger`）。

### 5.4 ステータスバー（高さ 32、背景 `StatusBackgroundBrush`、上辺に `BorderBrush` の 1 の線）

- 左余白 16、右余白 8、上下中央揃え。
- **左側**（12、`TextSecondaryBrush`、項目の間隔 20）
  1. `{CharCount} 文字`（`StringFormat={}{0} 文字`）
  2. `{LineCount} 行`
  3. `下書き {DraftCount} 件`
  4. `終了時に一時保存・次回復元`（固定文言。`ToolTip`：「アプリを閉じるときに一時保存し、次回起動時に復元します。タブを閉じるとその下書きは削除されます。」）
- **右側**（ボタン間隔 2、スタイル `FlatTextButtonStyle`：高さ 24、左右余白 10、角丸 4、背景透明、ホバー時 `HoverBrush`、文字 12、`TextPrimaryBrush`、無効時の文字 `DisabledTextBrush`）
  1. `Content="{Binding CopyLabel}"`、`Command="{Binding CopyAllCommand}"`、`ToolTip="全文コピー (Ctrl+Shift+C)"`
  2. `Content="クリア"`、`Command="{Binding ClearCommand}"`

### 5.5 色・フォント（`Themes/Colors.xaml`）

`SolidColorBrush` と `FontFamily` をこのキーで定義する。

| キー | 値 | 用途 |
|---|---|---|
| `AccentBrush` | `#005FB8` | アイコン背景 |
| `ChromeBackgroundBrush` | `#EBEBEB` | タイトルバー、ウィンドウ背景 |
| `EditorBackgroundBrush` | `#FFFFFF` | エディタ、選択中タブ |
| `StatusBackgroundBrush` | `#F3F3F3` | ステータスバー |
| `BorderBrush` | `#E5E5E5` | 境界線 |
| `TextPrimaryBrush` | `#1B1B1B` | 主要テキスト |
| `TextSecondaryBrush` | `#5C5C5C` | 補助テキスト |
| `TabInactiveTextBrush` | `#4A4A4A` | 非選択タブの文字 |
| `PlaceholderBrush` | `#8A8A8A` | プレースホルダー |
| `DisabledTextBrush` | `#A0A0A0` | 無効なボタンの文字 |
| `HoverBrush` | `#E0E0E0` | 小ボタン・非選択タブのホバー |
| `PressedBrush` | `#D0D0D0` | 小ボタンの押下中 |
| `CaptionHoverBrush` | `#DADADA` | キャプションボタンのホバー |
| `CaptionPressedBrush` | `#C8C8C8` | キャプションボタンの押下中 |
| `CloseHoverBrush` | `#C42B1C` | 閉じるキャプションボタンのホバー（アイコンは白） |
| `ClosePressedBrush` | `#A52313` | 閉じるキャプションボタンの押下中（アイコンは白） |
| `UiFontFamily` | `Yu Gothic UI, Segoe UI, Meiryo UI` | 画面の文字全般（`Window.FontFamily` に設定） |
| `EditorFontFamily` | `BIZ UDGothic, Yu Gothic UI, Meiryo` | 本文 |
| `IconFontFamily` | `Segoe Fluent Icons, Segoe MDL2 Assets` | アイコン |

### 5.6 スタイル（`Themes/Styles.xaml`）

次のキーの `Style` を定義する。すべて `ControlTemplate` を差し替え、既定のフォーカス枠（点線）は出さない（キーボード操作時のフォーカス表示は `IsKeyboardFocused` のトリガーで `AccentBrush` の 2 の枠を出す）。

| キー | 対象 | 内容 |
|---|---|---|
| `TabItemStyle` | `ListBoxItem` | 5.2 ②の表どおり |
| `TabCloseButtonStyle` | `Button` | 24×24、角丸 4、背景透明 → ホバー `HoverBrush` → 押下 `PressedBrush` |
| `FlatIconButtonStyle` | `Button` | 32×32、それ以外は `TabCloseButtonStyle` と同じ |
| `FlatTextButtonStyle` | `Button` | 5.4 のとおり |
| `CaptionButtonStyle` | `Button` | 46×32、背景透明 → ホバー `CaptionHoverBrush` → 押下 `CaptionPressedBrush` |
| `CloseCaptionButtonStyle` | `Button` | `CaptionButtonStyle` を `BasedOn`。ホバー `CloseHoverBrush`、押下 `ClosePressedBrush`、どちらも前景色を白 |

- `App.xaml` の `Application.Resources` で `Colors.xaml` → `Styles.xaml` の順に `MergedDictionaries` する。

---

## 6. 動作仕様

### 6.1 タブ操作

| 操作 | 動作 |
|---|---|
| 「＋」/ `Ctrl+T` | 空の下書きを **末尾** に追加し、それを選択する |
| タブをクリック | そのタブを選択する |
| 「×」 | そのタブを閉じる（選択中でなくても閉じられる） |
| `Ctrl+W` | 選択中のタブを閉じる |
| `Ctrl+Tab` | 右隣のタブを選択。右端なら左端へ |
| `Ctrl+Shift+Tab` | 左隣のタブを選択。左端なら右端へ |
| `Ctrl+Shift+C` | 全文コピー |

**タブを閉じたときの処理（この順で行う）**
1. その下書きの一時ファイルを削除する（6.4）。
2. コレクションから取り除く。
3. 閉じたのが選択中のタブだった場合、選択を移す：閉じたタブの **左隣** を選択。左隣がなければ（先頭だった場合）、残ったタブの先頭を選択。
4. タブが0枚になった場合は、空の下書きを1つ追加して選択する（タブ0枚の状態は存在させない）。
- 確認ダイアログは出さない。

**タブを切り替えたとき**
- エディタ（`EditorTextBox`）にキーボードフォーカスを移す。
- `TextBox` の元に戻す（Undo）履歴を消す。切り替え前のタブの編集を、切り替え後のタブで元に戻せてしまうのを防ぐため。方法：`EditorTextBox.IsUndoEnabled = false; EditorTextBox.IsUndoEnabled = true;`
- これらは View の都合なので `EditorWindow` のコードビハインドで行う（7.6）。

### 6.2 タブのラベル

- 本文を改行で分けたうち、**空白以外の文字を含む最初の行** を、前後の空白を除いて表示する。
- その行が **14 テキスト要素**（`StringInfo` の数え方）を超える場合は、先頭14テキスト要素 + `…`（U+2026）にする。
- そのような行がなければ `無題 {n}`。`n` はタブの左からの位置（1始まり）。タブを閉じたり追加したりすると振り直される。
- 本文の変更に合わせて即時に更新する。

### 6.3 ステータスバーの値

| 表示 | 定義 |
|---|---|
| 文字数 | 選択中の下書きの本文を `Rune` 単位で数え、`Rune.IsWhiteSpace` が真のもの（空白・改行・タブなど）を除いた数 |
| 行数 | 本文が空文字なら 0。それ以外は `'\n'` の個数 + 1 |
| 下書き件数 | タブの数 |
| 全文コピーのラベル | 通常は「全文コピー」。コピーに成功したら「コピーしました」。選択中の下書きの本文が変わったとき、または選択中のタブが変わったときに「全文コピー」へ戻す |

- **全文コピー**：本文が空文字のときは何もしない（ボタンは押せる）。クリップボードへの書き込みに失敗したら（例外）、ラベルは変えず、`Debug.WriteLine` に記録するだけにする。
- **クリア**：選択中の下書きの本文を空文字にする。確認は出さない。本文が空文字の間は押せない（`CanExecute = false`）。

### 6.4 一時保存・復元

#### 保存フォルダの構成

```
%LOCALAPPDATA%\Jot\
├── session.json
└── drafts\
    ├── {ドラフトID}.txt
    └── ...
```

- 本文ファイル：UTF-8（**BOM なし**、`new UTF8Encoding(false)`）。改行コードは `TextBox` の内容をそのまま書く（変換しない）。
- フォルダがなければ保存時に作る（`Directory.CreateDirectory`）。

#### session.json

```json
{
  "version": 1,
  "drafts": ["3f2a0c...", "9b1c4e...", "e07d11..."],
  "selectedDraftId": "9b1c4e..."
}
```

- `drafts`：タブの左から順のドラフト ID。
- `selectedDraftId`：選択中タブのドラフト ID。null 可。
- `System.Text.Json` で読み書きする。`PropertyNamingPolicy = JsonNamingPolicy.CamelCase`、`WriteIndented = true`。

#### 保存のタイミングと手順

| タイミング | 呼ぶもの |
|---|---|
| `EditorWindow.Closing` | `EditorViewModel.SaveAll()` |
| `Application.SessionEnding`（サインアウト・シャットダウン） | `EditorViewModel.SaveAll()` |

- 2回呼ばれても結果は同じなので、両方で呼んでよい。
- 手順（`DraftStore.SaveAll`）：
  1. 各下書きを `drafts\{id}.txt` に書く。
  2. `session.json` を書く。
- **書き込みはすべて「一時ファイル → 置き換え」で行う**：同じフォルダの `{ファイル名}.tmp` に書いてから `File.Move(tmp, dest, overwrite: true)`。書き込み中に落ちても既存のファイルを壊さないため。
- 1ファイルの書き込みに失敗しても、残りのファイルの書き込みは続ける。例外は外に投げず `Debug.WriteLine` に記録する。終了処理は止めない。

#### 削除のタイミング
- タブを閉じたとき（6.1 の手順1）に `drafts\{id}.txt` を削除する。ファイルがなければ何もしない。失敗しても例外は外に投げず `Debug.WriteLine` に記録する。
- `session.json` はこのとき更新しない（次の終了時に更新される）。

#### 復元（起動時、`DraftStore.Load` → `EditorViewModel.Restore`）
1. `session.json` を読み、`drafts` の順に `drafts\{id}.txt` を読み込む。
   - ドラフト ID が「32桁の 0-9a-f」でないものは無視する（パスとして使うため）。
   - ファイルがない ID、読めないファイルは無視する。
2. `drafts\` にある `*.txt` のうち、ファイル名（拡張子なし）が正しいドラフト ID の形で、1 で読まれていないものを、**最終更新日時の古い順** に末尾へ追加する（session.json が古くても下書きを失わないため）。
3. `selectedDraftId` の下書きを選択する。見つからなければ先頭を選択する。
4. 下書きが1つもなければ、空の下書きを1つ作って選択する。
- `session.json` がない、または JSON として読めない場合は、2 → 4 だけを行う。
- `drafts\` 内の `*.tmp` は無視する（読み込まない・削除しない）。

### 6.5 多重起動の防止
- `App.OnStartup` の最初で、名前付き `Mutex`（名前：`Local\Jot.SingleInstance`）を取得する。
- 取得できなかった場合（すでに起動している）：`MessageBox.Show("Jot はすでに起動しています。", "Jot")` を出して `Shutdown()` する。ウィンドウは作らない。
- 取得した `Mutex` は `App.OnExit` で解放・破棄する。

---

## 7. クラス設計

### 7.1 AppInfo（`Jot`）

```csharp
public static class AppInfo
{
    public const string Name = "Jot";
}
```

- アプリ名を使う箇所（保存フォルダ名、Mutex 名、画面のアプリ名表示、メッセージ）はすべてここを参照する。XAML からは `{x:Static local:AppInfo.Name}`。

### 7.2 Models（`Jot.Models`）

```csharp
public sealed record DraftData(string Id, string Text);

public sealed record SessionData(IReadOnlyList<DraftData> Drafts, string? SelectedDraftId);
```

### 7.3 TextStats（`Jot.Services`、static、純粋関数）

| メソッド | 仕様 |
|---|---|
| `int CountChars(string text)` | 6.3 の文字数 |
| `int CountLines(string text)` | 6.3 の行数 |
| `string MakeLabel(string text, int index)` | 6.2 のラベル。`index` は 0 始まり（表示は `index + 1`） |
| `bool IsValidDraftId(string id)` | 長さ32で、すべて `0-9` または `a-f` なら true |
| `string NewDraftId()` | `Guid.NewGuid().ToString("N")` |

- `null` は受け取らない（引数はすべて非 null 前提。Nullable 有効）。

### 7.4 DraftStore（`Jot.Services`）

```csharp
public sealed class DraftStore
{
    public DraftStore(string rootDirectory);          // テストでは一時フォルダを渡す
    public static string DefaultRootDirectory { get; } // %LOCALAPPDATA%\{AppInfo.Name}
    public string RootDirectory { get; }

    public SessionData Load();                                                   // 6.4「復元」の 1〜2（3〜4 は ViewModel）
    public void SaveAll(IReadOnlyList<DraftData> drafts, string? selectedDraftId); // 6.4「保存」
    public void Delete(string draftId);                                          // 6.4「削除」
}
```

- `DefaultRootDirectory` は `Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name)`。
- `Load` は例外を外に投げない（読めないものは無視して、読めた分だけ返す）。
- `Delete` は不正な ID（`IsValidDraftId` が false）なら何もしない。

### 7.5 クリップボード（`Jot.Services`）

```csharp
public interface IClipboardService
{
    void SetText(string text);   // 失敗時は例外を投げてよい
}

public sealed class WpfClipboardService : IClipboardService
{
    public void SetText(string text) => System.Windows.Clipboard.SetText(text);
}
```

### 7.6 DraftViewModel（`Jot.ViewModels`）

```csharp
public sealed partial class DraftViewModel : ObservableObject
{
    public DraftViewModel(string id, string text);

    public string Id { get; }                       // 不変

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial string Text { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial int Index { get; set; }          // 0 始まり。EditorViewModel が設定する

    public string Label => TextStats.MakeLabel(Text, Index);
}
```

### 7.7 EditorViewModel（`Jot.ViewModels`）

```csharp
public sealed partial class EditorViewModel : ObservableObject
{
    public EditorViewModel(DraftStore store, IClipboardService clipboard);

    public ObservableCollection<DraftViewModel> Drafts { get; }

    [ObservableProperty]
    public partial DraftViewModel? SelectedDraft { get; set; }

    public int CharCount { get; }     // 選択中の下書きの文字数（なければ 0）
    public int LineCount { get; }     // 選択中の下書きの行数（なければ 0）
    public int DraftCount { get; }    // Drafts.Count

    [ObservableProperty]
    public partial string CopyLabel { get; private set; } = "全文コピー";

    public void Restore();            // store.Load() → 6.4「復元」の 3〜4
    public void SaveAll();            // store.SaveAll(...)

    [RelayCommand] private void AddDraft();
    [RelayCommand] private void CloseDraft(DraftViewModel? draft);   // null なら何もしない
    [RelayCommand] private void CloseCurrent();                      // SelectedDraft を閉じる
    [RelayCommand] private void NextTab();
    [RelayCommand] private void PrevTab();
    [RelayCommand] private void CopyAll();
    [RelayCommand(CanExecute = nameof(CanClear))] private void Clear();
    private bool CanClear();                                         // SelectedDraft?.Text.Length > 0
}
```

**変更通知のつなぎ方（必ずこのとおりにする）**

| きっかけ | やること |
|---|---|
| `Drafts.CollectionChanged` | 全要素の `Index` を 0 から振り直す。`OnPropertyChanged(nameof(DraftCount))` |
| `SelectedDraft` が変わった（`partial void OnSelectedDraftChanged(DraftViewModel? oldValue, DraftViewModel? newValue)`） | `oldValue` の `PropertyChanged` 購読を外し、`newValue` を購読する。`CharCount`・`LineCount` の変更を通知。`CopyLabel = "全文コピー"`。`ClearCommand.NotifyCanExecuteChanged()` |
| 選択中の下書きの `Text` が変わった（上で購読した `PropertyChanged` で `e.PropertyName == nameof(DraftViewModel.Text)`） | `CharCount`・`LineCount` の変更を通知。`CopyLabel = "全文コピー"`。`ClearCommand.NotifyCanExecuteChanged()` |
| `CopyAll` で `SetText` が成功 | `CopyLabel = "コピーしました"` |

- `CharCount` / `LineCount` は get のたびに `TextStats` で計算する（キャッシュしない）。
- `CopyLabel` の setter は private（`[ObservableProperty]` の partial プロパティで `private set` にする）。
- `CloseDraft` は 6.1 の手順どおり。`store.Delete(draft.Id)` を最初に呼ぶ。
- `NextTab` / `PrevTab` はタブが1枚なら何もしない。
- `SaveAll` は `Drafts` の並び順で `DraftData(d.Id, d.Text)` のリストを作り、`SelectedDraft?.Id` とともに `store.SaveAll` に渡す。
- `Restore` は `Drafts` を空にしてから、`Load` の結果で `DraftViewModel` を作って追加する。起動時に1回だけ呼ぶ。

### 7.8 EditorWindow（`Jot.Views`）

```csharp
public partial class EditorWindow : Window
{
    public EditorWindow(EditorViewModel viewModel);
}
```

コードビハインドで行うのは **次のことだけ**。業務ロジック（タブの追加・削除、保存の中身）は書かない。

1. コンストラクタ：`InitializeComponent()`、`DataContext = viewModel`、`WindowCorner.Apply(this)`。
2. `Closing` イベント：`viewModel.SaveAll()`。
3. キャプションボタンの `Click`：5.2 ⑤のとおり `SystemCommands` を呼ぶ。
4. `StateChanged` イベント：
   - 最大化ボタンのアイコンと `AutomationProperties.Name` を切り替える。
   - 最大化時はルート要素（`x:Name="RootBorder"`）の `Margin` を `new Thickness(8)`、それ以外は `new Thickness(0)` にする（`WindowChrome` 使用時、最大化すると画面外にはみ出す分の補正）。
5. `SizeChanged` イベント：タブ列 `ScrollViewer` の `MaxWidth` を計算する（5.2 の注記）。
6. タブ列 `ListBox` の `SelectionChanged`：`ScrollIntoView(SelectedItem)`、`EditorTextBox.Focus()`、Undo 履歴を消す（6.1）。
7. `PreviewKeyDown`：`Ctrl+Tab` → `NextTabCommand`、`Ctrl+Shift+Tab` → `PrevTabCommand` を実行して `e.Handled = true`（`TextBox` に `Ctrl+Tab` を食われないよう、`InputBindings` ではなくここで処理する）。
8. `Loaded`：`EditorTextBox.Focus()`。

**キーボードショートカット（XAML の `Window.InputBindings`）**

```xml
<Window.InputBindings>
    <KeyBinding Modifiers="Control" Key="T" Command="{Binding AddDraftCommand}" />
    <KeyBinding Modifiers="Control" Key="W" Command="{Binding CloseCurrentCommand}" />
    <KeyBinding Modifiers="Control+Shift" Key="C" Command="{Binding CopyAllCommand}" />
</Window.InputBindings>
```

### 7.9 App（`Jot`）

- `App.xaml` に `StartupUri` は **書かない**。`ShutdownMode="OnMainWindowClose"`。
- `App.xaml.cs`：

```csharp
public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    private EditorViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 1. 多重起動チェック（6.5）。すでに起動していればメッセージを出して Shutdown() し、return
        // 2. var store = new DraftStore(DraftStore.DefaultRootDirectory);
        // 3. _viewModel = new EditorViewModel(store, new WpfClipboardService());
        // 4. _viewModel.Restore();
        // 5. var window = new EditorWindow(_viewModel); MainWindow = window; window.Show();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _viewModel?.SaveAll();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Mutex を ReleaseMutex（取得していた場合のみ）して Dispose
        base.OnExit(e);
    }
}
```

---

## 8. ウィンドウ枠（WindowChrome と DWM 角丸）

### 8.1 WindowChrome（EditorWindow.xaml）

```xml
<Window ...
        WindowStyle="SingleBorderWindow"
        ResizeMode="CanResize">
    <WindowChrome.WindowChrome>
        <WindowChrome CaptionHeight="44"
                      ResizeBorderThickness="6"
                      GlassFrameThickness="0,0,0,1"
                      CornerRadius="0"
                      UseAeroCaptionButtons="False" />
    </WindowChrome.WindowChrome>
    <Border x:Name="RootBorder" Background="{StaticResource ChromeBackgroundBrush}">
        <!-- タイトルバー / エディタ / ステータスバー の 3 行 Grid -->
    </Border>
</Window>
```

### 8.2 DWM 角丸（Interop/WindowCorner.cs）

このコードをそのまま使う。

```csharp
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Jot.Interop;

/// <summary>
/// DWM にウィンドウの角丸を指定する（Windows 11 以降で有効）。
/// Windows 10 では API が失敗するだけで、四角い角のまま動作する。
/// </summary>
internal static class WindowCorner
{
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

    private enum DwmWindowCornerPreference
    {
        Default = 0,
        DoNotRound = 1,
        Round = 2,
        RoundSmall = 3,
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref DwmWindowCornerPreference value, int size);

    /// <summary>ウィンドウハンドルができた時点（SourceInitialized）で角丸を適用する。</summary>
    public static void Apply(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            var pref = DwmWindowCornerPreference.Round;
            // 戻り値が 0 以外（Windows 10 など）でも例外にはせず無視する
            _ = DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
        };
    }
}
```

- 角丸・影は OS が描くので、XAML 側で角丸や影を描かない。

---

## 9. テスト（Jot.Tests）

最低限、次のテストを書く。すべて通ること。

### 9.1 TextStatsTests

| 対象 | 入力 → 期待値 |
|---|---|
| `CountChars` | `""`→0、`"あいう"`→3、`"a b\tc\r\nd"`→4、`"　"`（全角空白）→0、`"😀"`→1 |
| `CountLines` | `""`→0、`"a"`→1、`"a\n"`→2、`"a\r\nb\r\nc"`→3、`"\n"`→2 |
| `MakeLabel` | `("", 0)`→`"無題 1"`、`("  \n\t\n", 2)`→`"無題 3"`、`("\n  見出し  \n本文", 0)`→`"見出し"`、14文字ちょうど→そのまま、15文字→先頭14文字 + `"…"` |
| `IsValidDraftId` | 32桁小文字16進→true、大文字を含む→false、31桁→false、`"../x"`→false |

### 9.2 DraftStoreTests（毎回、新しい一時フォルダを `DraftStore` に渡す。テスト後に削除する）

- `SaveAll` → `Load` で、本文・並び順・選択 ID がそのまま戻る。
- `Delete` でファイルが消え、`Load` に出てこない。
- `session.json` がない状態で、`drafts\` にファイルが2つあれば、最終更新日時の古い順に2つ返る。
- `session.json` が壊れた JSON でも例外にならず、`drafts\` のファイルが返る。
- `session.json` に載っているがファイルのない ID は無視される。
- 不正なファイル名（`abc.txt`）は無視される。
- 本文ファイルが BOM なし UTF-8 で書かれている（先頭3バイトが `EF BB BF` でない）。

### 9.3 EditorViewModelTests（`DraftStore` は一時フォルダ、`IClipboardService` はテスト用の偽物を使う）

- `Restore` を空の保存フォルダで呼ぶと、タブが1枚で選択されている。
- `AddDraftCommand` で末尾に追加され、選択される。`DraftCount` が増える。
- 3枚で真ん中を選択中に `CloseCurrentCommand` → 左隣（先頭）が選択される。
- 先頭を選択中に閉じる → 新しい先頭が選択される。
- 最後の1枚を閉じる → 空のタブが1枚残る。
- 閉じたタブの本文ファイルが削除されている。
- `NextTabCommand` / `PrevTabCommand` が端で循環する。
- 本文を変えると `CharCount` / `LineCount` の `PropertyChanged` が発生する。
- 本文が空のとき `ClearCommand.CanExecute(null)` が false、入力すると true になる。
- `CopyAllCommand` 成功で `CopyLabel` が「コピーしました」、本文の変更で「全文コピー」に戻る。偽のクリップボードが例外を投げたら `CopyLabel` は変わらない。
- `SaveAll` → 新しい `EditorViewModel` で `Restore` すると、本文・並び順・選択タブが戻る。
- 本文のないタブのラベルが `無題 {位置}` で、前のタブを閉じると番号が振り直される。

---

## 10. 未決事項（実装しないこと）

| # | 内容 | 現仕様 |
|---|---|---|
| 1 | 入力停止後の自動保存（例：数秒後） | 終了時のみ保存。強制終了・クラッシュ時は前回終了時以降の内容が失われる |
| 2 | 本文があるタブを閉じるときの確認ダイアログ | 確認なしで即削除 |
| 3 | 閉じたタブの復元（`Ctrl+Shift+T`） | なし |
| 4 | タブ名の手動変更 | なし（本文の1行目から自動） |
| 5 | タブのドラッグによる並び替え | なし |
| 6 | 多重起動時に既存ウィンドウを前面に出す | メッセージを出して終了するだけ |
| 7 | アプリ名・アイコンの確定 | 「Jot」と青い「J」は仮 |
| 8 | ダークモード | なし |

---

## 11. 実装手順（この順で進める）

| # | 作業 | 完了条件 |
|---|---|---|
| 1 | `Jot.slnx`、`Jot`（WPF アプリ）、`Jot.Tests`（xUnit）を作成。4章の構成と csproj・manifest を設定。`CommunityToolkit.Mvvm` を追加 | ソリューションがビルドでき、空のウィンドウが起動する |
| 2 | `AppInfo`、`Models`、`TextStats` を実装し、`TextStatsTests` を書く | テストがすべて通る |
| 3 | `DraftStore` を実装し、`DraftStoreTests` を書く | テストがすべて通る |
| 4 | `IClipboardService` / `WpfClipboardService`、`DraftViewModel`、`EditorViewModel` を実装し、`EditorViewModelTests` を書く | テストがすべて通る。MVVMTK 系の警告・エラーがない |
| 5 | `Themes/Colors.xaml`、`Themes/Styles.xaml` を作り、`App.xaml` でマージ | ビルドが通る |
| 6 | `EditorWindow.xaml` を5章どおりに組み、コードビハインド（7.8）を実装 | 画面が5章のレイアウトで表示される |
| 7 | `App.xaml.cs`（7.9）、`WindowCorner`（8章）を実装 | 12章のチェックがすべて通る |
| 8 | 警告の整理 | ビルド警告が0件（Nullable 警告を含む） |

---

## 12. 受け入れ条件（手動確認）

- [ ] 起動すると5章のレイアウトで表示され、Windows 11 ではウィンドウの角が丸く、影がある
- [ ] タイトルバーの余白をドラッグしてウィンドウを移動できる。ダブルクリックで最大化/元に戻す
- [ ] 最大化しても上下左右が画面外に欠けない。最大化ボタンのアイコンが切り替わる
- [ ] ウィンドウの端をドラッグしてリサイズできる。640×520 より小さくならない
- [ ] 「＋」と `Ctrl+T` でタブが増え、新しいタブが選択されてすぐ入力できる
- [ ] タブのラベルが本文の1行目に追従し、空なら「無題 n」になる
- [ ] タブを増やしても「＋」とキャプションボタンが押し出されず、タブ列が横スクロールする
- [ ] 「×」と `Ctrl+W` でタブが閉じ、`%LOCALAPPDATA%\Jot\drafts\` の対応する `.txt` が即座に消える
- [ ] 最後のタブを閉じても空のタブが1つ残る
- [ ] 本文の入力中でも `Ctrl+Tab` / `Ctrl+Shift+Tab` でタブが循環して切り替わる
- [ ] タブを切り替えた直後に `Ctrl+Z` を押しても、別のタブの編集が元に戻らない
- [ ] ステータスバーの文字数・行数・件数が入力に追従する
- [ ] 全文コピーでクリップボードに本文が入り、ラベルが「コピーしました」になり、入力すると戻る
- [ ] 本文が空のとき「クリア」が押せない
- [ ] アプリを閉じて再起動すると、全タブの本文・並び順・選択中タブが復元される
- [ ] `session.json` を削除してから起動しても、`drafts\` の下書きが失われない
- [ ] 起動中にもう1つ起動すると「Jot はすでに起動しています。」が出て、2つ目は終了する
- [ ] Windows 10 でも起動・操作できる（角は四角でよい）
