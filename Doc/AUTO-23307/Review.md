# Review 記錄

## 索引

| 回合 | 工具與模型 | 發現數 | 處置摘要 |
| --- | --- | --- | --- |
| 第 1 回合 | Copilot CLI、gpt-6.2-astra、high | 11（必修 10、建議 1） | 全部已修正（DEC-43）；REV-4 回溯至 SPEC-15 |
| 第 2 回合 | Copilot CLI、gpt-6.2-astra、high | 10（必修 7、建議 2、提問 1）；前回合 11 項複核通過 | 全部已修正（DEC-47） |
| 第 3 回合 | Copilot CLI、gpt-6.2-astra、high | 4（必修 1、建議 1、提問 2）；前回合 10 項複核 | 全部已修正（DEC-49）；不再跑第 4 回合 |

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

## 第 2 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23307 規範指引的初版痛點修正 |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 比對基準 | 分支起點 `e7e0601f`；上回合受審 HEAD `0a788298`；本回合受審 HEAD `6c000ce0`。只審兩個受審 HEAD 之間的差異。 |
| 工具與模型 | GitHub Copilot CLI 1.0.116、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-01 |

### 六段結果

| 段 | 結果與依據 |
| --- | --- |
| 1 門檻 | 依請求執行 `Tools\GuidelineCheck\GuidelineCheck.bat -Issue Doc\AUTO-23307`：PASS（35 檔、139 個引用，連結與方向均通過）；`powershell -NoProfile -ExecutionPolicy Bypass -File Doc\AUTO-23307\Check.ps1`：TEST-4、TEST-11 的自動部分均 PASS。兩項結束碼均為 0；無產品 C# 修改，不建置。人工抽查另見 REV-19，不能以自動門檻代替。 |
| 2 追溯 | 增量為首回合報告 `cd790b5a`、修正與共用 bug 文件 `2fe95c56`（STEP-16）、skill 分工／setup 拆分／DoD 合併 `6c000ce0`（STEP-17）；均在議題範圍。新清單少了從需求往交付物查漏的方向（REV-12），工作目錄的新歸屬也未同步到所有主文件（REV-18）。 |
| 3 功能正確性 | 以正常入口、缺前置資料、零／一標題、失效片段與無共識的回溯案例走查。舊探針的清除已有失敗條件；回溯的例外、建檔及 worktree 的入口另見 REV-14～REV-16。 |
| 4 規範 | 依實際 diff 查規範表：兩份 PowerShell 腳本對通用規範，議題文件對文件規範，Plan 與測試對檢查與測試；skill、指引與工具 README 另對規範維護。沒有產品、建置腳本或第三方庫變更。 |
| 5 設計品質 | 六段清單已集中，setup 四份的主要職責可區分，Claude 工具說明不再向上索取團隊命名。清單合併另改變了必修項的停點（REV-13）；環境規範與 Git 規範應由上層依動作分流，不宜互相反向引用（REV-16）。 |
| 6 文件 | bug 與 feature 的模板、README 的分段勾選、相容性說明與 release note 草稿均存在。安裝前提、主文件、最終測試結果與對團隊的說明仍有落差（REV-17～REV-21）。依請求，VS Copilot 的人工部分及部署未決不列發現；本回合不是人工 final review 放行。 |

### 前回合 11 項複核

