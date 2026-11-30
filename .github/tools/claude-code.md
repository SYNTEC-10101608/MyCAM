# Claude Code

以 Claude Code 協作時讀本文件；不使用的成員不需要讀。Claude Code 為選用工具，團隊流程不依賴它。

## 1. 載入方式

1. 根目錄的 `CLAUDE.md` 以 `@` 引用 `.github/copilot-instructions.md`，與 Copilot 讀同一份常駐檔。
2. `.claude/skills/` 下的 skill 依使用者的說法觸發，與 Copilot 共用。
3. 個人偏好寫在 `CLAUDE.local.md`（不進版控）或使用者全域的 `~/.claude/CLAUDE.md`，不改變團隊規範的要求。
4. 路徑規則：`.claude/rules/*.md` 以 `paths` 指定檔案，Claude Code 讀到符合的檔案後才載入該規則，對話開始時不載入；實測讀 `.cs` 後載入、讀 `.md` 時不載入（2026-11-30，Claude Code 2.1.332）。每份規則檔對應規範表的一列，只有 `paths` 與一行引用規範檔，內容不重寫；這是 Claude 端的輔助，Copilot 仍靠常駐的路由表。

## 2. Worktree

1. Claude Code 建立的 worktree 位於 `.claude/worktrees/<名稱>/`（列入 `.gitignore`），分支名稱為 `worktree-<名稱>`，建立後以 `git branch -m` 改為 Git 流程的分支命名。
2. 未追蹤的檔案不會出現在新 worktree。需要的檔案列在 repo 根目錄的 `.worktreeinclude`，Claude Code 建立 worktree 時自動由主 checkout 複製；`.claude/settings.local.json`（個人的 Claude 設定，只在 worktree 根目錄讀取）也列在其中。其餘準備見[建置的新工作目錄](../setup/build.md#新工作目錄)。
3. `CLAUDE.local.md` 不需複製：worktree 位於 repo 底下，Claude Code 會從上層的主 checkout 載入；因此不要在 repo 的上層目錄放 `CLAUDE.md` / `CLAUDE.local.md` 的備份，否則會重複載入。
