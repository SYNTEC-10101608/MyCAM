# AUTO-23307 規範指引的初版痛點修正

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 分支起點 | `e7e0601f`（0.49.0） |
| 類型 | feature（分級取消，見 DEC-15.7） |
| 狀態 | final review：委託 review 第 1 回合已修正，等人確認後跑第 2 回合 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 規格（SPEC）：目標目錄、檔案去向、各規範檔的決策重點、相容性異動 |
| [Plan.md](Plan.md) | 規劃：測試（TEST）與實作（STEP） |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [Review.md](Review.md) | Review 回合與發現（REV） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：final review。STEP-1～STEP-17 已提交（STEP-15 為 DEC-39、DEC-40 的回溯，STEP-16 為委託 review 第 1 回合的修正，STEP-17 為 DEC-44～DEC-46）（每個 STEP 標 `(STEP-n)`），新規範已生效；`Plan.md` 1.4 節記錄 TEST-1～TEST-18 的結果，AI 可執行的部分全部通過。
2. 下一步：
   1. 人工測試：TEST-12（VS Copilot 載入）、TEST-13 與 TEST-14 的 VS Copilot 部分，結果寫入 `Plan.md` 1.4 節。
   2. 委託 review：第 1 回合（gpt-6.2-astra）11 項已全部修正；第 2 回合增量 review 進行中。
   3. 待討論第 1 項（部署流程）決定後，勾完 DoD 自我 review 組，進入 final review。
3. 注意：
   1. 成員個人設定中的舊路徑由各自更新（Spec 3.1），例如使用者全域 `CLAUDE.md`「記憶」一節引用的 `.github/` 分層。
   2. Worktree 資料夾與 Remote Control host 名稱仍為舊分支名 `AUTO-23307_f_AICollabProcess_2nd`（DEC-1）。
   3. 新增或修改的 `.md` 在工作目錄維持 CRLF（`.editorconfig`）；Git Bash 的 `sed -i` 會去掉 CR，修改後要再轉回。

## 待討論

1. 部署流程規範：架構已預留位置（DEC-5.9），於本議題後段補上（Goal REQ-11）。

## DoD

照抄 `workflow/review.md` 第 1 節的檢查清單。

### 1 門檻

1. [ ] 符合怎樣算測過：以 diff 查出的必跑檢查（含建置）與 `Plan.md` 的每個 TEST 都通過。（TEST-12～TEST-14 的 VS Copilot 部分待人工）

### 2 追溯

1. [x] 每個 REQ、SPEC 都有對應的實作（STEP）與測試（TEST）。
2. [x] 所有 production code 都記錄在 `Plan.md` 的 STEP，且內容相符。
3. [x] 所有測試程式都記錄在 `Plan.md` 的 TEST，且內容相符。
4. [x] 以上可追溯到 `Spec.md`，`Spec.md` 可追溯到 `Goal.md`；沒有範圍外的修改。
5. [x] 指引、工具、第三方依賴的異動同樣可追溯。
6. [x] 常駐重點對象清單的項目都能追溯到 DEC 與文件。
7. [x] 修改都已 commit，STEP、REV 可對應到 commit。

### 3 功能正確性

1. [x] 依測試條件的六類檢查。

### 4 規範

1. [x] 以 diff 查規範表，修改的檔案符合查出的規範。

### 5 設計品質

1. [x] 沒有不必要的重複；架構、效率、可維護性合理。

### 6 文件

1. [x] 工具有 `README.md` 說明使用方式，且內容正確。
2. [x] 相容性異動都有說明且完整。
3. [x] 後續處理分類明確，沒有本議題範圍內應處理的項目。
4. [x] 需要人工接手的待辦都有明確交代。
5. [ ] 沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。（待討論第 1 項部署流程未決）
6. [x] 修改的指引在議題文件寫明異動與理由，並符合常駐文件通則；新增的常駐內容符合常駐門檻。
7. [x] Release note 草稿已寫好。

### final review

1. [ ] 委託或人工 review 把第 1～6 段再確認一次。
2. [ ] 第 6 段第 4 項交代的人工待辦都已完成。
3. [ ] Review 的每項發現都已處置完成。

## Release Note

草稿：

1. 修改 開發規範改依主題分資料夾（`coding/`、`docs/`、`workflow/`、`setup/`、`tools/`），只保留一份常駐指引，並新增依修改的檔案查規範的規範表與檢查表。
2. 修改 議題流程改為 13 個階段與規格審查、規劃審查、final review 三個審查點，取消 S/M/L 分級；議題文件的 feature 與 bug 共用 Goal、Spec、Plan，bug 只換 Goal、Spec 的章節，測試與實作規劃合併為 `Plan.md`。
3. 新增 重點對象清單，統一 AI 需先由人決定的項目。
4. 修改 AI 協作的 skill 改為流程步驟：`issue-start` 改名為 `issue`，`ai-tools-review` 併入 `review`，新增交接用的 `handoff`；交接改寫在議題 `README.md` 並提交，取消 `SESSION.md`。
5. 新增 指引檢查工具 `Tools/GuidelineCheck`，檢查連結有效與引用方向。
6. 修改 UICheck 的使用說明與截圖環境併入 `Tools/UICheck/README.md`。
7. 修改 第三方依賴 `reference/` 的異動改為須在規格寫明的相容性異動，不再禁止修改；分支後綴不限定格式。

MR 說明另附：

1. 指引路徑全部改變，新舊對照見 [Spec.md](Spec.md) 2.2 節；個人設定或進行中的分支引用 `.github/team/`、`.github/project/`、`.github/instructions/` 的，合併後各自更新。
2. Skill 以名稱呼叫的改用新名稱：`issue-start` → `issue`，`ai-tools-review` → `review`（以說法觸發不受影響）。
3. 既有的 `SESSION.md` 內容自行搬到議題 `README.md` 的交接一節；依舊流程進行中的議題維持舊結構到結案。
