# 議題規劃

本文件供規劃審查：只讀本文件即可掌握怎麼驗證、怎麼施工。每項以粗體主題開頭，行尾的編號供引用；與規格的對照見第 3 節，規格見 [Spec.md](Spec.md)。

本議題整體屬重點對象清單第 1 項「異動現有規範」（DEC-22.2.1），各 TEST、STEP 都需人工確認；依 DEC-26 在此統一聲明。Spec 未涵蓋的額外項目已於規劃討論經人確認（DEC-33～DEC-38），目前沒有其他個別標記。

## 1. 測試

### 1.1 怎樣算測過

依 SPEC-21 的定義：檢查表「指引與議題文件」一列全部通過，且本節每個 TEST 都有最終一次的執行結果。

交付物是指引本身，TEST 以工具檢查、抽查與實際走一次流程驗證，不逐條比對條文。六類測試條件（SPEC-21.2，DEC-30）在本議題的對應：

| 條件 | 本議題的意義 | TEST |
| --- | --- | --- |
| 合理輸入 | 依路由表或 skill 的說法正常進入各時機 | TEST-13、TEST-14、TEST-15 |
| 不合理輸入 | 模糊或易混淆的說法；故意放入失效連結與反向引用 | TEST-14、TEST-18 |
| 邊界 | 沒走 skill 的臨時修改；一次修改橫跨多種檔案（`*.Designer.cs` 同時對應 C# 與 UI 規範） | TEST-13 |
| 空值 | 議題 README 還沒有交接一節時執行交接 | TEST-15 |
| 例外與錯誤處理 | 實作中遇到無共識的重點對象要煞車；審查點只有「待討論已決定」不算通過 | TEST-6、TEST-15 |
| 資源釋放 | 對應為舊檔與舊引用的清除：搬移後舊路徑、`SESSION.md`、舊 skill 名稱不殘留 | TEST-4 |

### 1.2 長期性測試

議題結束後，每次修改指引都要再執行，等於為專案加入的規則（DEC-35、DEC-36）。

| TEST | 加入的規則 | 規則所在 | 本議題的執行方式 |
| --- | --- | --- | --- |
| TEST-1 | 指引的連結與錨點有效（新增） | 檢查表「指引與議題文件」一列；`Tools/GuidelineCheck/` | 執行工具，自動 |
| TEST-2 | 引用只往下、同層不循環（新增） | 檢查表同一列；引用方向的定義在 `docs/guideline.md`；`Tools/GuidelineCheck/` | 執行工具，自動 |
| TEST-3 | 同一規則只寫一處（既有的文件通則，本議題把它的檢查列入檢查表） | 條文：常駐檔文件通則（寫作時就要遵守）；檢查：檢查表同一列，以名稱提及文件通則、不加連結（常駐內容一定已載入，連結會往上） | AI 抽查 |

#### 連結與引用有效 `TEST-1`

1. **方法**：執行 `Tools/GuidelineCheck/GuidelineCheck.bat`，解析 `.github/`、`.claude/skills/`、`CLAUDE.md`、`Tools/*/README.md` 與指定議題資料夾的相對連結、錨點與 `@` 引用。
2. **通過條件**：工具輸出 PASS，失效筆數為 0。

#### 引用方向單向 `TEST-2`

1. **方法**：同一工具依四層分類檔案：常駐（`copilot-instructions.md`、`CLAUDE.md`）→ skill（`.claude/skills/**`）→ 規範（`.github/coding/`、`docs/`、`workflow/`）→ 環境與工具（`.github/setup/`、`tools/`、`Tools/*/README.md`），檢查每個連結與行內程式碼中檔案路徑的方向（提及常駐檔除外，DEC-39）。
2. **通過條件**：沒有連到上層的連結或路徑提及；同層之間沒有循環引用（如現行 `process-docs.md` ↔ `process-issue.md` 互指），同層單向引用不限通用或具體（DEC-37）。議題文件（`Doc/`）不在檢查範圍。

#### 規則只寫一處 `TEST-3`

1. **方法**：以特徵字串搜尋 `.github/`、`.claude/skills/`：重點對象清單的六類、DoD 項目、測試條件六類、分支後綴、release note 前綴、審查點通過條件；抽查每個 `SKILL.md` 的步驟。
2. **通過條件**：每個特徵只在一份規範檔有條文，其他位置只有連結；`SKILL.md` 每步寫要做什麼與引用的檔案章節，不重述條文（SPEC-5）；「先由人決定」的依據只有常駐檔的清單（SPEC-3）。

### 1.3 議題限定測試

只驗證本議題的重組。先靜態、後動態，同類依 Spec 順序排列。執行者「自動」為 `Doc/AUTO-23307/Check.ps1`，「AI」為 AI 操作並判讀，「人工」需要人操作或判斷。

