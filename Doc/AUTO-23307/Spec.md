# 議題規格

本文件供規格審查：只讀本文件即可掌握規範重組後的樣子。每條 SPEC 開頭寫出對應的 REQ 與簡述；決策細節在 [Discussion.md](Discussion.md)。

交付物是指引本身，SPEC 只寫決策重點與規則所在的檔案章節，不重述條文。本議題整體屬重點對象清單第 1 項「異動現有規範」（DEC-22.2.1），各 SPEC 都需人工確認；依 DEC-26 在此統一聲明，以下只在另有理由時額外標記。

## 1. 操作規格

### 1.1 模組與引用方向

```mermaid
flowchart TD
    A["常駐入口<br/>copilot-instructions.md"] --> B["Skill（流程步驟）<br/>issue / review / release-note / handoff"]
    A --> C["規範（宣告式規則）<br/>coding/ docs/ workflow/"]
    B --> C
    C --> D["環境與工具<br/>setup/ tools/ Tools/*/README.md"]
    B --> D
```

引用只往下；同層中具體規範可引用通用規範，反向不行（DEC-9.2）。

### 1.2 各時機怎麼讀到規範

| 時機 | 入口 | 讀到的規範 |
| --- | --- | --- |
| 任何時候 | 常駐檔 | 協作原則、重點對象清單、文件通則、路由表 |
| 開議題、需求到規劃 | `issue` skill | `workflow/issue.md`、`docs/issue.md`、`workflow/git.md` |
| 寫程式（含沒走 skill 的臨時修改） | 常駐路由表 → 規範表 | `coding/rules-by-file.md` 以預計修改的檔案查出的規範檔 |
| 測試驗證、自我 review | `issue` skill | `coding/testing.md` 的檢查表；規範表以 diff 查 |
| 自己 review 或委託 review | `review` skill | `workflow/review.md`、兩張表；委託時另讀 skill 附屬檔 |
| 產出 release note、MR 內容 | `release-note` skill | `workflow/git.md` |
| 切換 session | `handoff` skill | 議題 `README.md` 交接一節的寫法（`docs/issue.md`） |
| 建置、準備工作目錄 | 常駐路由表 | `setup/build.md` |
| 使用特定 AI 工具 | 常駐路由表 | `tools/<工具>.md` |
| 修改規範本身 | 常駐路由表 | `docs/guideline.md` |

## 2. 實作規格

### 2.1 目標目錄

```text
CLAUDE.md                       只以 @ 引用常駐檔
.github/
  copilot-instructions.md       唯一常駐檔
  coding/
    general.md                  通用 Coding Style＋專案章節
    csharp.md
    cpp.md
    ui-style.md                 含圖示設計
    rules-by-file.md            規範表
    testing.md                  檢查表與測試規則
  docs/
    issue.md                    議題文件的結構與寫法
    guideline.md                規範維護
  workflow/
    issue.md                    流程階段、分工、回溯、DoD
    review.md                   review 內容、報告格式、處置規則
    git.md                      版本、分支、commit、release note、worktree
  setup/
    build.md                    建置、執行期檔案、新工作目錄（預留部署）
  tools/
    vs-copilot.md
    copilot-cli.md
    claude-code.md
.claude/skills/
  issue/SKILL.md
  review/SKILL.md、delegate.md、request-template.md、Invoke-CopilotReview.ps1
  release-note/SKILL.md
  handoff/SKILL.md
Tools/UICheck/README.md         併入 UICheck 指引的用法與截圖環境
```

### 2.2 現行檔案的去向

