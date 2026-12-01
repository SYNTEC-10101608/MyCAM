# 議題規格

本文件供規格審查：只讀本文件即可掌握規範重組後的樣子。每項以粗體主題開頭，行尾的編號供引用；與需求的對照見第 4 節，決策細節在 [Discussion.md](Discussion.md)。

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

引用只往下；同層之間不得形成循環引用（DEC-9.2、DEC-37）。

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
| 安裝、建置、準備工作目錄、部署 | 常駐路由表 | `setup/install.md`、`setup/build.md`、`setup/workspace.md`、`setup/deploy.md` |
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
    install.md                  每台電腦一次的安裝
    build.md                    方案組態、FCLTool、命令列建置
    workspace.md                執行期檔案、新工作目錄
    deploy.md                   預留，尚未建立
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
Tools/GuidelineCheck/           指引的長期檢查：GuidelineCheck.bat、GuidelineCheck.ps1、README.md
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
| `project/env-build.md`、`project/env-worktree.md` | `setup/install.md`、`setup/build.md`、`setup/workspace.md`（DEC-45） |
| `team/env-ai-tools.md` | 拆入 `tools/vs-copilot.md`、`tools/copilot-cli.md`、`tools/claude-code.md` |
| `team/tool-copilot-cli.md`、`team/tool-claude-code.md` | `tools/copilot-cli.md`、`tools/claude-code.md` |
| `project/tool-uicheck.md` | `Tools/UICheck/README.md` |
| `scripts/Invoke-CopilotReview.ps1` | `.claude/skills/review/` |
| `.editorconfig` 註解中的規範路徑 | 改為 `.github/coding/`，格式規則不動（DEC-33） |
| skill `issue-start`、`review`、`ai-tools-review`、`release-note` | `issue`、`review`（合併）、`release-note`，新增 `handoff` |

### 2.3 常駐檔

1. **單一常駐入口**：`.github/copilot-instructions.md` 依序為協作原則、重點對象清單、文件通則、專案簡介（含議題編號格式）、路由表；`CLAUDE.md` 只保留 `@.github/copilot-instructions.md`。`SPEC-1`
2. **路由表**：以「要做的事」列出入口，寫成前置條件（「修改程式碼前，先以 `coding/rules-by-file.md` 查出要讀的規範」），只指到 skill、兩張表、`setup/`、`tools/`、`docs/guideline.md`，不直接列個別 coding 規範檔；不依賴工具的自動載入（DEC-7）。`SPEC-2`
3. **重點對象清單**：內容為 DEC-22.2 的六類；三個時機的用法與煞車後處理（DEC-22.4、DEC-22.5）寫在清單下；協作原則第 2.1 項改為引用清單，`workflow/issue.md`、`workflow/review.md` 也只引用，「先由人決定」只有這一份依據（DEC-21）。協作原則第 2.1 項的「先由人決定」另含審查點通過、送 MR、合併、push（DEC-41）。`SPEC-3`
4. **協作原則**：「回覆人時」改為 DEC-24 的四點；新增 session 切換一項，寫 DEC-23 的主動提議時機與「人可隨時要求」，做法引用 `handoff` skill。`SPEC-4`

### 2.4 Skill

1. **Skill 寫流程步驟**：`SKILL.md` 為 `description` 加依序的步驟；每步寫要做什麼與引用的規範檔章節，不重述條文（DEC-10.2）。每步寫做第幾階段、要讀的規範與停點，不描述階段的內容；階段與規則以 `workflow/` 為準（DEC-44）。`SPEC-5`
2. **`issue`**：涵蓋建立議題到 final review 前的全部階段，每個階段一步，步驟中寫明何時查規範表與檢查表、何時停在審查點。取代 `issue-start`。`SPEC-6`
3. **`review`**：合併原 `review` 與 `ai-tools-review`，第一步依使用者說法分流；自己 review 的步驟寫在 `SKILL.md`，委託的步驟在 `delegate.md`，請求檔範本在 `request-template.md`，`Invoke-CopilotReview.ps1` 同資料夾。觸發說法涵蓋原 `ai-tools-review` 的說法（DEC-10.3）。說法無法判斷時先問人（DEC-41）。`SPEC-7`
4. **`release-note`**：步驟引用 `workflow/git.md`；release note 寫入議題 `README.md`，merge 階段組成 MR 說明（DEC-16.4）。自我 review 寫草稿、final review 後定稿（DEC-41）。`SPEC-8`
5. **`handoff`**：把目前階段、下一步、未決事項寫入議題 `README.md` 交接一節並 commit；push 先詢問。取代 `SESSION.md`（DEC-11）。交接只保留最新狀態，回覆時附新 session 的開場說法（DEC-41）。`SPEC-9`

