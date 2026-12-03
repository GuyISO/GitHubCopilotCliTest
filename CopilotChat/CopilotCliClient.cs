using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace CopilotChat;

/// <summary>
/// GitHub Copilot CLI を子プロセスとして起動し、チャットの要求と応答を中継するクライアント。
/// </summary>
/// <remarks>
/// 会話履歴そのものはこのクラスでは保持せず、CLI が管理するセッションに任せる。
/// このインスタンスで共通のセッション ID を使うため、アプリの起動中は前の会話を引き継げる。
/// </remarks>
public sealed class CopilotCliClient
{
    /// <summary>
    /// このクライアントが使用する CLI セッションの ID。
    /// </summary>
    /// <remarks>
    /// 起動ごとに新しい ID を生成し、各リクエストで同じ ID を渡す。
    /// CLI の「最新セッションを再開」機能には頼らず、別の会話との混同を避ける。
    /// </remarks>
    private readonly string sessionId = Guid.NewGuid().ToString();

    /// <summary>
    /// 指定したメッセージを Copilot CLI に送り、最終応答を返す。
    /// </summary>
    /// <param name="message">CLI に送信するユーザーのメッセージ。</param>
    /// <param name="cancellationToken">呼び出し元からのキャンセル通知。</param>
    /// <returns>CLI が標準出力に返した応答。前後の空白は取り除かれる。</returns>
    /// <exception cref="InvalidOperationException">
    /// MCP の設定を読み取れない場合、CLI の起動に失敗した場合、または CLI がエラー終了した場合。
    /// </exception>
    /// <exception cref="OperationCanceledException">処理がキャンセルされた場合。</exception>
    /// <exception cref="JsonException">CLI が返した MCP 設定が正しい JSON ではない場合。</exception>
    public async Task<string> SendAsync(string message, CancellationToken cancellationToken)
    {
        // MCP の設定一覧を取得し、あとで個々のサーバーを今回の会話で無効にする。
        // 一覧取得に失敗したときは、無効化できないまま会話へ進まない。
        string serverList = await RunAsync(["mcp", "list", "--json"], null, cancellationToken);
        using JsonDocument document = JsonDocument.Parse(serverList);
        if (!document.RootElement.TryGetProperty("mcpServers", out JsonElement servers) ||
            servers.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("CLIのMCPサーバー一覧を確認できませんでした。");
        }

        // CLI のセッション ID を固定し、1 回目以降のメッセージも同じ会話として処理させる。
        // --available-tools= はモデルにツールを公開しない指定。
        // 併せて組み込み MCP と設定済み MCP を止め、カスタム指示も読み込まない。
        // これは CLI の権限設定であり、OS レベルのセキュリティ境界ではない。
        var arguments = new List<string>
        {
            $"--session-id={sessionId}",
            "--available-tools=",
            "--disable-builtin-mcps",
            "--no-custom-instructions",
            "--no-ask-user",
            "--no-color",
            "--stream=off",
            "--silent",
            "--sync-session=off"
        };

        // --disable-builtin-mcps で停止する組み込み MCP 以外に、
        // ユーザー設定などから読み込まれたサーバーがあれば、名前を指定して停止する。
        foreach (JsonProperty server in servers.EnumerateObject())
        {
            arguments.Add("--disable-mcp-server");
            arguments.Add(server.Name);
        }

        // メッセージ本文はシェル引数に連結せず、標準入力から渡す。
        // これにより引用符や記号を含む文章をシェルに解釈させずに済む。
        string response = await RunAsync(arguments, message, cancellationToken);
        if (string.IsNullOrWhiteSpace(response))
        {
            throw new InvalidOperationException("CLIから空の応答が返されました。");
        }

        return response.Trim();
    }

