# Review 記錄

## 索引

| 回合 | 工具與模型 | 發現數 | 處置摘要 |
| --- | --- | --- | --- |
| 第 1 回合 | Copilot CLI、gpt-6.2-astra、high | 11（必修 10、建議 1） | 全部已修正（DEC-43）；REV-4 回溯至 SPEC-15 |

## 第 1 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23307 規範指引的初版痛點修正 |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 比對基準 | `e7e0601f`；受審 HEAD `0a788298` |
| 工具與模型 | GitHub Copilot CLI 1.0.116、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-01 |

### 六段結果

| 段 | 結果與依據 |
| --- | --- |
| 1 門檻 | `Tools\GuidelineCheck\GuidelineCheck.bat -Issue Doc\AUTO-23307`：PASS（32 檔、128 個引用，連結與方向均通過）；`powershell -NoProfile -ExecutionPolicy Bypass -File Doc\AUTO-23307\Check.ps1`：TEST-4、TEST-11 的自動部分均 PASS；兩個結束碼均為 0。人工抽查「規則只寫一處」不通過（REV-1）。無產品 C# 修改，依請求不建置。 |
| 2 追溯 | 從 11 個 REQ 對到 29 個 SPEC，再對到 TEST、STEP 與分支 diff；UICheck 訊息與設定檔註解只改說明路徑，符合 DEC-33 的授權，未見範圍外的產品變更。對照表有列不等於內容一致：兩項已定案的行為仍有相反的需求或施工指示（REV-2、REV-3）。 |
| 3 功能正確性 | 正常情境見下方路由表；不合理輸入、零或一個標題、測試失敗後的回溯，分別揭露工具或流程缺口（REV-4～REV-9）。議題把資源釋放對應到撤除舊檔：受審樹沒有路徑規則資料夾，但自動檢查未能保證這項結果。 |
| 4 規範 | 依 diff 查規範表：腳本與設定對通用規範、工具的 `.cs` 對 C#、測試對檢查與測試、`Doc` 對議題文件；指引另對規範維護。沒有 Designer、畫面版面或語系 XML 異動。實際未符合的單一來源與引用方向分列 REV-1、REV-10。 |
| 5 設計品質 | 四層目錄與工具歸屬清楚，但有以名稱隱藏的跨層依賴，以及受託 reviewer 會走入施工方步驟的分流缺口（REV-10、REV-11）。 |
| 6 文件 | 常駐檔保留跨階段判斷與路由，工具細節可按需讀取；主文件有層次，但尚未完全反映最後共識。`Plan.md` 的結果表涵蓋 TEST-1～TEST-18；TEST-12～TEST-14 的 VS 部分依請求待人工，不列發現。受審版 TEST-15 是「部分通過」：本回合實際執行了委託 reviewer 的部分，施工方仍須確認返回狀態與異動範圍、回填最終結果；README 所列部署決定也尚未結案。因此不能把本回合完成當作 DoD 或人工審查通過。 |

### 四項重點

1. **模組化與單向引用：不通過。** 工具掃到的引用沒有向上或同層循環；人工從「在 Claude worktree 改分支名」追查，卻必須從工具層回頭找流程層才知道怎麼命名（REV-10）。另有同一條提交規則分散在流程與 skill（REV-1），只驗證連結圖不會發現。
2. **Copilot CLI 在指定時機取得規範：通過（限六個指定情境）。** 本 session 已載入專案常駐檔 `.github/copilot-instructions.md`，`CLAUDE.md` 的 `@` 匯入亦指向同一檔；可見 `issue`、`review`、`handoff`、`release-note` 四個專案 skill。以下從常駐路由逐條追查，確認目的檔存在且有對應內容；未修改情境檔、另啟 reviewer 或建置 worktree。這不替代 VS Copilot 實測。
3. **產出文件有架構：不通過「只讀主文件即可判斷最終做法」；章節結構本身通過。** `docs/issue.md` 分 feature、bug，並給三份骨架；本議題 Goal 按痛點分組，Spec 以分層圖與新舊對照表說明，Plan 分長期／議題測試、結果、施工與追溯。問題不是篇幅：同一條引用規則在 Spec 前後有兩種答案，照 Plan 施工又會重建已決定不用的檔案（REV-2、REV-3）。
4. **各階段可觸及煞車規則：清單可達，但執行順序不通過。** 階段 1～3 由常駐清單、`issue` 與文件標記處理；4～7 由人放行規格與規劃；8 遇無共識項目停受影響的 STEP；9～10 由測試回溯與 `review` 的追溯、處置接手；11～13 由人確認、送 MR、合併及結案。`handoff` 記未決事項、push 前詢問，`release-note` 只交付 MR 內容，委託流程也把處置留給人。缺口在第 9、10 階段：回溯條列先叫 AI 改文件、才叫它停，受託 reviewer 的預設分流又容許自行修正（REV-6、REV-11）。

| 指定情境 | 從常駐路由實際追到的檔案與內容 |
| --- | --- |
| 修改 `MyCAM\Program.cs` | `coding/rules-by-file.md` 同時命中原始碼與 C# → `coding/general.md`（編碼、專案約束）、`coding/csharp.md`（格式、命名、語言用法）。 |
| 修改 `MyCAM\StartupForm.Designer.cs` | 同上兩列，再命中畫面列 → `coding/ui-style.md` 的 Designer 節（可設計性、語意差異）；驗收由 `coding/testing.md` 的畫面列決定是否另跑 runtime。 |
| 「開議題」 | `issue/SKILL.md` → `workflow/issue.md`（階段與分工）、`workflow/git.md`（開分支）、`docs/issue.md`（建立資料夾與 README）。 |
| 「委託 review」 | `review/SKILL.md` 分流到 `review/delegate.md` → `workflow/review.md`（六段與報告）、`request-template.md`（受審提交與權限）、`Invoke-CopilotReview.ps1` 與 `tools/copilot-cli.md`（啟動環境）；受託端再依請求查檢查表與規範表。 |
| 「交接」 | `handoff/SKILL.md` → `docs/issue.md` 的 README 範本；從分支找到議題 README，交接節記階段、下一步與未決事項，缺節時有新增位置。 |
| 建置新的 worktree | 直接到 `setup/build.md`：先按「新工作目錄」備妥未追蹤 DLL 與 `Custom`，再依「命令列建置」執行，第一次建置後跑 `CopyRef.bat`。 |