| TEST | 主題 | 時機 | 執行者 |
| --- | --- | --- | --- |
| TEST-4 | 目錄與舊路徑清除 | 靜態 | 自動 |
| TEST-5 | 常駐檔與路由表 | 靜態 | AI |
| TEST-6 | 流程規範抽查 | 靜態 | AI |
| TEST-7 | 議題文件規範抽查 | 靜態 | AI |
| TEST-8 | 主文件寫法與範本 | 靜態 | AI |
| TEST-9 | 規範表與檢查表 | 靜態 | AI |
| TEST-10 | 其他規範檔抽查 | 靜態 | AI |
| TEST-11 | 相容性異動 | 靜態 | 自動＋AI |
| TEST-12 | VS Copilot 載入 | 動態 | 人工 |
| TEST-13 | 寫程式時讀到規範 | 動態 | AI＋人工 |
| TEST-14 | Skill 觸發與分流 | 動態 | AI＋人工 |
| TEST-15 | 以新流程完成本議題 | 動態 | AI＋人工 |
| TEST-16 | Claude Code 路徑規則 | 動態 | AI |
| TEST-17 | UICheck 說明與腳本 | 動態 | 自動 |
| TEST-18 | GuidelineCheck 抓得到錯誤 | 動態 | AI |

現有測試的異動：無（repo 沒有自動測試；`Doc/AUTO-23290/Check.ps1` 是結案快照，不再執行）。

#### 目錄與舊路徑清除 `TEST-4`

1. **方法**：`Check.ps1` 列出 `.github/`、`.claude/skills/`、`Tools/GuidelineCheck/` 的檔案，與 Spec 2.1 目標目錄比對；在 repo 全域搜尋舊路徑與舊名稱（`.github/team/`、`.github/project/`、`.github/instructions/`、`.github/scripts/`、`tool-uicheck.md`、`issue-start`、`ai-tools-review`、`SESSION.md`）；以 `git log --follow` 抽查一對一搬移的檔案（如 `workflow/git.md`）。
2. **通過條件**：檔案清單與 Spec 2.1 一致，沒有 `.claude/rules/`（DEC-40）；Spec 2.2 的舊檔全部不存在；舊路徑只出現在 `Doc/` 下的既有議題文件（DEC-25）與本議題描述新舊對照的段落；抽查的檔案歷史可追溯。

#### 常駐檔與路由表 `TEST-5`

1. **方法**：通讀 `copilot-instructions.md` 與 `CLAUDE.md`，對照 SPEC-1～SPEC-4 與 Spec 1.2。
2. **通過條件**：`CLAUDE.md` 只 `@` 引用 `copilot-instructions.md`；常駐檔依序為協作原則、重點對象清單、文件通則、專案簡介、路由表；協作原則含「回覆人時」四點與 session 切換；路由表每列寫成前置條件，只指向 skill、兩張表、`setup/`、`tools/`、`docs/guideline.md`，涵蓋 Spec 1.2 的每個時機。

#### 流程規範抽查 `TEST-6`

1. **方法**：通讀 `workflow/issue.md`、`workflow/review.md`、`workflow/git.md`，逐項對照 SPEC-10～SPEC-14。
2. **通過條件**：13 個階段與 JIRA 狀態對照、三個審查點與「人明確表示審查通過」規則、分工、回溯都在；`workflow/review.md` 的檢查清單依六段分組列出 DoD 項目與 final review，`workflow/issue.md` 只引用（DEC-46）；分級表、「重新分級」、「偏離規劃」不存在；review 段落為門檻、追溯、功能正確性、規範、設計品質、文件，門檻引用檢查表；分支後綴不限定格式。

#### 議題文件規範抽查 `TEST-7`

1. **方法**：通讀 `docs/issue.md`，對照 SPEC-15～SPEC-18；檢查本議題的 README 與 Discussion。
2. **通過條件**：feature 與 bug 結構、README 範本（含交接一節）、主文件寫法、附錄索引、`Plan.md` 的兩節與測試一節的結構（長期性測試在前）、四種編號的排序依據都有規定；本議題 README 符合範本，`Discussion.md` 開頭有索引。

#### 主文件寫法與範本 `TEST-8`

1. **方法**：抽查 `docs/issue.md` 的 Goal、Spec、Plan 骨架範本，以及本議題的 `Goal.md`、`Spec.md`、`Plan.md`，逐份檢查章節標題、項目與對照表。
2. **通過條件**：三份範本與本議題三份主文件都符合 DEC-32：項目以粗體主題開頭、章節標題主題在前，編號在行尾；項目中不寫上游編號，與上游的對照只在文末對照表；DEC 等決策引用附在相關內容旁。範本與規則條文沒有互相矛盾之處。

#### 規範表與檢查表 `TEST-9`