| 原發現 | 受審 HEAD 的結果 |
| --- | --- |
| REV-1　每個 STEP 的提交規則 | 通過。在指引與 skill 中，條文只留在 Git 流程的 Commit 一節，施工規則改為引用。 |
| REV-2　同層引用 | 通過。Goal 的架構需求與 Spec 的架構圖說明都改為「同層不循環」，不再禁止同層單向引用。 |
| REV-3　Claude 路徑規則 | 通過。Goal 的需求、Plan 的驗證與施工步驟都要求記錄結果並移除探針，不因實測可行就建規則。 |
| REV-4　bug 與舊議題的檔案定位 | 通過。新 bug 的 Goal、Spec 有專用章節，沿用同一份 Plan 寫 TEST、STEP；接手舊議題時，issue skill 入口明示先依該 README 索引對應舊檔，不必轉檔。 |
| REV-5　規劃審查對象 | 通過。第 7 階段點名 Plan；階段表明定測試與實作一起審，只沿用第 4 階段的放行條件。 |
| REV-6　已審內容先停再改 | 原案例通過。回溯先停受影響的 STEP、由人決定，修改後再審；不同情境「尚未審查但命中另一煞車條件」另以提問列於 REV-14。 |
| REV-7　零／一標題 | 通過。唯讀呼叫受審函式，首次與快取均一致：單標題只接受完整的「規範表」，不接受「規範」；無標題回傳空集合，不拋例外。 |
| REV-8　行內相對路徑 | 通過。以工具文件為來源，將 `../workflow/git.md` 與 `.github/workflow/git.md` 兩種寫法送入受審解析器，均解析到同一份上層規範。 |
| REV-9　殘留規則目錄 | 通過。實際工作樹無該目錄，TEST-4 通過；以記憶體輸入執行受審判斷及結果函式，模擬空目錄存在時回報 FAIL，失敗計數為 1，未建立目錄。 |
| REV-10　工具層不依賴團隊分支格式 | 原問題通過。工具文件只說明預設值與改名能力，提交前改名的規則已歸 Git 流程；從「建立 worktree」能否走到該規則是另一個入口問題（REV-16）。 |
| REV-11　受託 reviewer 分流 | 通過。本次請求先命中受託分支，使用指定增量；沒有啟動另一位 reviewer，也不走施工方的更新索引、處置或提交步驟。 |

### 四項重點

1. **模組化與單向引用：不通過。** 掃描到的連結沒有向上或同層循環；安裝、建置、執行環境、部署佔位也已分開。人工按步驟閱讀才會發現，建立議題所需的 DoD 來源、建立 worktree 所需的分支規則未從相應入口送達；「照抄清單」的指令則寫了兩次（REV-15、REV-16、REV-19）。
2. **Copilot CLI 在指定時機取得規範：不通過。** 本 session 已載入常駐檔，從其路由表與實際可見的 skill 逐條追查如下。七個情境都有入口，但開 bug、全新電腦第一次建置、建立 worktree 仍有缺口；這是規範讀取驗證，未實際改產品檔、安裝、建置、建立 worktree 或再委託。
3. **產出文件有架構：結構通過，最終共識不通過。** 文件規範以表列共同檔案，bug 的 Goal 分現象、重現與影響，Spec 分原因、預期行為與相容性，Plan 共用且要求重現測試。本議題 Goal 按痛點分組、Spec 有分層圖與 REQ 對照、Plan 有測試結果與施工對照；但單讀主文件仍會找錯工作目錄規範、誤判 DoD 的來源或重等 reviewer 選模（REV-18～REV-20）。
4. **各階段可觸及煞車機制：清單可達，但停點不完全通過。** 常駐清單適用全程；階段 1～3、5～6 的草案與人工標記由流程分工及主文件規範承接，4、7 明定人工放行，8 明定無共識要停，9 回溯、10 review 追溯與處置也各有入口。11～13 由人放行、送 MR、合併及結案；handoff 與 release-note 都未授權逕行 push。例外在回溯把「尚未審查」當成可直接修改的條件，以及新版清單只明訂第一段失敗時停下（REV-14、REV-13）。

