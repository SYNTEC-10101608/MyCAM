# 討論記錄

## DEC-1 分支命名

1. 考量：原分支 `AUTO-23307_f_AICollabProcess_2nd` 的 `_2nd` 指規範優化的第二輪，不是同一議題的後續 MR，與 `process-git.md` 第 2 節第 2 項的後綴用法衝突；「第幾輪」也看不出這一輪在做什麼。
2. **分支改名為 `AUTO-23307_f_GuidelinePainPointFix`，中文摘要「規範指引的初版痛點修正」**。改名時分支只在本機、沒有 commit；worktree 資料夾與 Remote Control host 名稱沿用舊名，不影響功能。

## DEC-2 共同基準

1. 考量：團隊成員的 AI 工具不同，規範要以大家都有的環境為基準。
2. **基準為 GitHub Copilot、Visual Studio 2026 18.12 以上、.NET Framework C# WinForms、Git 版控、GitLab MR**。
3. **VS 版本下限由 18.5 改為 18.12**（`team/env-ai-tools.md` 第 1 節）：本議題之後的測試都以 18.12 以上進行，下限與實際驗證的版本一致。
4. **.NET Framework 4.8 / 4.8.1 混用維持現況**，不影響協作流程。

## DEC-3 C++ 建置工具組

1. 考量：`PostTool`、`FCLTool` 的 `PlatformToolset` 為 v143（VS 2022），VS 2026 預設為 v145；新成員只裝 VS 2026 時無法建置 C++ 專案，`env-build.md` 沒寫這個前置條件。
2. **`project/env-build.md` 新增「安裝元件」一節，寫明需另裝 MSVC v143 建置工具**。
3. **升級到 v145 列後續處理（TODO-1）**。

## DEC-4 多個 remote

1. 考量：部分成員另有 GitHub remote 做多機協作，「以遠端 `master` 為基準」在多個 remote 時有歧義。
2. **不列為痛點，維持 AUTO-23290 DEC-2.7 的決策：remote 配置寫在個人指引，團隊與專案規範不寫**。
3. 盤點結果：團隊與專案規範、skill 只有 `process-git.md` 第 1 節第 4 項「push 前先詢問 remote 與分支」，屬通用寫法，沒有個人 remote 配置外漏。

## DEC-5 分類盤點

1. 考量：現行指引分團隊與專案兩層、依時機讀取，交互引用複雜，AI 執行中常沒讀到該讀的文件，或讀進不相關的內容。
2. **規範依主題分為七類**：AI 協作習慣、議題處理流程、開發規範、文件規範、測試與外部工具、非 VS 的 AI 工具、專案環境建置與部署。
3. **交接屬於 AI 協作習慣**：交接是 AI 建議切換 session 時才需要的動作，不是議題流程的階段。`SESSION.md` 未提交，多機協作時會遺失，本議題一併修正。
4. **圖示設計併入 UI 風格**。
5. **Git 流程歸入議題處理流程**，作為附加規範。
6. **新增規範維護文件**：說明規範本身如何維護，與規範內容、議題文件規範分開。
7. **補上測試規範**：目前只有 TestPlan 的分類，沒有「怎樣算測過、怎麼寫測試」。
8. **使用手冊不列入專案指引**，指引也不引用它；手冊目前沒有維護，列後續處理（TODO-2）。
9. **部署目前不存在，與建置包在一起**：架構預留部署的位置，部署流程在本議題後段補上，現在不寫。

## DEC-6 團隊與專案內容合併

1. 考量：團隊與專案分層造成跨層互指（如 `team/process-review.md` ↔ `project/process-review.md`）；分層的價值只在團隊層要搬到其他專案時。
2. **依主題一份文件，專案限定的內容寫成獨立章節**；搬到其他專案時只替換這些章節。

## DEC-7 依路徑自動載入

1. 盤點 AUTO-23290：VS 2026 Copilot 實測未依 `applyTo` 自動載入（AUTO-23290 REV-19、TEST-16，TEST-16 於 18.12 重跑），Claude Code 只依 `@` 載入，兩者實際都靠索引或自行搜尋。
2. **架構不依賴依路徑自動載入**；必讀內容要由常駐入口或 skill 明確導向。

## DEC-8 第三方依賴（`reference/`）

1. 考量：現行「不修改、不升級 `reference/`，除非議題明確要求」不是團隊原有的規範；`reference/` 是重要的第三方依賴，異動容易造成相容性異動或重大規格變更。
2. **改為重點描述：異動 `reference/` 屬相容性異動，須在 SPEC 寫明**，不禁止修改。

## DEC-9 架構與命名

