# AUTO-23307 規範指引的初版痛點修正

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 分支起點 | `e7e0601f`（0.49.0） |
| 類型 | feature（分級取消，見 DEC-15.7） |
| 狀態 | 自我 review：STEP-1～STEP-14 完成，等人工測試與委託 review |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 規格（SPEC）：目標目錄、檔案去向、各規範檔的決策重點、相容性異動 |
| [Plan.md](Plan.md) | 規劃：測試（TEST）與實作（STEP） |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：自我 review。STEP-1～STEP-15 已提交（STEP-15 為 DEC-39、DEC-40 的回溯）（每個 STEP 標 `(STEP-n)`），新規範已生效；`Plan.md` 1.4 節記錄 TEST-1～TEST-18 的結果，AI 可執行的部分全部通過。
2. 下一步：
   1. 人工測試：TEST-12（VS Copilot 載入）、TEST-13 與 TEST-14 的 VS Copilot 部分，結果寫入 `Plan.md` 1.4 節。
   2. 委託 review（TEST-15.3）：人決定 Copilot CLI 的模型與推理強度後，依 `review` skill 的 `delegate.md` 執行。
   3. 待討論第 1 項（部署流程）與第 2 項（未經共識的規則）決定後，勾完 DoD 自我 review 組，進入 final review。
3. 注意：
   1. 成員個人設定中的舊路徑由各自更新（Spec 3.1），例如使用者全域 `CLAUDE.md`「記憶」一節引用的 `.github/` 分層。
   2. Worktree 資料夾與 Remote Control host 名稱仍為舊分支名 `AUTO-23307_f_AICollabProcess_2nd`（DEC-1）。
   3. 新增或修改的 `.md` 在工作目錄維持 CRLF（`.editorconfig`）；Git Bash 的 `sed -i` 會去掉 CR，修改後要再轉回。

## 待討論

1. 部署流程規範：架構已預留位置（DEC-5.9），於本議題後段補上（Goal REQ-11）。
2. 施工時未經共識加入的規則（屬重點對象清單第 1、5 項，當時應煞車）；逐項由人決定保留或撤回，保留的補 DEC 並寫入 Spec：
   1. `docs/guideline.md` 第 5 節第 1 項：規範檔開頭只寫適用範圍，不寫「何時讀本文件」；已套用，刪除了 `coding/ui-style.md`、`workflow/` 三份、`setup/build.md` 等開頭的讀取時機。
   2. `docs/guideline.md` 第 2 節第 3 項與 GuidelineCheck：`.github/` 下不屬於四層的檔案判為失敗，新增資料夾時要同步分層。
   3. GuidelineCheck：連結的大小寫須與實際檔名一致（GitLab 區分大小寫）。
   4. `docs/issue.md` 第 2.2 節：bug 的主文件命名為 `Bug.md`，以及規格審查、規劃審查各讀哪幾節。
   5. `docs/issue.md` 第 3 節第 1 項：主文件開頭寫一句說明供哪個審查點。
   6. `docs/issue.md` 第 5 節第 3.2 項：SPEC 的排序在 DEC-38 之外加了「程式依呼叫方向」。
   7. `docs/issue.md` 第 6 節第 1 項：交接只保留最新狀態，不寫歷程。
   8. `workflow/issue.md` 第 4 節第 2 項：回溯修改已審查的內容後，受影響的審查點由人再確認（由舊規範的「重做確認點」改寫）。
   9. `workflow/review.md` 第 1 節：功能正確性段刪除原有的「執行緒」，只引用六類測試條件，六類中沒有執行緒。
   10. 常駐協作原則第 2.1 項：先由人決定的項目加了「送 MR」。
   11. `coding/testing.md` 第 3 節：六類測試條件各自的說明文字（DEC-30 只有類別名稱）。
   12. Skill 的細節：`release-note` 第 2 步「自我 review 寫草稿、final review 後定稿」；`review` 第 1.3 步「無法判斷說法時先問人」；`handoff` 第 6 步「回覆時給新 session 的開場說法」。

## DoD

### 自我 review

1. [ ] 檢查表中對應的必跑檢查全部通過，`Plan.md` 的每個 TEST 都有最終一次的結果且通過。
2. [x] 所有 production code 都記錄在 `Plan.md` 的 STEP，且內容相符。
3. [x] 所有測試程式都記錄在 `Plan.md` 的 TEST，且內容相符。
4. [x] 以上可追溯到 `Spec.md`，`Spec.md` 可追溯到 `Goal.md`。
5. [x] 指引、工具、第三方依賴的異動同樣可追溯。
6. [x] 工具有 `README.md` 說明使用方式，且內容正確。
7. [x] 相容性異動都有說明且完整。
8. [x] 後續處理分類明確，沒有本議題範圍內應處理的項目。
9. [x] 需要人工接手的待辦都有明確交代。
10. [x] 修改的檔案依規範表比對規範。
11. [x] 功能正確性：依測試條件的六類檢查；前提是 TEST 已通過。
12. [x] 設計品質：重複、架構、可維護性。
13. [ ] 文件狀態：沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。
14. [x] 提交狀態：修改都已 commit，STEP、REV 可對應到 commit；release note 草稿已寫好。

### final review

1. [ ] 委託或人工 review 再確認一次自我 review 組的項目。
2. [ ] 需要人工接手的待辦都已完成。
3. [ ] Review 的每項發現都已處置完成。

## Release Note

草稿：

1. 修改 開發規範改依主題分資料夾（`coding/`、`docs/`、`workflow/`、`setup/`、`tools/`），只保留一份常駐指引，並新增依修改的檔案查規範的規範表與檢查表。
2. 修改 議題流程改為 13 個階段與規格審查、規劃審查、final review 三個審查點，取消 S/M/L 分級；議題文件改為 feature 與 bug 兩套結構，測試與實作規劃合併為 `Plan.md`。
3. 新增 重點對象清單，統一 AI 需先由人決定的項目。
4. 修改 AI 協作的 skill 改為流程步驟：`issue-start` 改名為 `issue`，`ai-tools-review` 併入 `review`，新增交接用的 `handoff`；交接改寫在議題 `README.md` 並提交，取消 `SESSION.md`。
5. 新增 指引檢查工具 `Tools/GuidelineCheck`，檢查連結有效與引用方向。
6. 修改 UICheck 的使用說明與截圖環境併入 `Tools/UICheck/README.md`。
7. 修改 第三方依賴 `reference/` 的異動改為須在規格寫明的相容性異動，不再禁止修改；分支後綴不限定格式。

MR 說明另附：

1. 指引路徑全部改變，新舊對照見 [Spec.md](Spec.md) 2.2 節；個人設定或進行中的分支引用 `.github/team/`、`.github/project/`、`.github/instructions/` 的，合併後各自更新。
2. Skill 以名稱呼叫的改用新名稱：`issue-start` → `issue`，`ai-tools-review` → `review`（以說法觸發不受影響）。
3. 既有的 `SESSION.md` 內容自行搬到議題 `README.md` 的交接一節；依舊流程進行中的議題維持舊結構到結案。
