# Copilot CLI チャット（STEP1）

WinFormsからGitHub Copilot CLIを呼び出し、会話を試すための学習用アプリです。UIモデル、アプリ操作API、MCPサーバー、CoaXis連携は実装していません。

## 前提条件

- Windowsと.NET 8 SDK
- `copilot.exe`がPATHから起動できること。GitHub Copilot CLI 1.0.119で使用するオプションを確認しています。
- Copilot CLIへのログイン、利用可能なCopilotの権利、ネットワーク接続。必要に応じてターミナルで`copilot login`を実行してください。利用状況に応じてリクエストや料金が発生します。

## 起動と確認

このフォルダーで次を実行します。

```powershell
dotnet run
```

1. 「合言葉は青りんごです。覚えてください」と送信し、応答を待ちます。
2. 「さっきの合言葉は？」と送信し、前の発言を踏まえた応答を確認します。
3. 送信中は二重送信できません。CLI未検出、認証・通信失敗などは画面にエラーが表示されます。2分以内に応答がない場合はタイムアウトします。

アプリの起動ごとに新しいCLIセッションを作成します。同じアプリの起動中はセッションIDを使って会話を継続します。エラーやタイムアウト時も、CLI側には送信内容が残っている場合があります。

## ツールとデータの扱い

- 会話時はCLIの`--available-tools=`でモデルが利用できるツールを空にし、組み込みMCPと、CLIから列挙したMCPサーバーを無効にします。設定を列挙できなければ送信しません。カスタム指示も読み込みません。操作を要求すると応答が長引き、タイムアウトする場合があります。
- これはOSレベルの隔離ではありません。CLIの設定、プラグイン、フックやバージョンにより動作は変わりえます。信頼できるCLIと設定を使用してください。AIは実際に実行していない操作を実行したと誤って回答する場合があります。
- メッセージはCopilotのサービスに送信されます。秘密情報を入力しないでください。会話はCLI側のローカルセッションに暗号化されず保存され、アプリ終了時にも削除されません。このアプリは`--sync-session=off`を指定しますが、CLIや組織の設定によるデータ処理についてはGitHubのドキュメントを確認してください。

参考：[CLIのプログラム実行](https://docs.github.com/en/copilot/how-tos/copilot-cli/automate-copilot-cli/run-cli-programmatically) / [CLIリファレンス](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-programmatic-reference)