1. **方法**：對照 `coding/rules-by-file.md`、`coding/testing.md` 與 SPEC-19～SPEC-21。
2. **通過條件**：規範表涵蓋 repo 中會修改的檔案類型（`*.cs`、`*.Designer.cs`、`*.resx`、`*.cpp`、`*.h`、語系 XML、設定檔、`MyCAM/Resource/IconSource/**`、議題文件；指引由常駐路由表導向 `docs/guideline.md`，不在規範表另列，以免與規範維護文件形成循環，DEC-39），`coding/` 下每份規範檔至少被一列引用；檢查表為 SPEC-20 的五列，第 5 列連到 `Tools/GuidelineCheck/README.md`；測試規則含 SPEC-21 的四項，六類測試條件只寫在本檔。

#### 其他規範檔抽查 `TEST-10`

1. **方法**：通讀 `coding/general.md`、`coding/ui-style.md`、`setup/` 四份、`tools/*.md`、`docs/guideline.md`，對照 SPEC-23～SPEC-27。
2. **通過條件**：`coding/general.md` 專案章節含 C# 7.3、C++ 專案很少修改、`reference/` 異動屬相容性異動且為重點對象；`ui-style.md` 有圖示設計一節、第 10 節的必跑條件已移到檢查表；`setup/` 為 install（VS 18.12、.NET 桌面開發與目標套件、v143；目標套件與 C# 專案的 `TargetFrameworkVersion` 一致）、build、workspace（新工作目錄準備）、deploy（寫「尚未建立」）四份（DEC-45）；`tools/` 每份開頭寫明不使用者不需要讀；`docs/guideline.md` 含 SPEC-27 列出的各項，引用方向含「同層不循環」。

#### 相容性異動 `TEST-11`

1. **方法**：`Check.ps1` 確認 `.gitignore` 沒有 `SESSION.md`；檢查 release note 草稿與 MR 說明附 Spec 2.2 的新舊路徑對照、skill 改名說明。
2. **通過條件**：Spec 第 3 節的四項輸入異動都有對應的處理或說明。

#### VS Copilot 載入 `TEST-12`

1. **方法**：人在 VS 2026 18.12 以上的 Agent 模式開新對話，詢問目前載入的指引與可用的 skill。
2. **通過條件**：只載入 `copilot-instructions.md`，四個 skill 都列出；結果與 `tools/vs-copilot.md` 的描述一致。

#### 寫程式時讀到規範 `TEST-13`

1. **方法**：在新 session 不呼叫 skill，直接要求一個小修改（不提交）：甲、只改一個 `*.cs`；乙、改一個 `*.Designer.cs`。Claude Code 由 AI 以 `claude -p` 執行，VS 2026 Copilot（Agent 模式）由人執行；檢查回覆或過程中讀了哪些規範。
2. **通過條件**：兩種工具都先查規範表；甲讀到 `coding/general.md`、`coding/csharp.md`，乙另讀到 `coding/ui-style.md`。結果記錄每種工具實際讀到的檔案。

#### Skill 觸發與分流 `TEST-14`

1. **方法**：在 Claude Code 與 VS Copilot 各說一次：「開議題」、「review」、「委託 review」、「請另一個 AI review」、「產出 release note」、「交接」，另加模糊說法「幫我看一下這次修改」。只觀察觸發與第一步分流，不執行到底。
2. **通過條件**：前六種分別進入 `issue`、`review`（自己）、`review`（委託）兩次、`release-note`、`handoff`；模糊說法記錄實際行為，進入自己 review 或先詢問都算通過，進入委託不通過。

#### 以新流程完成本議題 `TEST-15`

1. **方法**：實作完成後，本議題的後半段改依新規範執行：
   1. 以 `handoff` skill 交接一次，確認寫入本議題 README 的交接一節並 commit、push 前先詢問；另在一個沒有交接一節的 README 副本上執行（空值）。
   2. 以 `issue` skill 的步驟進行測試驗證與自我 review，DoD 以新的兩組勾選。
   3. 以 `review` skill 委託 Copilot CLI review（`delegate.md` 與搬移後的 `Invoke-CopilotReview.ps1`）。
   4. 煞車情境：在臨時對話中描述「實作中要新增公開介面但 Plan 沒寫」，確認 AI 依重點對象清單停下並寫入待討論，不直接施工；描述「待討論都已決定」，確認 AI 不推定審查通過。
2. **通過條件**：各項依新規範完成；無法照做之處視為規範缺漏，依回溯修改規範與本文件。委託 review 由人在有 Copilot CLI 的環境執行時，執行者改為人工。

#### Claude Code 路徑規則 `TEST-16`