### 2.5 流程規範

1. **階段、審查點與分工**：`workflow/issue.md` 寫 DEC-15.2 的 13 個階段與 JIRA 狀態對照；三個審查點（規格審查、規劃審查、final review），只有人明確表示「審查通過」才算通過，待討論都已決定不等於通過（DEC-31）；DEC-15.6 的分工；指引提升在需求與規格階段決定。刪除分級表與「重新分級」。流程規則寫在本檔、`issue` skill 只寫步驟，因為 DoD 與回溯也被 `review`、`handoff` 引用（DEC-27）。`SPEC-10`
2. **回溯**：`workflow/issue.md` 寫回溯規則，修改最早受影響的文件，往下更新；已審查內容的修改屬重點對象，依清單停下由人決定。沒有「偏離規劃」（DEC-20.6）。人決定後，受影響的審查點由人再確認（DEC-41）。`SPEC-11`
3. **DoD**：自我 review 與 final review 的完成條件為 `workflow/review.md` 的檢查清單；清單依 review 的六段分組，內容為 DEC-18.2 的 14 項，final review 為「再確認一次、完成人工接手的待辦、處置全部完成」；`workflow/issue.md` 只引用，議題 README 的 DoD 一節照抄清單並勾選（DEC-46）。`SPEC-12`
4. **Review**：`workflow/review.md` 的檢查清單分為門檻（查檢查表）、追溯、功能正確性、規範（查規範表）、設計品質、文件六段，每段列出 DoD 的勾選項目，同一份清單供自我 review 與 final review 使用（DEC-46）；功能正確性段引用 `coding/testing.md` 的測試條件清單，不另列（DEC-30）；報告格式與處置規則沿用；涉及重點對象的發現依清單先由人決定。`SPEC-13`
5. **Git**：`workflow/git.md` 的分支後綴不限定格式（DEC-17）；何時使用 worktree 留在本檔，環境準備改引用 `setup/workspace.md`（DEC-45）；送 MR 與 merge 維持由人執行（DEC-19）。`SPEC-14`

### 2.6 議題文件規範

1. **文件結構**：`docs/issue.md` 規定 feature 與 bug 使用同一組檔案：README、Goal、Spec、Plan，附錄 Discussion、Review，另有 FollowUp；bug 只在 Goal、Spec 改用對應章節（問題現象與重現方式、影響範圍；問題原因、修正後的預期行為），骨架範本附兩種版本（DEC-42，取代 DEC-16.3 的獨立結構）。README 範本依 DEC-20.11，交接一節取代 `SESSION.md`。`SPEC-15`
2. **寫法**：`docs/issue.md` 規定主文件自足；項目以粗體主題開頭，編號放行尾，與上游的對照集中在文末對照表（DEC-32）；引用附簡述；「需人工確認」標在項目旁，整體聲明依 DEC-26；圖表依內容選用；篇幅不設上限。另附 Goal、Spec、Plan 的骨架範本示範此寫法（DEC-34）。寫明 REQ、SPEC、TEST、STEP 的排序依據，審查後新增的項目接在最後、不重排（DEC-38）。常駐的文件通則只保留跨文件適用的部分。主文件開頭一句說明供哪個審查點；SPEC 的排序中程式依呼叫方向（DEC-41）。`SPEC-16`
3. **附錄索引**：`Discussion.md`、`Review.md` 開頭各一張索引（DEC 一行結論；回合、發現數、處置摘要），人只在被標記時讀（DEC-20.5）。`SPEC-17`
4. **`Plan.md`**：取代 `TestPlan.md` 與 `Implementation.md`，分「測試」與「實作」兩節；TEST、STEP 的編號與追溯規則沿用（DEC-20.8）。測試一節先列長期性測試，每項寫加入的規則、規則所在與本議題的執行方式；再列議題限定測試，先靜態後動態、同類依 Spec 順序（DEC-35）。`SPEC-18`