| 指定情境 | 僅從常駐路由與 skill 追到的規範及內容 |
| --- | --- |
| 修改 `MyCAM\Program.cs` | `coding/rules-by-file.md` 同時命中原始碼與 C# → `coding/general.md` 的編碼、專案約束及 `coding/csharp.md` 的命名與語法；不是畫面檔。 |
| 修改 `MyCAM\StartupForm.Designer.cs` | 命中上述兩列及畫面列 → 另讀 `coding/ui-style.md` 的 Designer 與版面規則；完成前從 `coding/testing.md` 查建置、UICheck 與何時加跑 runtime。 |
| 「開議題」處理 bug | `issue/SKILL.md` → `workflow/issue.md` 階段表、`workflow/git.md` 分支、`docs/issue.md` 的 README 與 bug 骨架；規劃讀 `coding/testing.md`，施工先確認重現測試在修正前失敗。建立 README 當下缺 DoD 清單入口（REV-15）。 |
| 「自我 review」 | `issue/SKILL.md` 階段 10 → `review/SKILL.md` 自己 review → `workflow/review.md` 的清單、報告與處置；清單再導向 `coding/testing.md` 與 `coding/rules-by-file.md`。草稿由 `release-note/SKILL.md` 導向 `workflow/git.md`。 |
| 「委託 review」 | `review/SKILL.md` → `review/delegate.md`；施工方讀 `request-template.md`、`tools/copilot-cli.md`，使用同目錄的 `Invoke-CopilotReview.ps1`。受託端以請求檔指定的清單、提交及權限為準，不接手處置。 |
| 新電腦第一次建置 | 安裝與建置兩列 → `setup/install.md` 的 VS／v143、`setup/build.md` 的方案組態與 `Build.bat`；若亦為新 clone，工作目錄列另導向 `setup/workspace.md` 的 DLL、Custom 與首次建置後的 `CopyRef.bat`。安裝文件沒有列出 C# 目標套件（REV-17）。 |
| 建立新的 worktree | 直接命中 `setup/workspace.md`，再依連結讀 `setup/build.md`；若指定 Claude Code，其工具文件也導回 workspace。這些路徑可完成環境準備，卻不會走到 `workflow/git.md` 的 worktree 提交前改名規則（REV-16）。 |

### 發現

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-12 | 2 | 必修 | `.github/workflow/review.md:24` | 合併後只從已有的程式、測試往回追，不再查舊清單要求的「每個 REQ、SPEC 都有實作與測試」；整條已核准的需求若沒有 STEP 也沒有 TEST，現有項目仍可全勾。請在追溯段恢復正向覆蓋檢查，與反向的範圍檢查並列。 | 已修正 |
| REV-13 | 5 | 必修 | `.github/workflow/review.md:9` | 原規則是前一段的必修未解決就不進入耗費人力的後段，新文只在第 1 段未通過時停止；例如第 2 段發現整條需求漏作，仍可要求人進行實機驗證。DEC-46 決定合併清單，沒有取消後續各段的停點；請保留原停點並區分可繼續的靜態檢查。 | 已修正 |
| REV-14 | 3 | 提問 | `.github/workflow/issue.md:44` | REV-6 解決的是「已審內容先停再改」，但新括號允許尚未審查時直接改；若新增的測試草案牽涉更改既有測試工具，仍獨立命中 DEC-22 的工具異動條件。是否將這個例外限定為「未審查且不涉及其他無共識的重點對象」，避免跳過人工決定？ | 已修正 |
| REV-15 | 3 | 必修 | `.claude/skills/issue/SKILL.md:9`、`.github/docs/issue.md:279` | 建立議題只要求讀 Git 分支及議題文件第 1、6 節，README 範本的 DoD 只有佔位文字；照指定章節建立 bug 或 feature，都無從照抄六段與 final review 項目。請由建立步驟導向議題流程第 5 節的 DoD 入口，不在範本複製清單或增加反向依賴。 | 已修正 |
| REV-16 | 3 | 必修 | `.github/copilot-instructions.md:75`、`.github/workflow/git.md:59` | 直接說「建立新 worktree」只讀到環境準備；工具若建立預設分支，從這個入口到提交前都沒有指向新增的改名規則。請在上層區分「建立 worktree」與「準備既有工作目錄」，建立時經 issue／Git 的 Worktree 節再讀 workspace，保留工具層不向上引用的修正。 | 已修正 |
| REV-17 | 6 | 建議 | `.github/setup/install.md:5` | 全新電腦的安裝入口只列 VS 和 v143，但 `MyCAM.csproj` 目標是 .NET Framework 4.8.1，直接參考的 `CommonData.csproj` 是 4.8；只選 C++ 元件並不能保證預設 C# 建置有兩套參考組件。建議在安裝檔列出 .NET 桌面開發與兩版 targeting pack 的確認方式，不把安裝步驟搬回建置檔。 | 已修正 |
| REV-18 | 2 | 必修 | `Doc/AUTO-23307/Goal.md:155`、`Doc/AUTO-23307/Spec.md:122`、`Doc/AUTO-23307/Plan.md:105` | STEP-17 已把新工作目錄準備移至 workspace，REQ-10 和 SPEC-14 仍指定 build；TEST-10 的方法也只讀 build，卻要驗收四份 setup 的內容。請按 DEC-45 的四份分工同步需求、規格與抽查方法，讓只讀主文件的人能找到並驗收正確檔案。 | 已修正 |
| REV-19 | 1 | 必修 | `Doc/AUTO-23307/Plan.md:160`、`.github/workflow/issue.md:49`、`.github/workflow/review.md:7` | TEST-3 的通過依據說 DoD 只在 issue，與同表 TEST-6 和實際的 review 清單相反；兩份流程又都指示「README 照抄並逐項勾選」。請讓 issue 只導向清單，保留單一操作指示，並用搬移後的實際來源重做及回填抽查。 | 已修正 |
| REV-20 | 6 | 必修 | `Doc/AUTO-23307/README.md:26`、`Doc/AUTO-23307/Plan.md:172` | 本增量已提交第一回合報告及修正，交接也明列第二回合進行中，TEST-15 的最終結果卻仍是「待人決定模型」；接手人無法判斷要重新委託，還是只須驗收。請施工方依實際返回狀態、異動範圍及其餘子項回填，未驗證的部分單列，不直接改成全部通過。 | 已修正 |
| REV-21 | 6 | 建議 | `Doc/AUTO-23307/README.md:87` | Release Note 仍告訴團隊「feature 與 bug 兩套結構」，沒有說明 DEC-42 已取消兩套檔案組合，讀者可能繼續另建 `Bug.md`。建議直接寫「共用 Goal、Spec、Plan；bug 只換 Goal、Spec 的章節」，再保留測試與實作規劃合併的說明。 | 已修正 |

