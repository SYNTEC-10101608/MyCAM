# GuidelineCheck

檢查指引的連結有效與引用方向單向。

## 執行

從專案根目錄執行（PowerShell）：

| 指令 | 用途 |
| --- | --- |
| `.\Tools\GuidelineCheck\GuidelineCheck.bat` | 檢查指引。 |
| `.\Tools\GuidelineCheck\GuidelineCheck.bat -Issue Doc\AUTO-xxxxx` | 另檢查議題資料夾的連結；多個資料夾以逗號分隔。 |

每項檢查輸出 `PASS` 或 `FAIL`，`FAIL` 逐筆列出檔案、行號與違反的規則；全部通過時 exit code 為 0，否則為 1。

## 檢查範圍

1. 檔案：`.github/` 與 `.claude/skills/` 下的 `*.md`、根目錄 `CLAUDE.md`、`Tools/*/README.md`，以及 `-Issue` 指定的議題資料夾。
2. 連結有效：相對連結的檔案或資料夾存在，大小寫與實際名稱一致（GitLab 區分大小寫）；錨點對得到標題（GitHub 與 GitLab 的產生方式都接受）；`CLAUDE.md` 的 `@` 引用存在（`@~/` 開頭的個人檔案不檢查）。
3. 引用方向：每份檔案依路徑分層，連結不得指向上層，同層之間不得形成循環引用。行內程式碼中的既有檔案路徑也算引用（以 `.github/`、`.claude/`、`Tools/` 開頭，或以 `./`、`../` 開頭的相對路徑），但提及常駐檔不算（常駐檔一定已載入）。議題資料夾只檢查連結，不檢查方向。
4. 不檢查：外部網址、程式碼區塊中的路徑、行內程式碼中的資料夾與含萬用字元或角括號的路徑、只寫名稱（如 skill 名稱）的提及。

## 分層

由上往下：

| 層 | 路徑 |
| --- | --- |
| 1. 常駐 | `CLAUDE.md`、`.github/copilot-instructions.md` |
| 2. Skill | `.claude/skills/**` |
| 3. 規範 | `.github/coding/`、`.github/docs/`、`.github/workflow/` |
| 4. 環境與工具 | `.github/setup/`、`.github/tools/`、`Tools/**` |

`.github/` 下不屬於任何一層的檔案判為失敗：新增資料夾時，先在 `GuidelineCheck.ps1` 的 `Get-Layer` 與本表加入分層。