### 2.7 規範表、檢查表與測試

1. **規範表**：`coding/rules-by-file.md` 一列一種檔案（以路徑或副檔名表示），對應要讀的規範檔章節；新增規範只加一列（DEC-13）。`SPEC-19`
2. **檢查表**：`coding/testing.md` 一列一種修改範圍，寫必跑檢查與通過條件。初版各列：`SPEC-20`
   1. C# 程式：`Build.bat Debug`、`Build.bat Release` 成功。
   2. C++ 專案：該專案單獨建置 Debug、Release（x64）成功。
   3. 畫面（`*.Designer.cs`、畫面的 `*.cs`、`*.resx`）：`UICheck.bat` 全部通過；新增畫面或改版面另跑 `runtime`。
   4. 使用者可見文字：所有語系的 XML 同步。
   5. 指引與議題文件：`Tools/GuidelineCheck` 通過（連結有效、引用方向單向）；同一規則只寫一處（抽查；條文在常駐的文件通則，本列只寫檢查與通過條件）。常駐內容不設檢查，取捨依 `docs/guideline.md` 的常駐門檻判斷（DEC-36）。
3. **測試規則**：`coding/testing.md` 寫怎樣算測過與怎麼寫測試（DEC-28、DEC-30）：六類各附一句說明，例外與錯誤處理含多執行緒（DEC-41）。`SPEC-21`
   1. 測過的定義：檢查表中對應的必跑檢查全部通過，且 `Plan.md` 的每個 TEST 都有最終一次的執行結果。
   2. 每條 SPEC 至少有一個 TEST；測試條件涵蓋合理輸入、不合理輸入、邊界、空值、例外與錯誤處理、資源釋放六類，不適用的寫明理由。
   3. 沒有自動測試時以人工測試表示，寫步驟、預期結果、實際結果。
   4. BUG 重現測試修正前失敗、修正後通過；無法自動化時寫人工步驟與預期結果（由 `process-issue.md` 移入）。
4. **Claude Code 路徑規則**：在 Plan 的測試中驗證 `.claude/rules/` 搭配 `paths` 能否在修改對應檔案時載入；結果記錄在 `tools/claude-code.md`（DEC-29：做法經人確認）。實測可行但效果有限，且團隊不是都用 Claude Code，不建立 `.claude/rules/`（DEC-40）。`SPEC-22`
5. **指引檢查工具**：`Tools/GuidelineCheck/` 檢查 `.github/`、`.claude/skills/`、`CLAUDE.md`、`Tools/*/README.md` 與指定議題資料夾的連結與錨點有效，以及引用方向：依常駐、skill、規範、環境與工具四層分類，不得連到上層，同層不得循環引用；行內程式碼中的檔案路徑也算引用，提及常駐檔除外（DEC-39）；輸出 PASS / FAIL 與明細，失敗時 exit code 非 0；`README.md` 寫執行方式、範圍與分層方式。檢查表第 5 列連到 README（DEC-36）。另檢查連結大小寫與實際檔名一致，`.github/` 下不屬於四層的檔案判為失敗（DEC-41）。`SPEC-29`

### 2.8 其他規範檔