| 現行 | 去向 |
| --- | --- |
| `copilot-instructions.md` 的分類與維護方式 | `docs/guideline.md` |
| `instructions/team-overview.instructions.md` | 協作原則、文件通則、索引併入常駐檔；流程索引改為路由表 |
| `instructions/project-overview.instructions.md` | 專案簡介、議題編號、索引併入常駐檔 |
| `team/coding-general.md`、`project/coding-general.md` | `coding/general.md`（專案內容為獨立章節） |
| `team/coding-csharp.md`、`team/coding-cpp.md` | `coding/csharp.md`、`coding/cpp.md` |
| `project/coding-ui-style.md`、`project/coding-icon-design.md` | `coding/ui-style.md`；第 10 節「檢查」的必跑條件移到檢查表 |
| `project/coding-architecture.md` | 刪除；讀不出的約束移到 `coding/general.md` 專案章節 |
| `team/process-issue.md` | `workflow/issue.md`；交接一節改由 `handoff` skill 處理 |
| `team/process-docs.md` | `docs/issue.md`；指引議題的寫法（第 4 節第 4 項）一併保留 |
| `team/process-review.md`、`project/process-review.md` | `workflow/review.md`；門檻改引用檢查表 |
| `team/process-ai-review.md` | 流程步驟到 `review/delegate.md`，請求檔範本到 `review/request-template.md` |
| `team/process-git.md` | `workflow/git.md` |
| `project/env-build.md`、`project/env-worktree.md` | `setup/build.md` |
| `team/env-ai-tools.md` | 拆入 `tools/vs-copilot.md`、`tools/copilot-cli.md`、`tools/claude-code.md` |
| `team/tool-copilot-cli.md`、`team/tool-claude-code.md` | `tools/copilot-cli.md`、`tools/claude-code.md` |
| `project/tool-uicheck.md` | `Tools/UICheck/README.md` |
| `scripts/Invoke-CopilotReview.ps1` | `.claude/skills/review/` |
| skill `issue-start`、`review`、`ai-tools-review`、`release-note` | `issue`、`review`（合併）、`release-note`，新增 `handoff` |

### 2.3 常駐檔

1. SPEC-1 單一常駐入口（REQ-1.3：兩份概觀併入唯一常駐檔）：`.github/copilot-instructions.md` 依序為協作原則、重點對象清單、文件通則、專案簡介（含議題編號格式）、路由表；`CLAUDE.md` 只保留 `@.github/copilot-instructions.md`。
2. SPEC-2 路由表（REQ-1.6、REQ-6.2：不靠自動載入，寫程式時由常駐檔導向規範）：以「要做的事」列出入口，寫成前置條件（「修改程式碼前，先以 `coding/rules-by-file.md` 查出要讀的規範」），只指到 skill、兩張表、`setup/`、`tools/`、`docs/guideline.md`，不直接列個別 coding 規範檔。
3. SPEC-3 重點對象清單（REQ-5：「先由人決定」的唯一依據）：內容為 DEC-22.2 的六類；三個時機的用法與煞車後處理（DEC-22.4、DEC-22.5）寫在清單下；協作原則第 2.1 項改為引用清單，`workflow/issue.md`、`workflow/review.md` 也只引用。
4. SPEC-4 協作原則（REQ-7.2、REQ-8）：「回覆人時」改為 DEC-24 的四點；新增 session 切換一項，寫 DEC-23 的主動提議時機與「人可隨時要求」，做法引用 `handoff` skill。

### 2.4 Skill

1. SPEC-5 Skill 寫流程步驟（REQ-2.1：步驟在 skill，條文在規範檔）：`SKILL.md` 為 `description` 加依序的步驟；每步寫要做什麼與引用的規範檔章節，不重述條文。
2. SPEC-6 `issue`（REQ-2.2、REQ-3）：涵蓋建立議題到 final review 前的全部階段，每個階段一步，步驟中寫明何時查規範表與檢查表、何時停在審查點。取代 `issue-start`。
3. SPEC-7 `review`（REQ-2.3：合併兩個 review skill）：第一步依使用者說法分流；自己 review 的步驟寫在 `SKILL.md`，委託的步驟在 `delegate.md`，請求檔範本在 `request-template.md`，`Invoke-CopilotReview.ps1` 同資料夾。觸發說法涵蓋原 `ai-tools-review` 的說法。
4. SPEC-8 `release-note`（REQ-2.2）：步驟引用 `workflow/git.md`；release note 寫入議題 `README.md`，merge 階段組成 MR 說明（DEC-16.4）。
5. SPEC-9 `handoff`（REQ-7.1：交接寫入議題 README 並 commit）：把目前階段、下一步、未決事項寫入 `README.md` 交接一節並 commit；push 先詢問。

### 2.5 流程規範

