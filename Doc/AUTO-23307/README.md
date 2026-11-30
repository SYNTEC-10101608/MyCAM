# AUTO-23307 規範指引的初版痛點修正

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 分支起點 | `e7e0601f`（0.49.0） |
| 類型 | feature（分級取消，見 DEC-15.7） |
| 狀態 | 程式實作：規劃審查通過（2026-11-30），從 STEP-1 開始施工 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 規格（SPEC）：目標目錄、檔案去向、各規範檔的決策重點、相容性異動 |
| [Plan.md](Plan.md) | 規劃：測試（TEST）與實作（STEP） |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：程式實作。規格審查、規劃審查都已通過（2026-11-30，人明確表示通過）；`Goal.md`、`Spec.md`（SPEC-1～SPEC-29）、`Plan.md`（TEST-1～TEST-18、STEP-1～STEP-14）定案，決策見 [Discussion.md](Discussion.md) DEC-1～DEC-38。
2. 下一步：依 `Plan.md` 第 2 節從 STEP-1（`Tools/GuidelineCheck/` 與議題 `Check.ps1`，先跑 TEST-18）開始施工，一路做到自我 review（DEC-15.6）；每個 STEP 一個 commit，標題結尾標 `(STEP-n)`，STEP-2 只做 `git mv`。
   1. 施工中遇到重點對象清單（DEC-22）的項目而文件沒有共識時煞車：停下受影響的 STEP，寫入待討論與本節，等人決定。
   2. 規劃已審查的項目照做，不再詢問。
3. 注意：
   1. 現行 `.github/` 指引與 DEC 衝突時以 DEC 為準（例如分級已取消、`SESSION.md` 改為本節）。
   2. 已修改的指引：`team/env-ai-tools.md`（VS 18.12）、`project/env-build.md`（v143）；其餘指引尚未動。
   3. Worktree 資料夾與 Remote Control host 名稱仍為舊分支名 `AUTO-23307_f_AICollabProcess_2nd`（DEC-1）。
   4. 新增或修改的 `.md` 在工作目錄維持 CRLF（`.editorconfig`）。

## 待討論

1. 部署流程規範：架構已預留位置（DEC-5.9），於本議題後段補上（Goal REQ-11）。

## DoD

### 自我 review

1. [ ] 檢查表中對應的必跑檢查全部通過，`Plan.md` 的每個 TEST 都有最終一次的結果且通過。
2. [ ] 所有 production code 都記錄在 `Plan.md` 的 STEP，且內容相符。
3. [ ] 所有測試程式都記錄在 `Plan.md` 的 TEST，且內容相符。
4. [ ] 以上可追溯到 `Spec.md`，`Spec.md` 可追溯到 `Goal.md`。
5. [ ] 指引、工具、第三方依賴的異動同樣可追溯。
6. [ ] 工具有 `README.md` 說明使用方式，且內容正確。
7. [ ] 相容性異動都有說明且完整。
8. [ ] 後續處理分類明確，沒有本議題範圍內應處理的項目。
9. [ ] 需要人工接手的待辦都有明確交代。
10. [ ] 修改的檔案依規範表比對規範。
11. [ ] 功能正確性：依測試條件的六類檢查；前提是 TEST 已通過。
12. [ ] 設計品質：重複、架構、可維護性。
13. [ ] 文件狀態：沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。
14. [ ] 提交狀態：修改都已 commit，STEP、REV 可對應到 commit；release note 草稿已寫好。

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
6. 新增 Claude Code 讀到程式或文件時自動提示對應規範的路徑規則（`.claude/rules/`）。
7. 修改 UICheck 的使用說明與截圖環境併入 `Tools/UICheck/README.md`。
8. 修改 第三方依賴 `reference/` 的異動改為須在規格寫明的相容性異動，不再禁止修改；分支後綴不限定格式。

MR 說明另附：

1. 指引路徑全部改變，新舊對照見 [Spec.md](Spec.md) 2.2 節；個人設定或進行中的分支引用 `.github/team/`、`.github/project/`、`.github/instructions/` 的，合併後各自更新。
2. Skill 以名稱呼叫的改用新名稱：`issue-start` → `issue`，`ai-tools-review` → `review`（以說法觸發不受影響）。
3. 既有的 `SESSION.md` 內容自行搬到議題 `README.md` 的交接一節；依舊流程進行中的議題維持舊結構到結案。