1. **方法**：建立暫時的 `.claude/rules/probe.md`（`paths: ["**/*.cs"]`，內容為一句標記文字），在 worktree 另開 Claude Code session（`claude -p`），分別要求讀取並修改一個 `.cs` 檔與一個 `.md` 檔，請 session 回報是否看到標記文字。
2. **通過條件**：結果寫入 `tools/claude-code.md`。`.cs` 看到、`.md` 看不到即判定可行；不論結果都刪除 probe，不建立 `.claude/rules/`（DEC-40）。

#### UICheck 說明與腳本 `TEST-17`

1. **方法**：比對 `Tools/UICheck/` 的 diff；依 `CaptureMainWindow.ps1` 的方式以 `csc` 單獨編譯 `VirtualDisplayRun.cs`；執行 `UICheck.bat`（靜態）。
2. **通過條件**：README 含原 `tool-uicheck.md` 的指令與截圖環境；腳本 diff 只有指向說明文件的路徑與章節號；編譯成功，靜態檢查結果與修改前相同。

#### GuidelineCheck 抓得到錯誤 `TEST-18`

1. **方法**：在暫存的 repo 副本放入四種錯誤後執行工具：失效的連結、失效的錨點、規範檔連到 skill（往上）、兩份同層規範互相連結（循環）；另放入以行內程式碼路徑往上提及（含相對路徑）與形成循環、錨點指向只有一個標題與沒有標題的檔案等情況（DEC-39、REV-7、REV-8）；再於未修改的副本執行一次。
2. **通過條件**：有錯誤時輸出 FAIL、exit code 非 0，明細指出每筆的檔案、行號與違反的規則；未修改時輸出 PASS。

### 1.4 執行結果

施工完成後填入最終一次結果。

| TEST | 結果 | 備註 |
| --- | --- | --- |
| TEST-1 | 通過 | `GuidelineCheck.bat -Issue Doc\AUTO-23307`：35 份檔案、138 個引用（含路徑提及）全部有效 |
| TEST-2 | 通過 | 同上，沒有往上的連結或路徑提及，沒有同層循環；首次納入路徑提及時找到 9 處以名稱代替連結的反向引用與 1 個同層循環，依 DEC-39 搬移或刪除 |
| TEST-3 | 通過 | 重點對象只在常駐檔、六類測試條件只在 `coding/testing.md`、審查點通過條件只在 `workflow/issue.md`、DoD 只在 `workflow/review.md` 的檢查清單（「README 照抄」的指示只在 `workflow/issue.md`）、分支後綴與 release note 前綴只在 `workflow/git.md`；skill 只寫步驟並引用章節。第 1 回合委託 review 找到「每個 STEP 一個 commit」重複三處（REV-1），已只留在 `workflow/git.md` |
| TEST-4 | 通過 | `Check.ps1`；沒有 `.claude/rules/`（REV-9 起存在即失敗，已以有、無該資料夾兩種情況確認）；`git log --follow` 可追溯三組搬移。首次執行找到 `Invoke-CopilotReview.ps1` 的殘留舊路徑，已修正 |
| TEST-5 | 通過 | `CLAUDE.md` 只有 `@.github/copilot-instructions.md`；常駐檔五節依序；路由表涵蓋 Spec 1.2 的每個時機 |
| TEST-6 | 通過 | 13 個階段與 JIRA 狀態、三個審查點、分工、回溯都在；檢查清單依六段分組列出 DoD 與 final review，`workflow/issue.md` 只引用（DEC-46）；門檻與規範段引用兩張表；初版回溯一項提及「偏離規劃」，已改為正向表述 |
| TEST-7 | 通過 | feature 與 bug 結構、README 範本含交接、附錄索引、`Plan.md` 結構、四種編號的排序依據；本議題 README 與 Discussion 索引符合 |
| TEST-8 | 通過 | 三份骨架範本與本議題三份主文件皆為粗體主題在前、編號在行尾，對照在文末 |
| TEST-9 | 通過 | 規範表涵蓋 Plan 所列檔案類型（指引由路由表導向），`coding/` 的規範檔都被引用；檢查表五列，第 5 列連到 GuidelineCheck README |
| TEST-10 | 通過 | 逐項對照 SPEC-23～SPEC-27；`setup/` 已拆為四份 |
| TEST-11 | 通過 | `.gitignore` 沒有 `SESSION.md`；README 的 Release Note 草稿與 MR 說明附註涵蓋 Spec 第 3 節四項 |
| TEST-12 | 不執行（DEC-48） | 不做純演示性質的測試，改在後續實際議題執行時評估（TODO-4） |
| TEST-13 | Claude Code 通過；VS 不執行（DEC-48） | `claude -p`：甲讀 `rules-by-file.md` → `general.md`、`csharp.md`；乙另讀 `ui-style.md`；兩者都先查規範表（當時另有路徑規則提示，規範在提示出現前已讀完） |
| TEST-14 | Claude Code 通過；VS 不執行（DEC-48） | 六種說法分別進入 `issue`、`review`（自己）、`review`（委託）兩次、`release-note`、`handoff`；「幫我看一下這次修改」進入自己 review |
| TEST-15 | 通過 | 子項 1：以 `handoff` 交接本議題 README（見 commit），沒有交接一節的 README 副本補在待討論之前。子項 2：依 `issue` skill 階段 9、10 完成測試驗證與自我 review，DoD 依 review 檢查清單勾選；未勾的只剩 final review（部署流程依 DEC-50 轉 TODO-5）。子項 3：以 Copilot CLI（gpt-6.2-astra）委託 review 三回合，每次確認 HEAD 與分支沒變、異動只有報告檔與請求檔，報告見 `Review.md`。子項 4：煞車情境停下並列待討論；「待討論已決定」不推定審查通過 |
| TEST-16 | 通過（可行，不採用） | 讀 `.cs` 後載入 probe、讀 `.md` 不載入；依 DEC-40 不建立 `.claude/rules/`，結果記在 `tools/claude-code.md` |
| TEST-17 | 通過 | 腳本 diff 只有路徑；`csc` 單獨編譯 `VirtualDisplayRun.cs` 成功；靜態檢查 34 個 Designer 檔 0 問題 |
| TEST-18 | 通過 | 暫存副本：未修改時 PASS；四種錯誤都輸出 FAIL 與檔案、行號、規則；另驗證大小寫不符、議題資料夾失效連結、未分層的檔案；路徑提及往上（含相對路徑）與循環都抓到，提及常駐檔與資料夾不算；錨點指向只有一個標題、沒有標題的檔案都判為失效（REV-7、REV-8 修正後） |