## 第 3 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23307 規範指引的初版痛點修正 |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 比對基準 | 分支起點 `e7e0601f`；本回合只審上回合受審 HEAD `6c000ce0` 到受審 HEAD `32a1837b` 的增量。 |
| 工具與模型 | GitHub Copilot CLI 1.0.116、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-01 |

### 六段結果

| 段 | 結果與依據 |
| --- | --- |
| 1 門檻 | `Tools\GuidelineCheck\GuidelineCheck.bat -Issue Doc\AUTO-23307`：PASS（35 檔、141 個引用；連結與方向均通過）。`powershell -NoProfile -ExecutionPolicy Bypass -File Doc\AUTO-23307\Check.ps1`：TEST-4、TEST-11 的自動部分均 PASS；兩項結束碼均為 0。增量沒有產品 C# 修改，不建置；自動門檻通過不等於整份 DoD 通過。 |
| 2 追溯 | `40233cf1` 提交第 2 回合報告，`32a1837b` 提交其處置、索引與 STEP-18。Spec 文末涵蓋 REQ-1～REQ-11，Plan 文末對 SPEC-1～SPEC-29 均列 TEST、STEP；反查本次修改可對到 DEC-47 核定的十項修正，無範圍外產品或工具變更。新安裝條件的驗收缺口見 REV-22。 |
| 3 功能正確性 | 以七個正常入口、Designer 同時命中多列、空白 README 的 DoD 佔位、未審草案涉及既有測試工具等情境走查。新議題使用 worktree 的路徑通過；已有交接記錄時有不同分流（REV-23）。本次沒有新增檔案控制代碼、程序或暫存探針；議題以舊檔清除對應資源釋放，TEST-4 通過。 |
| 4 規範 | 依實際 diff 查規範表：議題文件對 `docs/issue.md`，Plan 的測試另對 `coding/testing.md`；常駐檔、skill、流程與安裝指引對 `docs/guideline.md`。報告索引的 10 項與第 2 回合明細相符（必修 7、建議 2、提問 1），沒有改寫第 1 回合。 |
| 5 設計品質 | 抽查 DoD 清單、照抄指令、分支命名及環境準備，條文各有歸屬；工具層不必回頭查上層才能理解安裝或建置指令。REV-23 是讀取時機，不是連結方向錯誤。 |
| 6 文件 | Bug 骨架、相容性說明、release note 草稿與後續處理的分類均可定位。第 2 回合已結束，README 卻仍指向該回合；TEST-15 的整項結果也未交代剩餘子項（REV-24、REV-25）。依請求，VS Copilot 人工部分及部署未決不列發現；本回合不代替人工放行。 |