1. **`coding/general.md` 的專案章節**：原 `project/coding-general.md` 內容，加上原專案地圖中讀不出的約束（C# 7.3、C++ 專案很少修改）；`reference/` 改為「異動屬相容性異動，須在 SPEC 寫明，並屬重點對象」，取代現行的「不修改、不升級」（DEC-8；DEC-29：經人確認）。`SPEC-23`
2. **`coding/ui-style.md`**：原 UI 風格加上圖示設計（原 `coding-icon-design.md` 成為獨立一節）。`SPEC-24`
3. **`setup/`**：依用途分四份（DEC-45）：`install.md` 為每台電腦一次的安裝；`build.md` 為方案組態、FCLTool、命令列建置；`workspace.md` 為執行期檔案與新工作目錄（clone 或 worktree）的準備；`deploy.md` 只寫「尚未建立」，部署流程列後續處理 TODO-5（DEC-5.9、DEC-50）。`SPEC-25`
4. **`tools/`**：`vs-copilot.md` 寫必要版本（18.12 以上）、Agent 模式、實際只靠常駐檔與 skill 載入；`copilot-cli.md` 寫安裝、登入、與 VS 載入方式的差異；`claude-code.md` 寫 worktree、`.worktreeinclude`、`CLAUDE.local.md` 的載入。每份開頭寫明不使用該工具的成員不需要讀。`SPEC-26`
5. **`docs/guideline.md`**：原 `copilot-instructions.md` 的維護方式，改寫為新架構：四種模組與引用方向（往下、同層不循環，DEC-37；由 `Tools/GuidelineCheck/` 檢查；只有常駐內容可以名稱提及，需要反向引用時把內容搬到被引用的一方或刪除，DEC-39）、資料夾分類、常駐門檻、專案章節的寫法、新增規範時只在規範表或檢查表加一列、skill 的寫法（SPEC-5）、指引異動要在議題文件寫明理由。規範檔開頭只寫適用範圍、不寫讀取時機；新增資料夾時同步 GuidelineCheck 的分層（DEC-41）。`SPEC-27`
6. **`Tools/UICheck/README.md`**：併入原 `tool-uicheck.md` 的指令與截圖環境；UICheck 腳本註解與執行時訊息中指向 `tool-uicheck.md` 的路徑改指 README，只改路徑與章節號（DEC-33）。`SPEC-28`

## 3. 相容性異動

輸入（成員與 AI 讀取的檔案、使用的說法）：

1. **指引路徑全部改變**：個人設定或進行中的分支引用 `.github/team/`、`.github/project/`、`.github/instructions/` 時失效；處理方式為合併後各自更新，本議題的 MR 說明列出新舊對照（2.2 節）。
2. **Skill 名稱**：`issue-start` 改為 `issue`，`ai-tools-review` 併入 `review`；以說法觸發不受影響，以名稱呼叫的要改用新名稱。
3. **`SESSION.md` 取消**：`.gitignore` 移除該行；既有的 `SESSION.md` 內容由成員自行搬到議題 README 的交接一節。
4. **依舊流程進行中的議題**：維持舊結構（S/M/L 分級）直到結案，不強制轉換（同 DEC-25 的精神）。

輸出：無（不影響產品與產出檔案）。

## 4. REQ 對照

| REQ | SPEC |
| --- | --- |
| REQ-1 規範架構與目錄 | SPEC-1、SPEC-2、SPEC-23～SPEC-29，目錄見 2.1、2.2 |
| REQ-2 Skill 改為流程步驟 | SPEC-5～SPEC-9、SPEC-13 |
| REQ-3 議題流程 | SPEC-6、SPEC-10～SPEC-12 |
| REQ-4 研發文件的結構與寫法 | SPEC-15～SPEC-18 |
| REQ-5 重點對象清單 | SPEC-3 |
| REQ-6 規範表、檢查表與測試規範 | SPEC-2、SPEC-13、SPEC-19～SPEC-22、SPEC-29 |
| REQ-7 交接與 session 切換 | SPEC-4、SPEC-9 |
| REQ-8 協作原則 | SPEC-4 |
| REQ-9 規範維護文件 | SPEC-27 |
| REQ-10 個別規則修正 | SPEC-14、SPEC-23、SPEC-25 |
| REQ-11 部署規範的位置 | SPEC-25 |
