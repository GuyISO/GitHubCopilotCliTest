namespace CopilotChat;

/// <summary>
/// チャット画面のイベント処理と Copilot CLI へのリクエストを担当するフォーム。
/// コントロールの生成と配置は <c>MainForm.Designer.cs</c> に分けている。
/// </summary>
public sealed partial class MainForm : Form
{
    // CLI クライアントはフォームの生存中に使い続け、同じ CLI セッションで会話を継続する。
    private readonly CopilotCliClient client = new();

    // フォームを閉じるとき、進行中の CLI 呼び出しにもキャンセルを伝える。
    private readonly CancellationTokenSource closing = new();

    /// <summary>
    /// チャット画面を作成し、ボタンとフォームのイベントを登録する。
    /// </summary>
    public MainForm()
    {
        // Designer 側でコントロールを作成してから、このクラスでイベント処理を結び付ける。
        InitializeComponent();
        AcceptButton = sendButton;
        sendButton.Click += SendButtonClick;

        // フォーム終了時に待機中の送信をキャンセルできるようにする。
        FormClosing += (_, _) => closing.Cancel();
    }

    /// <summary>
    /// 入力内容を検証し、Copilot CLI へ送信して応答またはエラーを画面へ表示する。
    /// </summary>
    /// <param name="sender">クリックされた送信ボタン。</param>
    /// <param name="e">ボタンクリックイベントの情報。</param>
    private async void SendButtonClick(object? sender, EventArgs e)
    {
        // 送信前に前後の空白を取り除き、空文字の問い合わせを CLI に送らない。
        string message = input.Text.Trim();
        if (message.Length == 0)
        {
            status.Text = "メッセージを入力してください。";
            return;
        }

        // 送信内容をすぐ履歴へ移し、入力欄を空にする。
        // 応答を待つ間は入力とボタンを無効にして、二重送信を防止する。
        input.Clear();
        AppendMessage("User", message);
        sendButton.Enabled = false;
        input.Enabled = false;
        status.Text = "応答を待っています…";

        try
        {
            // フォーム終了時のキャンセルと、1回の送信に対する2分の時間制限を組み合わせる。
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(closing.Token);
            timeout.CancelAfter(TimeSpan.FromMinutes(2));
            string response = await client.SendAsync(message, timeout.Token);

            // await 中にフォームが閉じられている可能性があるため、画面を更新する前に状態を確認する。
            if (!IsDisposed && !Disposing)
            {
                AppendMessage("AI", response);
                status.Text = "準備完了";
            }
        }
        catch (OperationCanceledException) when (closing.IsCancellationRequested)
        {
            // フォームを閉じる操作でのキャンセルは通常の終了処理なので、エラーとして表示しない。
        }
        catch (OperationCanceledException)
        {
            // フォーム終了以外のキャンセルは、この送信のタイムアウトとして利用者に知らせる。
            if (!IsDisposed && !Disposing)
            {
                AppendMessage("エラー", "応答がタイムアウトしました。CLI側に送信内容が残っている場合があります。");
                status.Text = "送信失敗";
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception or System.Text.Json.JsonException)
        {
            // 想定している I/O・CLI 起動・CLI 実行・JSON 解析の失敗だけを画面に通知する。
            // 例外をすべて握りつぶさず、予期しないプログラム上の問題は通常どおり表面化させる。
            if (!IsDisposed && !Disposing)
            {
                AppendMessage("エラー", $"{ex.Message}\r\nCLI側に送信内容が残っている場合があります。");
                status.Text = "送信失敗";
            }
        }
        finally
        {
            // 成功・失敗どちらでも、フォームがまだ有効なら次のメッセージを送れる状態に戻す。
            if (!IsDisposed && !Disposing)
            {
                sendButton.Enabled = true;
                input.Enabled = true;
                input.Focus();
            }
        }
    }

    /// <summary>
    /// 会話履歴の末尾に、話者名とメッセージを追加する。
    /// </summary>
    /// <param name="role">表示する話者名（例: User、AI、エラー）。</param>
    /// <param name="message">履歴へ追加する本文。</param>
    private void AppendMessage(string role, string message)
    {
        // 発言ごとに空行を挟み、会話の区切りを読み取りやすくする。
        history.AppendText($"{role}: {message}{Environment.NewLine}{Environment.NewLine}");
    }
}