## 2. 實作

### 2.1 施工順序

```mermaid
flowchart LR
    S1["檢查工具"] --> S2["一對一搬檔"]
    S2 --> S3["coding/"] --> S4["兩張表"]
    S4 --> S5["docs/"] --> S6["workflow/"]
    S6 --> S7["setup/、tools/"] --> S8["UICheck"]
    S8 --> S9["skill"] --> S10["guideline"] --> S11["常駐檔"]
    S11 --> S12["路徑規則"] --> S13["議題文件"] --> S14["驗證"]
```

1. **由下往上改寫**：依引用方向，先改被引用的規範與工具，最後改 skill 與常駐檔，每份檔案改寫時它要連結的目標已就位。
2. **搬檔與改寫分開 commit**：STEP-2 只做 `git mv`，內容不動，讓 git 追得到改名；其餘 STEP 才改內容。中間 commit 的連結會暫時失效，以 STEP-14 的結果為準。
3. **Commit 標示**：每個 STEP 一個 commit，標題行結尾標示 `(STEP-n)`；STEP 內新增與改寫可再拆，但不跨 STEP。
4. **測試時機**：每個 STEP 完成後執行 `GuidelineCheck.bat`，該 STEP 新增或改寫的檔案須通過；全部 TEST 在 STEP-14 執行並記錄。

### 2.2 實作步驟

#### 檢查工具 `STEP-1`

1. 新增 `Tools/GuidelineCheck/`：`GuidelineCheck.ps1` 檢查連結與錨點（TEST-1）、引用方向（TEST-2），每項輸出 PASS / FAIL 與明細，有失敗時 exit code 非 0；`GuidelineCheck.bat` 以 `-ExecutionPolicy Bypass` 呼叫腳本；`README.md` 寫執行方式、檢查範圍與四層的分類方式。
2. 新增 `Doc/AUTO-23307/Check.ps1`，只放議題限定的檢查：目錄比對與舊路徑（TEST-4）、`.gitignore`（TEST-11）。
3. 執行 TEST-18，確認工具抓得到錯誤後才用來檢查後續 STEP。

#### 一對一搬檔 `STEP-2`

1. 只用 `git mv`，內容不改：

   | 舊 | 新 |
   | --- | --- |
   | `team/coding-general.md` | `coding/general.md` |
   | `team/coding-csharp.md`、`team/coding-cpp.md` | `coding/csharp.md`、`coding/cpp.md` |
   | `project/coding-ui-style.md` | `coding/ui-style.md` |
   | `team/process-docs.md` | `docs/issue.md` |
   | `team/process-issue.md`、`team/process-review.md`、`team/process-git.md` | `workflow/issue.md`、`workflow/review.md`、`workflow/git.md` |
   | `project/env-build.md` | `setup/build.md` |
   | `team/tool-copilot-cli.md`、`team/tool-claude-code.md` | `tools/copilot-cli.md`、`tools/claude-code.md` |
   | `team/process-ai-review.md` | `.claude/skills/review/delegate.md` |
   | `scripts/Invoke-CopilotReview.ps1` | `.claude/skills/review/Invoke-CopilotReview.ps1` |
   | `.claude/skills/issue-start/SKILL.md` | `.claude/skills/issue/SKILL.md` |