### 第 2 回合修正複核

| 原發現 | 受審 HEAD 的結果 |
| --- | --- |
| REV-12 正向覆蓋 | 通過。追溯段與本議題 README 都要求從每個 REQ、SPEC 找 STEP 與 TEST；不再只查已有交付物的來源。 |
| REV-13 前段必修的停點 | 通過。追溯段若發現需求漏作而列必修，只能續做 AI 靜態檢查，不能要求人進行後段實機驗證。 |
| REV-14 未審草案的例外 | 通過。即使草案尚未審查，更改既有測試工具仍命中常駐清單，不能直接修改。 |
| REV-15 建立 README 時取得 DoD | 通過。建立步驟明指議題流程的 DoD 節；順著連結可取得六段項目與 final review 項目，不必從空白範本猜。 |
| REV-16 建立 worktree 的入口 | 新議題案例通過。常駐路由先進 `issue`，建立步驟讀到 Git 的 worktree 節及提交前改名規則；接手既有議題是另一個入口條件（REV-23）。 |
| REV-17 新電腦的 C# 元件 | 通過。安裝指引明列 .NET 桌面開發及兩版 targeting pack，可對上 `MyCAM.csproj` 的 4.8.1 與 `CommonData.csproj` 的 4.8。 |
| REV-18 工作目錄文件的歸屬 | 通過。REQ-10、SPEC-14 均指向 workspace；TEST-10 的方法已涵蓋四份 setup 文件，不再只讀 build。 |
| REV-19 DoD 單一來源 | 通過。六段與 final review 項目在 `workflow/review.md`；「README 照抄」的操作指令僅留在 `workflow/issue.md`。TEST-3 已改記這兩個來源的不同職責。 |
| REV-20 委託測試的狀態 | 委託子項通過：Plan 已據兩回合結果記錄 HEAD、分支及異動範圍，不再等待選模。整項 TEST-15 仍為「部分通過」，剩餘驗收能否辨識見 REV-25。 |
| REV-21 Bug 文件的團隊說明 | 通過。Release Note 已明說兩類議題共用 Goal、Spec、Plan，bug 只換前兩份的章節，與骨架一致。 |

### 四項重點

1. **模組化與單向引用：通過。** 安裝元件在 install、建置命令在 build、未追蹤 DLL 與 `CopyRef.bat` 的執行時機在 workspace，deploy 只佔位。從建立步驟能向下取得 Git 命名與環境準備，從 DoD 入口能讀到清單；沒有用純名稱藏起反向依賴，也沒有在 skill 或 setup 重建清單。
2. **Copilot CLI 在指定時機取得規範：新議題的七條路徑通過；既有議題另建 worktree 的情況不通過。** 下表只從本 session 已載入的常駐路由與 skill 往下追，已核對目的檔與指定章節；未修改情境檔、建置、建立 worktree 或再委託 reviewer。這不是 VS Copilot 的驗證。
3. **產出文件有架構：結構通過，驗收資訊不完全通過。** `docs/issue.md` 以檔案與審查點對照，bug 的 Goal 分現象、重現與影響，Spec 分原因與預期行為，沿用同一 Plan 並要求重現測試。本議題 Goal 按痛點分組，Spec 有分層圖與 REQ 對照，Plan 分測試結果、施工與 SPEC 對照；工作目錄歸屬已一致，但單讀 Plan 還不能判斷 TEST-15 哪項未驗證。
4. **各階段可觸及煞車機制：通過。** 階段 1～3、5～6 由常駐清單、流程分工與主文件標記判斷哪些事交人決定；4、7 明定等人放行；8 遇無共識只停受影響的 STEP；9 回溯先判斷是否可改；10 的 review 要查 DEC 並保留必修停點。11～13 由人放行、送 MR、合併與結案；受託 reviewer 不處置，`handoff` 交代未決事項、`release-note` 只交付 MR 內容，兩者都不授權自行 push。