    /// <summary>
    /// Copilot CLI を起動し、必要なら標準入力へデータを渡して、標準出力を返す。
    /// </summary>
    /// <param name="arguments">CLI に渡す個別のコマンドライン引数。</param>
    /// <param name="input">
    /// 標準入力へ書き込む内容。<see langword="null"/> の場合は何も書き込まず、入力を閉じる。
    /// </param>
    /// <param name="cancellationToken">呼び出し元からのキャンセル通知。</param>
    /// <returns>プロセスの標準出力。</returns>
    /// <exception cref="InvalidOperationException">CLI を起動できない場合、または非ゼロで終了した場合。</exception>
    /// <exception cref="OperationCanceledException">処理がキャンセルされた場合。</exception>
    private static async Task<string> RunAsync(
        IEnumerable<string> arguments, string? input, CancellationToken cancellationToken)
    {
        // シェルを介さずに copilot.exe を直接起動する。
        // ArgumentList を使うことで、各引数をひとまとまりとして安全に渡せる。
        var startInfo = new ProcessStartInfo
        {
            FileName = "copilot.exe",
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            // 画面アプリから起動するためコンソール窓は作らず、
            // 入出力をリダイレクトして画面側で結果を扱う。
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // 日本語を含むメッセージを UTF-8 で受け渡す。
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        // 呼び出し元の PowerShell 環境変数により権限が意図せず広がらないよう、
        // すべての許可を有効にする設定と自動承認の設定を子プロセスから取り除く。
        startInfo.Environment.Remove("COPILOT_ALLOW_ALL");
        startInfo.Environment.Remove("COPILOT_ASSISTED_APPROVAL");
        // プロジェクト由来の拡張機能をプロンプトモードで読み込む環境変数も引き継がない。
        startInfo.Environment.Remove("GITHUB_COPILOT_PROMPT_MODE_EXTENSIONS");
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        try
        {
            // FileName は PATH から検索される。Start が false を返す状況も
            // 明示的なエラーにして、成功したように扱わない。
            if (!process.Start())
            {
                throw new InvalidOperationException("Copilot CLIを起動できませんでした。");
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 2)
        {
            // Windows の「指定されたファイルが見つからない」を、利用者向けの案内に置き換える。
            throw new InvalidOperationException("copilot.exeが見つかりません。CLIのインストールとPATHを確認してください。", ex);
        }

        // 出力とエラーを同時に読み始める。片方だけを読んでいると、
        // もう片方のパイプが満杯になったときに CLI とアプリが互いに待ち続ける可能性がある。
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();

        // CLI が終了するのを待つだけでなく、キャンセルされたら子プロセスも止める。
        // true を指定して、CLI が起動した子プロセスも終了対象にする。
        using CancellationTokenRegistration registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
                // HasExited の確認と Kill の間に終了した場合は、終了処理をそのまま続ける。
            }
        });

        try
        {
            // null のときは MCP 一覧など入力を必要としない CLI コマンド。
            // チャットではメッセージを入力し、その後 EOF を送るため標準入力を閉じる。
            if (input is not null)
            {
                await process.StandardInput.WriteAsync(input.AsMemory(), cancellationToken);
            }
            process.StandardInput.Close();

            // キャンセル時は登録した処理がプロセスを終了する。
            await process.WaitForExitAsync(cancellationToken);
            // プロセス終了とキャンセルがほぼ同時に起きても、キャンセルを成功扱いしない。
            cancellationToken.ThrowIfCancellationRequested();

            // プロセスが終了したあと、先に開始しておいた標準出力・標準エラーの読み取りを回収する。
            string output = await outputTask;
            string error = await errorTask;
            if (process.ExitCode != 0)
            {
                // 終了コードと標準エラーを呼び出し元に伝え、CLI の失敗理由を隠さない。
                throw new InvalidOperationException(
                    $"Copilot CLIが終了コード {process.ExitCode} で失敗しました。{Environment.NewLine}{error.Trim()}");
            }
            return output;
        }
        catch (IOException) when (cancellationToken.IsCancellationRequested)
        {
            // キャンセルによってパイプが閉じられて書き込みに失敗した場合も、
            // 呼び出し元には一貫してキャンセルとして通知する。
            throw new OperationCanceledException(cancellationToken);
        }
        finally
        {
            // 例外などで通常の WaitForExitAsync を終えられなかった場合にも、
            // CLI プロセスを残さない。親の画面が閉じたあとの孤児プロセスを防ぐ。
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }
}
