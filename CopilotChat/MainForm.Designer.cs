namespace CopilotChat;

/// <summary>
/// チャット画面を構成するコントロールとレイアウト。
/// このファイルは画面の見た目に関する設定を置き、イベント処理は <c>MainForm.cs</c> に置く。
/// </summary>
public sealed partial class MainForm
{
    // 発言を追記して表示する読み取り専用の履歴欄。
    private TextBox history = null!;

    // ユーザーが送信するメッセージを入力する欄。
    private TextBox input = null!;

    // 入力欄のメッセージを送信するボタン。
    private Button sendButton = null!;

    // 送信中やエラーなど、現在の状態を知らせるラベル。
    private Label status = null!;

    /// <summary>
    /// 画面に必要なコントロールを生成し、配置する。
    /// </summary>
    private void InitializeComponent()
    {
        // TableLayoutPanel を使い、フォームのサイズ変更に合わせて履歴欄を伸縮させる。
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            ColumnCount = 2,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 会話履歴は編集不可にし、長い会話を縦方向にスクロールできるようにする。
        history = new TextBox
        {
            AccessibleName = "会話履歴",
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical
        };
        layout.Controls.Add(history, 0, 0);
        layout.SetColumnSpan(history, 2);

        // 入力欄と送信ボタンを同じ行に並べ、入力欄側を余った幅に広げる。
        input = new TextBox
        {
            AccessibleName = "メッセージ",
            Dock = DockStyle.Fill
        };
        layout.Controls.Add(input, 0, 1);

        sendButton = new Button
        {
            Text = "送信",
            AutoSize = true,
            Dock = DockStyle.Fill
        };
        layout.Controls.Add(sendButton, 1, 1);

        // 状態表示は最下段に置き、入力中や送信中の状況を示す。
        status = new Label
        {
            Text = "準備完了",
            AutoSize = true,
            Dock = DockStyle.Fill
        };
        layout.Controls.Add(status, 0, 2);
        layout.SetColumnSpan(status, 2);

        // Enter キーでも送信ボタンのクリックと同じ処理を呼び出す。
        AcceptButton = sendButton;

        Text = "Copilot CLI チャット";
        ClientSize = new Size(720, 480);
        MinimumSize = new Size(400, 260);
        Controls.Add(layout);
    }
}