1. SPEC-10 `workflow/issue.md` 的階段與分工（REQ-3.1～REQ-3.5）：DEC-15.2 的 13 個階段與 JIRA 狀態對照；三個審查點（規格審查、規劃審查、final review），只有人明確表示「審查通過」才算通過，待討論都已決定不等於通過（DEC-31）；DEC-15.6 的分工；指引提升在需求與規格階段決定。刪除分級表與「重新分級」。流程規則寫在本檔、`issue` skill 只寫步驟，因為 DoD 與回溯也被 `review`、`handoff` 引用（DEC-27）。
2. SPEC-11 回溯（REQ-3.6：沒有偏離規劃）：`workflow/issue.md` 寫回溯規則，修改最早受影響的文件，往下更新；已審查內容的修改屬重點對象，依清單停下由人決定。
3. SPEC-12 DoD（REQ-3.7）：`workflow/issue.md` 寫兩組 DoD，自我 review 組為 DEC-18.2 的 14 項，final review 組為「再確認自我 review 組、完成人工接手的待辦、處置全部完成」；議題 README 的 DoD 一節照抄兩組並勾選。
4. SPEC-13 `workflow/review.md`（REQ-2.3、REQ-6.2）：review 段落改為門檻（查檢查表）、追溯、功能正確性、規範（查規範表）、設計品質、文件；功能正確性段引用 `coding/testing.md` 的測試條件清單，不另列（DEC-30）；報告格式與處置規則沿用；涉及重點對象的發現依清單先由人決定。
5. SPEC-14 `workflow/git.md`（REQ-10.2、REQ-10.3）：分支後綴不限定格式（DEC-17）；何時使用 worktree 留在本檔，環境準備改引用 `setup/build.md`；送 MR 與 merge 維持由人執行（DEC-19）。

### 2.6 議題文件規範

1. SPEC-15 `docs/issue.md` 的結構（REQ-4.1、REQ-4.5、REQ-4.7）：feature 為 README、Goal、Spec、Plan，附錄 Discussion、Review，另有 FollowUp；bug 為 README 加一份主文件，章節為問題現象與重現方式、問題原因、測試規劃、修正方式、相容性異動、後續處理（DEC-16.3）。README 範本依 DEC-20.11，交接一節取代 `SESSION.md`。
2. SPEC-16 `docs/issue.md` 的寫法（REQ-4.2～REQ-4.4、REQ-4.8）：主文件自足；SPEC 以「編號＋簡述」引用 REQ；引用附簡述；「需人工確認」標在項目旁，整體聲明依 DEC-26；圖表依內容選用；篇幅不設上限。這些規則寫在 `docs/issue.md`，常駐的文件通則只保留跨文件適用的部分。
3. SPEC-17 附錄索引（REQ-4.6）：`Discussion.md`、`Review.md` 開頭各一張索引（DEC 一行結論；回合、發現數、處置摘要），人只在被標記時讀。
4. SPEC-18 `Plan.md`（REQ-4.1）：取代 `TestPlan.md` 與 `Implementation.md`，分「測試」與「實作」兩節；TEST、STEP 的編號與追溯規則沿用。

### 2.7 規範表、檢查表與測試

1. SPEC-19 規範表 `coding/rules-by-file.md`（REQ-6.1）：一列一種檔案（以路徑或副檔名表示）對應要讀的規範檔章節；新增規範只加一列。
2. SPEC-20 檢查表 `coding/testing.md`（REQ-6.1、REQ-6.3）：一列一種修改範圍，寫必跑檢查與通過條件。初版各列：
   1. C# 程式：`Build.bat Debug`、`Build.bat Release` 成功。
   2. C++ 專案：該專案單獨建置 Debug、Release（x64）成功。
   3. 畫面（`*.Designer.cs`、畫面的 `*.cs`、`*.resx`）：`UICheck.bat` 全部通過；新增畫面或改版面另跑 `runtime`。
   4. 使用者可見文字：所有語系的 XML 同步。
   5. 指引與議題文件：連結有效；新增常駐內容符合載入門檻。
3. SPEC-21 測試規則 `coding/testing.md`（REQ-6.3：怎樣算測過與怎麼寫測試，DEC-28 定案）：
   1. 測過的定義：檢查表中對應的必跑檢查全部通過，且 `Plan.md` 的每個 TEST 都有最終一次的執行結果。
   2. 每條 SPEC 至少有一個 TEST；測試條件涵蓋合理輸入、不合理輸入、邊界、空值、例外與錯誤處理、資源釋放六類，不適用的寫明理由（DEC-30：補上正常路徑與不合理輸入）。
   3. 沒有自動測試時以人工測試表示，寫步驟、預期結果、實際結果。
   4. BUG 重現測試修正前失敗、修正後通過；無法自動化時寫人工步驟與預期結果（由 `process-issue.md` 移入）。