1. 考量：規範要像程式一樣模組化、單向引用，並讓 agent 能正確找到該讀的內容；資料夾與檔名要能一眼看出分類與內容。
2. **模組分四種，引用只往下**：常駐（入口）→ skill（流程）→ 規範（宣告式規則）→ 環境與工具；具體規範可引用通用規範，反向不行。
3. **目錄以資料夾表示分類、檔名表示主題**：
   1. `.github/copilot-instructions.md` 為唯一常駐檔：協作原則（含交接時機）、文件通則、專案簡介、路由表；合併兩份概觀，原本的維護方式移到 `docs/guideline.md`。
   2. `coding/`（開發規範）、`docs/`（議題文件與規範維護）、`workflow/`（流程的附屬規範，如 `git.md`）、`setup/`（專案建置，預留部署）、`tools/`（repo 外部工具：VS Copilot、Copilot CLI、Claude Code）。
   3. `.claude/skills/` 依動作命名：`issue`、`review`、`release-note`、`handoff`。
4. **檔案跟著擁有它的模組**：
   1. 只有某個 skill 使用的腳本與範本放在該 skill 的資料夾（`Invoke-CopilotReview.ps1` 移到 `review/`）。
   2. repo 自有的工具放在 `Tools/<名稱>/`，含腳本與使用說明 `README.md`；指引只在需要的地方寫「何時必須使用、通過條件」並連結 README，規則只寫一處（UICheck 寫在 review 門檻）。
5. **新工作目錄（clone 或 worktree）的準備併入 `setup/build.md`**；何時使用 worktree 寫在 `workflow/git.md`；`env-ai-tools.md` 拆入各工具的文件。
6. **刪除專案地圖（`coding-architecture.md`）**：結構可由程式碼讀出；讀不出的約束（C# 7.3、C++ 專案很少修改、`reference/` 異動屬相容性異動）移到 `coding/general.md` 的專案限定章節。

## DEC-10 Skill 的定位

1. 考量：現行 skill 只列必讀文件，觸發後還要跳讀多份文件；「委託 review」與「review」兩個 skill 搶同一類觸發，實際使用時委託被當成自己 review。
2. **流程步驟寫在 skill，規範條文留在規範檔，由 skill 單向引用**（取代 AUTO-23290 DEC-21 的 skill 原則）。
3. **`review` 與 `ai-tools-review` 合併為 `review`**：第一步依使用者的說法分流為自己 review 或委託；委託的步驟放在同資料夾的附屬檔。

## DEC-11 交接

1. 考量：`SESSION.md` 不提交，多機協作時會遺失。
2. **取消 `SESSION.md`；`handoff` skill 把目前階段、下一步、未決事項寫入議題 `README.md` 的「交接」一節並 commit**；push 仍先詢問。

## DEC-12 寫程式時讀規範

1. 考量：施工階段沒有 skill 觸發，AI 沒有回頭查索引，寫程式時沒讀到 coding 規範。在 STEP 列出適用規範仍依賴 AI 規劃時就知道規範存在，並增加文件的解讀成本。
2. **由常駐的路由表在寫程式時直接導向規範**，STEP 不列適用規範。
3. **Claude Code 的路徑規則（`.claude/rules/` 搭配 `paths`）列為驗證項目**：可行時，Claude 端加一層自動載入，規則檔只引用 `.github/coding/`，規範內容不重寫；不可行就不用。Copilot 一律靠路由表。

## DEC-13 規範表與檢查表

1. 考量：規範與測試在多個流程時機都會用到（寫程式、自我 review、review 的門檻與規範段、沒走 skill 的臨時修改）；上層若直接引用個別規範檔，新增規範時每個時機都要改。
2. **以兩張表當作介面，都以「修改了什麼」查詢**：規範表（修改的檔案 → 規範檔）、檢查表（修改範圍 → 必跑檢查 → 通過條件）；寫程式時以預計修改的檔案查，review 時以實際的 diff 查。
3. **兩張表放在 `coding/` 同一層**：規範表為 `coding/rules-by-file.md`（檔名說明內容與查詢依據），檢查表與測試規則放在 `coding/testing.md`；常駐檔只以前置條件的寫法引用兩者。
4. **各 skill 在需要的步驟寫明查哪一張表，直接引用表，不經過常駐檔**；新增規範或檢查只在表中加一列。

## DEC-14 測試相關內容的歸屬

1. 考量：測試的規則、文件格式與工具用法分散在 `process-issue.md`、`process-docs.md`、`tool-uicheck.md`，權責不清。
2. **`coding/testing.md`**：檢查表、怎樣算測過與怎麼寫測試、BUG 重現測試（修正前失敗；無法自動化時寫明人工步驟與預期結果，由 `process-issue.md` 移入）。
3. **`docs/issue.md`**：TestPlan 的章節、分類、TEST 編號與追溯。
4. **`Tools/<工具>/README.md`**：各工具的執行方式與環境。
5. 「怎樣算測過」的具體內容在撰寫 `testing.md` 時討論；專案目前沒有自動測試專案（相關規劃見 AUTO-23290 TODO-2）。