| 指定情境 | 從常駐路由或 skill 實際追到的規範 |
| --- | --- |
| 修改 `MyCAM\Program.cs` | `coding/rules-by-file.md` 命中原始碼與 C# 兩列 → `coding/general.md` 的編碼、專案約束，以及 `coding/csharp.md` 的格式、命名與語法。 |
| 修改 `MyCAM\StartupForm.Designer.cs` | 同上，再命中畫面列 → `coding/ui-style.md` 的 Designer 與版面規則；完成前從 `coding/testing.md` 讀到 Debug／Release、UICheck 及何時加跑 runtime。 |
| 「開議題」處理 bug | `issue/SKILL.md` → `workflow/issue.md`、`workflow/git.md`、`docs/issue.md`；建立 README 時由流程的 DoD 節讀到 `workflow/review.md`。規劃再讀 `coding/testing.md`，重現測試須在修正前失敗。 |
| 「自我 review」 | `issue/SKILL.md` 階段 10 → `review/SKILL.md` 自己 review → `workflow/review.md` 六段、報告與處置；清單連到檢查表與規範表。草稿另由 `release-note/SKILL.md` 讀 `workflow/git.md`。 |
| 「委託 review」 | `review/SKILL.md` → `review/delegate.md` → 請求範本、`Invoke-CopilotReview.ps1` 及 `tools/copilot-cli.md`。受託端以請求檔限定的提交與權限執行，不走施工方的處置。 |
| 新電腦第一次建置 | 安裝與建置路由 → `setup/install.md` 的工作負載、目標套件與 v143，`setup/build.md` 的組態與 `Build.bat`；新 clone 另讀 `setup/workspace.md`，區分建置前的 DLL 準備與建置後的 `CopyRef.bat`。 |
| 建立新的 worktree | 常駐路由 → `issue/SKILL.md` 建立階段 → `workflow/git.md` 的分支與 worktree 兩節 → `setup/workspace.md` 的新目錄準備；已有 README 而依交接跳到施工階段時不經這一步。 |

### 發現

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-22 | 2 | 建議 | `Doc/AUTO-23307/Plan.md:105`、`Doc/AUTO-23307/Plan.md:106` | TEST-10 雖改為通讀四份 setup，安裝的通過條件仍只查 VS 與 v143；刪掉這次新增的 .NET 桌面工作負載或任一目標套件，照表仍可判通過。建議讓既有抽查核對 C# 專案的目標版本與安裝清單，不必另建測試。 | 已修正 |
| REV-23 | 3 | 提問 | `.claude/skills/issue/SKILL.md:7`、`.claude/skills/issue/SKILL.md:9` | DEC-47 決定建立 worktree 要經 `issue` 讀 Git 規則，但為已有 README、交接在階段 8 的議題另建 worktree 時，入口要求從交接步驟繼續，只有階段 1 會讀 Git 的 worktree 節。是否讓「建立 worktree」先讀該節及環境準備，再回原階段，不必重新建立議題？ | 已修正 |
| REV-24 | 6 | 必修 | `Doc/AUTO-23307/README.md:8`、`Doc/AUTO-23307/README.md:23`、`Doc/AUTO-23307/README.md:26` | 本增量已提交第 2 回合報告及 STEP-18，交接入口卻仍分別寫「等人確認後跑第 2 回合」、「STEP-1～STEP-17」與「第 2 回合增量 review 進行中」。只讀 README 的新 session 會重啟已完成的回合；請同步狀態與下一步，保留真正待人工的事項，不代填審查通過。 | 已修正 |
| REV-25 | 6 | 提問 | `Doc/AUTO-23307/Plan.md:172` | DEC-47 要求依實際結果回填；這次已確認委託完成，但整項仍列「部分通過」，且備註沒有對應方法第 2 子項「以 issue 做測試驗證、自我 review 並勾選 DoD」的結果。該子項是未驗證、已做但受人工待辦阻擋，還是另有剩項？建議在同列點名未完成項與接手者，以免再重跑已完成的委託。 | 已修正 |