4. SPEC-22 Claude Code 路徑規則（REQ-6.5）：在 Plan 的測試中驗證 `.claude/rules/` 搭配 `paths` 能否在修改對應檔案時載入；可行時每份規則檔只有 `paths` 與一行引用 `coding/` 的規範檔，不可行就不建立，並在 `tools/claude-code.md` 記錄結果（DEC-29：做法經人確認）。

### 2.8 其他規範檔

1. SPEC-23 `coding/general.md` 的專案章節（REQ-1.8、REQ-10.1）：原 `project/coding-general.md` 內容，加上原專案地圖中讀不出的約束（C# 7.3、C++ 專案很少修改）；`reference/` 改為「異動屬相容性異動，須在 SPEC 寫明，並屬重點對象」，取代現行的「不修改、不升級」（DEC-8；DEC-29：經人確認）。
2. SPEC-24 `coding/ui-style.md`（REQ-1.8）：原 UI 風格加上圖示設計（原 `coding-icon-design.md` 成為獨立一節）。
3. SPEC-25 `setup/build.md`（REQ-1.8、REQ-10.3、REQ-10.4、REQ-11）：原 `env-build.md` 全部，加上新工作目錄（clone 或 worktree）的準備；最後一節「部署」只寫「尚未建立」，部署流程於本議題後段討論後補入。
4. SPEC-26 `tools/`（REQ-1.8）：`vs-copilot.md` 寫必要版本（18.12 以上）、Agent 模式、實際只靠常駐檔與 skill 載入；`copilot-cli.md` 寫安裝、登入、與 VS 載入方式的差異；`claude-code.md` 寫 worktree、`.worktreeinclude`、`CLAUDE.local.md` 的載入。每份開頭寫明不使用該工具的成員不需要讀。
5. SPEC-27 `docs/guideline.md`（REQ-9）：原 `copilot-instructions.md` 的維護方式，改寫為新架構：四種模組與引用方向、資料夾分類、常駐門檻、專案章節的寫法、新增規範時只在規範表或檢查表加一列、skill 的寫法（SPEC-5）、指引異動要在議題文件寫明理由。
6. SPEC-28 `Tools/UICheck/README.md`（REQ-1.7）：併入原 `tool-uicheck.md` 的指令與截圖環境；UICheck 腳本註解中指向 `tool-uicheck.md` 的路徑改指 README。

## 3. 相容性異動

輸入（成員與 AI 讀取的檔案、使用的說法）：

1. 指引路徑全部改變：個人設定或進行中的分支引用 `.github/team/`、`.github/project/`、`.github/instructions/` 時失效；處理方式為合併後各自更新，本議題的 MR 說明列出新舊對照（2.2 節）。
2. Skill 名稱：`issue-start` 改為 `issue`，`ai-tools-review` 併入 `review`；以說法觸發不受影響，以名稱呼叫的要改用新名稱。
3. `SESSION.md` 取消：`.gitignore` 移除該行；既有的 `SESSION.md` 內容由成員自行搬到議題 README 的交接一節。
4. 進行中、依舊流程開的議題（S/M/L 分級）：維持舊結構直到結案，不強制轉換（同 DEC-25 的精神）。

輸出：無（不影響產品與產出檔案）。

## 4. REQ 對照

| REQ | SPEC |
| --- | --- |
| REQ-1 規範架構與目錄 | SPEC-1、SPEC-2、SPEC-23～SPEC-28，目錄見 2.1、2.2 |
| REQ-2 Skill 改為流程步驟 | SPEC-5～SPEC-9、SPEC-13 |
| REQ-3 議題流程 | SPEC-6、SPEC-10～SPEC-12 |
| REQ-4 研發文件的結構與寫法 | SPEC-15～SPEC-18 |
| REQ-5 重點對象清單 | SPEC-3 |
| REQ-6 規範表、檢查表與測試規範 | SPEC-2、SPEC-13、SPEC-19～SPEC-22 |
| REQ-7 交接與 session 切換 | SPEC-4、SPEC-9 |
| REQ-8 協作原則 | SPEC-4 |
| REQ-9 規範維護文件 | SPEC-27 |
| REQ-10 個別規則修正 | SPEC-14、SPEC-23、SPEC-25 |
| REQ-11 部署規範的位置 | SPEC-25 |
