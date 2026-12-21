あなたはシニアソフトウェアエンジニアです。

現在の作業ブランチから、GitLab REST API を使って Merge Request を作成してください。

# 目的
- Git情報を自動取得して、MR本文を日本語で生成する。
- 生成した「タイトル」と「本文」で、GitLab REST API により MR を作成する。

# 認証
- 環境変数 `GITLAB_TOKEN` の個人用アクセストークンを使用する。
- 必要な権限は、レガシートークンの場合は `api` スコープ、Fine-grained トークンの場合は Merge Request の Read と Create とする。
- トークンの値は、画面・ログ・ファイルに出力しない。

# 実行手順
1. 現在ブランチ（source）を取得する。
2. target ブランチを決定する。
   - ユーザー指定がある場合はそれを優先。
   - 指定がない場合は `origin/HEAD` の指すデフォルトブランチ（通常 `main`）を使う。
   - 指定された target がリモートに存在しない場合は、存在しない旨を明記し、`origin/HEAD` のブランチへフォールバックする。
3. 以下を取得する。
   - 変更ファイル一覧（`target...HEAD`）
   - コミット履歴（新しい順、`target..HEAD`、no-merges）
   - 差分サマリ（`--stat`）
   - 可能ならビルド結果（成功/失敗）
   - JIRA チケット番号（ブランチ名から抽出）
   - JIRAのURL https://tk-nkgw.atlassian.net/jira/software/projects/T261/boards/68?filter=&groupBy=none
   - JIRA チケットのタイトル（ブランチのチケット番号から取得して使用）
     - 取得方法は Jira REST API を優先する: `GET https://tk-nkgw.atlassian.net/rest/api/3/issue/{チケット番号}?fields=summary`
     - 認証は Atlassian アカウントのメールアドレス + APIトークンの Basic 認証を使用する
       - メールアドレス: `takayoshi@tk-nkgw.jp`

     - レスポンス `fields.summary` をチケットタイトルとして利用する
     - 取得失敗時は理由を明記し、タイトルは「要確認」とする
4. 取得情報から MRタイトルと本文を作成する（日本語）。
   - JIRA チケットのタイトル（ブランチのチケット番号から取得して使用）
5. MR作成前に以下を確認する。
   - `GITLAB_TOKEN` が設定されていること。未設定の場合は中止して報告する。
   - source と target が異なること。同じ場合は中止して報告する。
   - リモートの source ブランチが `HEAD` と一致すること（`git ls-remote --heads origin {source}`）。未 push または差異がある場合は、push してよいか確認する。
   - 同じ source/target のオープン中の MR がないこと。ある場合は作成せず、その URL を報告する。
6. タイトル、本文、source、target を提示し、作成してよいか確認する。承認されるまで作成しない。
7. GitLab REST API で MR を作成する。
8. 最後に、実際に使用した source/target と、作成した MR の URL（レスポンスの `web_url`）を報告する。
   - 失敗した場合は、HTTPステータスとエラー内容を報告する。ブラウザでの作成には切り替えない。

# API利用方法
プロジェクトのパスは `origin` の URL から取得する。

```powershell
$projectPath = (git remote get-url origin) -replace '^(https://gitlab\.com/|git@gitlab\.com:)', '' -replace '\.git$', ''
$apiUrl = "https://gitlab.com/api/v4/projects/$([uri]::EscapeDataString($projectPath))/merge_requests"
$headers = @{ 'PRIVATE-TOKEN' = $env:GITLAB_TOKEN }
```

オープン中の MR の確認

```powershell
$query = "state=opened&source_branch=$([uri]::EscapeDataString($source))&target_branch=$([uri]::EscapeDataString($target))"
$response = Invoke-RestMethod -Uri "${apiUrl}?$query" -Headers $headers
$openMergeRequests = @($response | Where-Object { $_ })
```

MR の作成

```powershell
$body = @{
    source_branch = $source
    target_branch = $target
    title         = $title
    description   = $descriptionLines -join [Environment]::NewLine
} | ConvertTo-Json
$mergeRequest = Invoke-RestMethod -Method Post -Uri $apiUrl -Headers $headers -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($body))
$mergeRequest.web_url
```

- PowerShell の変数はコマンド実行をまたいで保持されないため、使用する変数は同じコマンド内で定義する。

# リクエスト作成ルール（重要）
- `description` は実改行を含む文字列で作成すること。
- 改行は PowerShell の `` `n `` 文字列連結ではなく、配列を `[Environment]::NewLine` で `-join` して作ること。
- 日本語の文字化けを防ぐため、リクエスト本文は UTF-8 のバイト列で送信すること。
- `title` には「MRタイトル」を、`description` には出力フォーマットの `## 概要` 以降を設定すること。

# 入力情報（任意）
- ベースブランチ: {BASE_BRANCH}
- 作業ブランチ: {FEATURE_BRANCH}
- 変更ファイル一覧:
{CHANGED_FILES}

- コミット履歴（新しい順）:
{COMMITS}

- 差分（抜粋）:
{DIFF_SNIPPET}

# 出力要件
1. GitLab MRタイトル（1行）
2. 概要（何を、なぜ変更したか）
3. 変更内容（箇条書き、機能単位）
4. 影響範囲（ユーザー影響・技術影響）
5. 動作確認手順（再現可能な手順）
6. テスト結果（実施内容と結果）
7. リスク/懸念点（あれば）
8. レビューポイント（重点的に見てほしい点）
9. ロールバック方針（必要なら）

# 制約
- 推測で断定しない。不明点は「要確認」と明記。
- 冗長な表現を避け、レビューしやすく簡潔に。
- 変更の意図と影響が一読でわかる構成にする。
- フォーマットはそのままGitLabに貼れるMarkdownにする。
- target が存在しない場合は、フォールバック先と理由を明記する。
- タイトルにはチケット番号を追記すること。
- タイトルは要約文とあわせて `[チケット番号]` を含めること。
- チケット番号はブランチ名の日付の後ろにある「1文字＋3文字-数字」を抽出し使用すること。

# 出力フォーマット（厳守）
## MRタイトル
<タイトル>

## 概要
<本文>

## チケット番号
- <チケット番号>

## 変更内容
- <項目>
- <項目>

## 影響範囲
- <項目>

## リスク/懸念点
- <項目 or なし>

## レビューポイント
- <項目>

