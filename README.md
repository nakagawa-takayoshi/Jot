# Jot

C# / WPF / .NET 11 のデスクトップアプリケーション。

## インストーラーの作成

Inno Setup を使って `Jot.Setup.exe` を作成する。

### 事前準備（初回のみ）

```powershell
winget install JRSoftware.InnoSetup
```

### ビルド

リポジトリのルートで実行する。

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1 -Version 1.0.0
```

.NET ランタイムを同梱する場合は `-SelfContained` を付ける。サイズは大きくなるが、配布先に .NET 11 Desktop Runtime が不要になる。

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1 -Version 1.0.0 -SelfContained
```

実行ポリシーの制限がない環境では `.\build-installer.ps1 -Version 1.0.0` でも実行できる。

出力先は `installer\output\Jot.Setup.exe`。

### 処理の流れ

1. `publish\` を削除する。
2. `dotnet publish`（Release、win-x64）で `publish\` に出力する。
3. `ISCC.exe` で `installer\Jot.iss` をコンパイルする。

### インストールの動作

- `Jot.Setup.exe` と同じフォルダの `Jot` サブフォルダにインストールする。インストール先は選択できない。
- スタートメニュー（プログラム）にショートカットを追加する。管理者権限は不要。
- `Jot.Setup.exe` があるフォルダに書き込めない場合は、メッセージを表示して終了する。
- 削除は「アプリの設定」またはインストール先の `unins000.exe` から行う。

### 注意

- `-SelfContained` なしの場合、配布先に .NET 11 Desktop Runtime が必要。
- `installer\Jot.iss` の `AppId`（GUID）は、一度配布したら変更しない。
- `ISCC.exe` が見つからない場合、スクリプトは導入手順を表示して終了する。
