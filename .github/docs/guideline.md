# 規範維護

修改規範本身（`.github/`、`.claude/skills/`、`CLAUDE.md`、`Tools/*/README.md`）時的規則。規範是團隊的開發規範，同時是 AI 工具的專案指引，人與 AI 讀同一份文件。

## 1. 模組與引用方向

| 層 | 位置 | 內容 |
| --- | --- | --- |
| 1. 常駐 | `.github/copilot-instructions.md`、`CLAUDE.md` | 協作原則、重點對象清單、文件通則、專案簡介、路由表 |
| 2. Skill | `.claude/skills/<動作>/` | 流程步驟 |
| 3. 規範 | `.github/coding/`、`.github/docs/`、`.github/workflow/` | 宣告式規則 |
| 4. 環境與工具 | `.github/setup/`、`.github/tools/`、`Tools/*/README.md` | 建置、外部工具、repo 自有工具的用法 |

1. 引用只往下；同層之間不得形成循環引用，單向引用不限通用或具體。由 [GuidelineCheck](../../Tools/GuidelineCheck/README.md) 檢查。
2. 需要提及上層、或連結會形成循環的文件時，以名稱或程式碼格式的路徑提及，不加連結（如「常駐的重點對象清單」、`.github/workflow/issue.md`）。
3. 檔案跟著擁有它的模組：
   1. 只有某個 skill 使用的腳本與範本放在該 skill 的資料夾。
   2. repo 自有的工具放在 `Tools/<名稱>/`，含腳本與使用說明 `README.md`；規範只寫何時必須使用與通過條件，並連結 README。

## 2. 資料夾與檔名

| 資料夾 | 內容 |
| --- | --- |
| `coding/` | 開發規範、規範表、檢查表與測試規則 |
| `docs/` | 議題文件的結構與寫法、規範維護 |
| `workflow/` | 議題流程、review、Git |
| `setup/` | 專案建置、執行期檔案、新工作目錄；預留部署 |
| `tools/` | repo 外部的 AI 工具（VS Copilot、Copilot CLI、Claude Code） |

1. 資料夾表示分類，檔名以英文表示主題。
2. 檔名不用 `claude.md`：Windows 不分大小寫，Claude Code 會當成 `CLAUDE.md` 自動載入。
3. 新增資料夾時，同步 GuidelineCheck 的分層。

## 3. 常駐門檻

1. 只有 AI 無法自行察覺何時該讀的內容才常駐：協作原則、重點對象清單、文件通則、專案簡介、路由表。
2. 能以動作或修改的檔案辨識時機的內容放在規範層，由路由表、skill 或兩張表導向。
3. 常駐每次互動都付成本，力求精簡；不以行數或工具設限，取捨在 review 的文件段判斷。
4. `CLAUDE.md` 只以 `@` 引用常駐檔；架構不依賴工具依路徑自動載入（如 `applyTo`），必讀內容由常駐的路由表或 skill 明確導向。

## 4. 專案章節

1. 依主題一份文件；專案限定的內容寫成獨立章節（如 `## 專案：MyCAM`），規範搬到其他專案時只替換這些章節。
2. 專案章節可補充或具體化同一份文件的通用規則，不另立專案層的文件。

## 5. 新增規範

1. 規範檔開頭寫適用範圍，不寫「何時讀本文件」：讀取時機由路由表、skill 與兩張表決定，只寫一處。
2. 新增或改名規範檔時，在規範表 `.github/coding/rules-by-file.md` 加一列或在既有列加上章節；新增必跑檢查時，在檢查表 `.github/coding/testing.md` 加一列。上層只引用兩張表，不直接引用個別規範檔。
3. 規範表改了，同步 `.claude/rules/` 的對應規則檔（見 [Claude Code](../tools/claude-code.md) 的路徑規則）。
4. 新的時機若不是以修改的檔案判斷（如建置、使用特定工具），在常駐的路由表加一列。

## 6. Skill

1. 人主動發起、常用、有多個步驟的動作才寫成 skill；以動作命名，放在 `.claude/skills/<動作>/`（Copilot 也讀取）。
2. `SKILL.md` 為 `description`（觸發的說法與時機）加依序的步驟；每步寫要做什麼與引用的規範檔章節，不重述條文。
3. 流程規則寫在規範層，skill 只寫步驟並引用，因為同一條規則常被多個 skill 使用。
4. 規範檔改名或新增章節時，同步 skill 的連結。

## 7. 修改規範

1. 修改任何指引時，在議題文件寫明異動與理由，由 review 的文件段檢查。
2. 修改後執行檢查表中「指引與議題文件」一列的檢查。