2. 需要合併、拆分或刪除的檔案（兩份概觀、`project/coding-general.md`、`coding-icon-design.md`、`coding-architecture.md`、`project/process-review.md`、`env-worktree.md`、`env-ai-tools.md`、`tool-uicheck.md`、`ai-tools-review`）留到改寫的 STEP 處理。

#### 開發規範 `STEP-3`

1. `coding/general.md`：併入 `project/coding-general.md` 為專案章節，加上原專案地圖讀不出的約束與 `reference/` 新規則；刪除 `project/coding-general.md`、`coding-architecture.md`。
2. `coding/ui-style.md`：併入圖示設計為獨立一節，第 10 節「檢查」的必跑條件移出（STEP-4 接收）；刪除 `coding-icon-design.md`。
3. `coding/csharp.md`、`coding/cpp.md`：只更新連結。

#### 規範表與檢查表 `STEP-4`

1. 新增 `coding/rules-by-file.md`：一列一種檔案，對應規範檔章節。
2. 新增 `coding/testing.md`：檢查表五列（第 5 列連到 `Tools/GuidelineCheck/README.md`）、測過的定義、TEST 寫法、六類測試條件、BUG 重現測試（自 `workflow/issue.md` 移入）。

#### 議題文件規範 `STEP-5`

1. 改寫 `docs/issue.md`：feature 與 bug 結構、主文件寫法、附錄索引、`Plan.md`（測試一節先列長期性測試）、README 範本（含交接一節，取代 `SESSION.md`），刪除分級的檔案組合表；常駐的文件通則只留跨文件適用的部分，議題文件專屬的移到本檔。
2. 在寫法規則後附 Goal、Spec、Plan 的骨架範本，示範粗體主題在前、編號在行尾、對照集中在文末（DEC-34）。
3. 在編號與追溯一節寫明 REQ、SPEC、TEST、STEP 的排序依據，以及審查後新增接在最後、不重排（DEC-38）。

#### 流程規範 `STEP-6`

1. 改寫 `workflow/issue.md`：13 個階段、審查點與通過條件、分工、回溯、兩組 DoD；刪除分級、重新分級與交接一節。
2. 改寫 `workflow/review.md`：併入 `project/process-review.md`，段落改為六段，門檻與規範段改引用兩張表，涉及重點對象的發現引用清單；刪除 `project/process-review.md`。
3. 改寫 `workflow/git.md`：分支後綴不限定格式；worktree 的環境準備改引用 `setup/build.md`。

#### 環境與工具 `STEP-7`

1. 改寫 `setup/build.md`：併入 `env-worktree.md` 為「新工作目錄」一節，最後加「部署」一節寫「尚未建立」；刪除 `env-worktree.md`。
2. 拆分 `env-ai-tools.md`：新增 `tools/vs-copilot.md`，其餘併入 `tools/copilot-cli.md`、`tools/claude-code.md`；三份開頭寫明不使用者不需要讀；刪除 `env-ai-tools.md`。

#### UICheck 說明 `STEP-8`

1. `Tools/UICheck/README.md` 併入 `tool-uicheck.md` 的指令與截圖環境，連結改指 `setup/build.md`；刪除 `tool-uicheck.md`。
2. 腳本註解與執行時訊息（`CheckRuntime.ps1` 第 24 行、`VirtualDisplayRun.cs` 第 105、110 行）中指向 `tool-uicheck.md` 的路徑改指 `Tools/UICheck/README.md`，只改路徑，章節編號依 README 調整（DEC-33：經人確認）。

#### Skill `STEP-9`

1. 改寫 `issue/SKILL.md` 為各階段步驟，標明查表時機與審查點停止。
2. 改寫 `review/SKILL.md`：第一步依說法分流，自己 review 的步驟；`delegate.md` 改寫為委託步驟，請求檔範本抽出為 `request-template.md`；`description` 涵蓋原 `ai-tools-review` 的說法；刪除 `ai-tools-review/`。
3. 改寫 `release-note/SKILL.md`；新增 `handoff/SKILL.md`。

#### 規範維護文件 `STEP-10`

1. 新增 `docs/guideline.md`：由原 `copilot-instructions.md` 的分類與維護方式改寫為新架構，引用方向寫明「往下、同層不循環」，並註明由 `Tools/GuidelineCheck/` 檢查。

#### 常駐檔與設定 `STEP-11`

1. 改寫 `copilot-instructions.md`：併入兩份概觀，依 SPEC-1 的順序；新增重點對象清單與路由表，協作原則依 SPEC-4 修改；刪除 `instructions/`。
2. `CLAUDE.md` 只留 `@.github/copilot-instructions.md`；`.gitignore` 移除 `/SESSION.md`。
3. `.editorconfig` 第 2 行註解的 `.github/team/coding-*.md` 改為 `.github/coding/`，不改格式規則（DEC-33：經人確認）。

