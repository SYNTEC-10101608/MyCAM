# Visual Studio Copilot

以 Visual Studio 的 GitHub Copilot 協作時讀本文件；不使用的成員不需要讀。

1. 必要版本：Visual Studio 2026 18.12 以上，Chat 使用 Agent 模式；團隊流程與指引以此版本驗證。
2. 載入方式：
   1. 每次對話常駐載入 `.github/copilot-instructions.md`。
   2. `.claude/skills/` 下的 skill 依使用者的說法觸發，與 Claude Code 共用。
   3. 不依路徑自動載入其他規範（`applyTo` 實測無效）；其餘規範由常駐的路由表與 skill 明確導向後才讀。
3. 確認方式：在 Agent 模式開新對話，詢問目前載入的指引與可用的 skill，應只列出 `copilot-instructions.md` 與全部 skill。
