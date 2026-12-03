# WinForms + GitHub Copilot CLI + MCP 学習プロジェクト

## 背景

将来的に独自アプリケーション（CoaXis）をAIから操作できるようにしたい。

ただし、いきなり複雑なAIエージェントや業務アプリ連携を作るのではなく、技術を段階的に習得することを目的とする。

今回のプロジェクトは技術検証用であり、実用アプリケーションではない。

---

# 最終的に理解したいこと

GitHub Copilot CLIやMCP（Model Context Protocol）を利用すると、AIはどのように外部アプリケーションを理解し、操作できるのか。

特に以下を理解したい。

- AIとの対話
- AIへのコンテキスト提供
- MCPによるツール公開
- AIからのアプリケーション操作
- 将来的なCoaXisへの応用

---

# 目標

最終的には、

- AIがアプリケーションの状態を理解する
- AIが利用可能な機能を認識する
- AIがアプリケーションを操作する

ところまで確認したい。

ただし今回は小さく始める。

---

# STEP1 : GitHub Copilot CLIとの疎通確認

## 目的

WinFormsからGitHub Copilot CLIを呼び出し、AIと会話できることを確認する。

## 画面

以下の非常にシンプルな構成とする。

- 会話履歴表示エリア
- メッセージ入力欄
- 送信ボタン

例

```text
+------------------------------------+
| 会話履歴                           |
|                                    |
| User: こんにちは                    |
| AI:   こんにちは！                  |
|                                    |
+------------------------------------+
| 入力欄                     [送信]   |
+------------------------------------+
```

## 完了条件

ユーザーがメッセージを入力し、

GitHub Copilot CLI

↓

応答取得

↓

画面表示

ができること。

---

# STEP2 : AIへ説明するためのUIモデル作成

## 目的

画面上のコントロールをAIへ説明できるようにする。

この段階ではMCP実装は不要。

例えば画面上に以下が存在するとする。

- SaveButton
- CancelButton
- NameTextBox

これらをAIへ説明可能なオブジェクトモデルとして表現したい。

例

```csharp
public sealed class UiElement
{
    public string Name { get; init; }
    public string ControlType { get; init; }
    public string Description { get; init; }
}
```

## 完了条件

AIへ

「どのようなコントロールが存在するか」

を説明できる状態になっていること。

まだ操作は不要。

---

# STEP3 : AIから操作できるAPIを作る

## 目的

MCP実装を見据えてアプリケーション操作を抽象化する。

例えば以下のようなAPIを持つ。

```csharp
SetText(string controlName, string value);

PressButton(string controlName);

GetUiState();
```

## 想定シナリオ

ユーザー

```text
名前につよしを入力して保存して
```

AI

```text
SetText(NameTextBox, "つよし")
PressButton(SaveButton)
```

将来的にこのような実行ができることを目指す。

---

# STEP4 : MCP対応

## 目的

STEP3で作成した操作APIをMCP Toolとして公開する。

ここで初めてMCPを利用する。

公開する候補例

```text
GetUiState
SetText
PressButton
```

## 完了条件

AIがMCP経由でアプリケーションを操作できること。

---

# STEP5 : CoaXisへの応用

本プロジェクトで得た知見を利用し、将来的にCoaXisへ展開する。

例えば、

- OpenProduct
- OpenProcess
- HighlightShape
- FocusCamera

などのUseCaseをAIへ公開することを想定している。

ただし今回は実装対象外。

---

# 技術要件

- .NET 8
- C#
- WinForms
- Dependency Injection利用可
- MVPまたは同等のシンプルな構造
- 技術検証を優先
- 過度な抽象化は行わない
- 過剰なレイヤ分割は行わない
- 小さく作って動作確認を重視する

---

# 設計方針

このプロジェクトの目的はMCPやAI連携を学ぶことである。

そのため、

- エージェントフレームワーク
- プラグインシステム
- 汎用ツールレジストリ
- 将来を見越した大規模な抽象化

は現時点では不要。

以下の順番で進めたい。

1. AIと会話する
2. UIを説明する
3. UIを操作する
4. MCP化する
5. CoaXisへ応用する

まずは最小構成で成功体験を得ることを優先する。

---

# 最初に実施してほしいこと

1. プロジェクト構成案を提示する
2. 最小構成の設計を説明する
3. STEP1の実装を開始する
4. 動作確認方法を提示する

過剰設計は避け、技術検証として最もシンプルな実装を提案してほしい。