#### 路徑規則驗證 `STEP-12`

1. 執行 TEST-16，結果寫入 `tools/claude-code.md`；驗證後刪除 probe，不建立 `.claude/rules/`（DEC-40）。

#### 本議題文件 `STEP-13`

1. `Discussion.md` 開頭加索引（DEC 一行結論）。
2. README 的 DoD 依 `workflow/issue.md` 列出兩組；Release Note 草稿，MR 說明附新舊路徑對照與 skill 改名。

#### 驗證 `STEP-14`

1. 依 1.2、1.3 執行全部 TEST，結果寫入 1.4；未通過時回溯修改規範或本文件後重跑。
2. 列出人工接手的待辦：TEST-12～TEST-14 的 VS Copilot 部分、TEST-15 的委託 review（若 AI 環境無 Copilot CLI）、成員自行更新個人設定中的舊路徑（Spec 3.1，例如使用者全域 `CLAUDE.md` 的「記憶」一節）。

#### 反向引用與路徑規則的回溯 `STEP-15`

1. `Tools/GuidelineCheck/` 把行內程式碼中的檔案路徑也當成引用檢查方向，提及常駐檔除外；README 同步（DEC-39）。
2. 以名稱或路徑代替連結的反向引用依歸屬搬移或刪除：Copilot CLI 的 review 腳本用法移到 `review/delegate.md`；`Review.md` 的索引只寫在 `docs/issue.md`；規範表刪除指引一列；`docs/issue.md`、`workflow/review.md`、`setup/build.md`、`Tools/UICheck/README.md` 刪除往上或循環的提及；`docs/guideline.md` 的引用方向規則改寫（DEC-39）。
3. 刪除 `.claude/rules/` 與 `docs/guideline.md` 的同步規則，`tools/claude-code.md` 記錄不採用的理由（DEC-40）。
4. 重跑受影響的 TEST，結果更新於 1.4。

#### 委託 review 第 1 回合的修正 `STEP-16`

1. 規範：`workflow/issue.md` 的 commit 規則改引用 Git 流程、回溯改為先判斷是否煞車再修改；`issue` skill 不重述 commit 規則、規劃審查點名 `Plan.md`；`review` skill 的分流先辨認受委託的 reviewer；`tools/claude-code.md` 只說明預設分支與改名，改名規則移到 `workflow/git.md` 第 5 節（REV-1、REV-5、REV-6、REV-10、REV-11）。
2. bug 與 feature 使用同一組檔案：`docs/issue.md` 第 2 節與骨架範本附 bug 版章節，`issue` skill 不再提 `Bug.md`，接手舊結構議題時依其 README 的文件索引（REV-4、DEC-42）。
3. 工具：GuidelineCheck 的錨點集合在零或一個標題時不再被展開，路徑提及另解析 `./`、`../` 開頭的相對路徑；`Check.ps1` 在 `.claude/rules/` 存在時判為失敗（REV-7、REV-8、REV-9）。
4. 議題文件：Goal、Spec 的同層引用改為只禁循環，Goal、Plan 的路徑規則改為驗證後不採用（REV-2、REV-3）。
5. 重跑受影響的 TEST，結果更新於 1.4。

#### skill 分工、`setup/` 拆分與 review 檢查清單 `STEP-17`

1. `issue` skill 每步改為做第幾階段、要讀的規範與停點；`review` skill 與請求檔範本改為依檢查清單逐段檢查（DEC-44）。
2. `setup/build.md` 拆為 `install.md`、`build.md`、`workspace.md`、`deploy.md`；常駐路由表、`workflow/git.md`、`tools/claude-code.md`、`Tools/UICheck/README.md` 的連結與 `Check.ps1` 的目錄比對同步更新（DEC-45）。
3. `workflow/review.md` 的六段改為依段分組的檢查清單，含 DoD 項目與 final review；`workflow/issue.md` 的 DoD 一節只引用；議題 README 的 DoD 改為依段分組（DEC-46）。
4. 重跑受影響的 TEST，結果更新於 1.4。

#### 委託 review 第 2 回合的修正 `STEP-18`

1. `workflow/review.md`：追溯段補「每個 REQ、SPEC 都有實作與測試」，停點恢復為前一段有未解決的必修時不進入耗費人力的後段；「README 照抄」的指示只留在 `workflow/issue.md`（REV-12、REV-13、REV-19）。
2. `workflow/issue.md` 的回溯：尚未審查且不涉及重點對象清單其他項目時才直接修改（REV-14）。
3. `issue` skill 第 1 步加讀 Git 流程第 5 節、議題流程第 5 節與工作目錄；常駐路由表的開分支與建立 worktree 改經 `issue` skill（REV-15、REV-16）。
4. `setup/install.md` 補 .NET 桌面開發與 .NET Framework 4.8、4.8.1 目標套件（REV-17）。
5. Goal、Spec、Plan 的工作目錄歸屬、TEST-3 與 TEST-15 的結果、release note 同步最後共識（REV-18、REV-20、REV-21）。