### 發現

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-1 | 1 | 必修 | `.github/workflow/issue.md:33`、`.claude/skills/issue/SKILL.md:15` | 「每個 STEP 一個 commit」已在 `.github/workflow/git.md:21` 定義，另外兩處又各寫一次；日後只改 Git 規範就會留下不同指令。保留 Git 規範為來源，施工步驟只引用它，並重做 TEST-3 的單一來源抽查。 | 已修正 |
| REV-2 | 2 | 必修 | `Doc/AUTO-23307/Spec.md:20`、`Doc/AUTO-23307/Goal.md:71` | 兩處仍禁止同層「通用 → 具體」，但 Spec 的維護規格與 DEC-37 已定案為同層只禁循環。審查者會把工具正確放行的單向引用判錯；請同步兩處，不改既定的分層判準。 | 已修正 |
| REV-3 | 2 | 必修 | `Doc/AUTO-23307/Plan.md:274`、`Doc/AUTO-23307/Goal.md:128` | 兩處仍指示實測可行就建立 Claude 路徑規則；實測確實可行，但 DEC-40 決定不建立，依 STEP-12 重做就會產生 STEP-15 又要刪掉的檔案。請將需求與施工步驟改成驗證後移除探針、保留結果，不重開採用與否的討論。 | 已修正 |
| REV-4 | 3 | 必修 | `.claude/skills/issue/SKILL.md:11`、`.github/workflow/issue.md:55` | Bug 把 SPEC、TEST、STEP 寫在 `Bug.md`，但從規格審查起，skill、驗證與 DoD 又硬性要求 `Spec.md`、`Plan.md`；接手仍用 `TestPlan.md` 或 README 的舊議題也會找錯檔或被迫轉檔。請依議題類型與現有索引定位審查、執行與記錄的章節，並走一次只有 `Bug.md` 與 README 的流程。 | 已修正（回溯至 SPEC-15，DEC-42） |
| REV-5 | 3 | 建議 | `.claude/skills/issue/SKILL.md:14` | 即使是 feature，規劃審查的「同第 4 步」也連同「請人審查 Spec」一起帶入，未明示這次要審測試與實作規劃。建議直接點名規劃文件的 TEST、STEP，僅將「等人明確放行」引用同一條審查點規則。 | 已修正 |
| REV-6 | 3 | 必修 | `.github/workflow/issue.md:42` | 回溯第 1 項先要求修改文件及程式，第 2 項才判斷是否涉及已審內容；例如測試失敗需要改 API 時，照順序會在取得共識前就改動規格。應先判定是否煞車，待人決定後才更新下游並重審，讓未受影響的 STEP 照常進行。 | 已修正 |
| REV-7 | 3 | 必修 | `Tools/GuidelineCheck/GuidelineCheck.ps1:192`、`Tools/GuidelineCheck/GuidelineCheck.ps1:342` | 用現有單標題 `rules-by-file.md` 呼叫受審函式，回傳的是字串 `規範表`，所以不存在的片段 `#規範` 也通過；無標題的 `issue/SKILL.md` 則回傳空值，無法正常列出壞錨點。請讓快取與非快取分支都保留集合型別、比對完整錨點，並涵蓋零／一標題。 | 已修正 |
| REV-8 | 3 | 必修 | `Tools/GuidelineCheck/GuidelineCheck.ps1:207` | 在工具文件行內分別寫相對路徑 `../workflow/git.md` 與 repo 根路徑 `.github/workflow/git.md`，同指一個上層檔，受審解析器只回報後者。請相對於來源檔解析明確的相對檔案路徑，再沿用分層檢查；這是可解析的路徑，不是 DEC-39 留給人工抽查的純名稱。 | 已修正 |
| REV-9 | 3 | 必修 | `Doc/AUTO-23307/Check.ps1:97` | TEST-4 的通過條件要求沒有 `.claude/rules/`，腳本遇到該目錄卻只加 note；若之後留下空目錄或探針檔，這項檢查仍可回報 PASS。應將存在該目錄列入失敗，並用有／無該目錄的案例確認結束碼。 | 已修正 |
| REV-10 | 5 | 必修 | `.github/tools/claude-code.md:14` | 工具文件要求使用者改成「Git 流程的分支命名」，但名稱格式只在上層 `workflow/git.md`；從工具文件開始操作的人缺少完成步驟的規則，連結檢查也看不見這個依賴。請讓工具文件只說明預設分支與改名能力，把「何時依團隊格式改名」留在開分支的流程。 | 已修正 |
| REV-11 | 5 | 必修 | `.claude/skills/review/SKILL.md:10` | 「依 REVIEW-REQUEST.md 做 review」不是請求再委託，依「其他說法」會落入自己 review，後續步驟要求更新索引、允許改檔及 commit；與委託範本的 reviewer 權限相反，增量回合也可能拿錯基準。請優先辨認已有請求檔且被指定為 reviewer 的情境，只依請求的提交、範圍與寫入限制執行，不走施工方的處置。 | 已修正 |