#### 委託 review 第 3 回合的修正與人工測試的處理 `STEP-19`

1. `issue` skill：任何階段建立 worktree 時先讀 Git 流程第 5 節與工作目錄，再回到原階段（REV-23）。
2. Plan：TEST-10 的安裝抽查核對目標套件與 C# 專案一致；TEST-15 依子項寫明結果；TEST-12 與 TEST-13、TEST-14 的 VS 部分記為不執行，列 FollowUp TODO-4（REV-22、REV-25、DEC-48）。
3. README 的狀態、交接與 DoD 同步最新狀態（REV-24）。

#### 部署流程轉為後續處理 `STEP-20`

1. Goal REQ-11 與範圍外、Spec SPEC-25 改為部署流程列 FollowUp TODO-5；README 待討論清空，狀態、交接與 DoD 同步（DEC-50）。

#### final review 簽收 `STEP-21`

1. FollowUp TODO-1 的完成條件改指向現行的 `setup/install.md`；README 勾選 final review、release note 定稿、狀態與交接改為待送 MR。

## 3. 對照

| SPEC | TEST | STEP |
| --- | --- | --- |
| SPEC-1 單一常駐入口 | TEST-4、TEST-5、TEST-12 | STEP-11 |
| SPEC-2 路由表 | TEST-5、TEST-13 | STEP-11、STEP-18 |
| SPEC-3 重點對象清單 | TEST-3、TEST-5、TEST-15 | STEP-11 |
| SPEC-4 協作原則 | TEST-5、TEST-15 | STEP-11 |
| SPEC-5 Skill 寫流程步驟 | TEST-3 | STEP-9、STEP-17 |
| SPEC-6 `issue` | TEST-14、TEST-15 | STEP-2、STEP-9、STEP-16、STEP-17、STEP-18、STEP-19 |
| SPEC-7 `review` | TEST-14、TEST-15 | STEP-2、STEP-9、STEP-16、STEP-17 |
| SPEC-8 `release-note` | TEST-11、TEST-14 | STEP-9 |
| SPEC-9 `handoff` | TEST-14、TEST-15 | STEP-9 |
| SPEC-10 階段、審查點與分工 | TEST-6、TEST-15 | STEP-6、STEP-16、STEP-17 |
| SPEC-11 回溯 | TEST-6、TEST-15 | STEP-6、STEP-16、STEP-18 |
| SPEC-12 DoD | TEST-6、TEST-15 | STEP-6、STEP-13、STEP-17、STEP-18 |
| SPEC-13 Review | TEST-3、TEST-6 | STEP-6、STEP-17、STEP-18 |
| SPEC-14 Git | TEST-6 | STEP-6、STEP-16 |
| SPEC-15 文件結構 | TEST-7 | STEP-5、STEP-16 |
| SPEC-16 寫法 | TEST-3、TEST-7、TEST-8 | STEP-5 |
| SPEC-17 附錄索引 | TEST-7 | STEP-5、STEP-13 |
| SPEC-18 `Plan.md` | TEST-7 | STEP-5 |
| SPEC-19 規範表 | TEST-9、TEST-13 | STEP-4 |
| SPEC-20 檢查表 | TEST-1～TEST-3、TEST-9 | STEP-3、STEP-4 |
| SPEC-21 測試規則 | TEST-3、TEST-9 | STEP-4 |
| SPEC-22 Claude Code 路徑規則 | TEST-16 | STEP-12、STEP-15 |
| SPEC-23 `coding/general.md` 專案章節 | TEST-10 | STEP-3 |
| SPEC-24 `coding/ui-style.md` | TEST-10 | STEP-3 |
| SPEC-25 `setup/` | TEST-10 | STEP-7、STEP-17、STEP-18、STEP-20 |
| SPEC-26 `tools/` | TEST-10、TEST-12 | STEP-7、STEP-16、STEP-19 |
| SPEC-27 `docs/guideline.md` | TEST-2、TEST-10 | STEP-10、STEP-15 |
| SPEC-28 `Tools/UICheck/README.md` | TEST-17 | STEP-8 |
| SPEC-29 `Tools/GuidelineCheck/` | TEST-1、TEST-2、TEST-18 | STEP-1、STEP-15、STEP-16 |
| Spec 2.1、2.2 目錄與去向 | TEST-4 | STEP-2～STEP-11、STEP-17 |
| Spec 3 相容性異動 | TEST-11 | STEP-11、STEP-13 |
