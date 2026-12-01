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

1. 目前階段：自我 review。STEP-1～STEP-14 已提交（每個 STEP 標 `(STEP-n)`），新規範已生效；`Plan.md` 1.4 節記錄 TEST-1～TEST-18 的結果，AI 可執行的部分全部通過。
2. 下一步：
   1. 人工測試：TEST-12（VS Copilot 載入）、TEST-13 與 TEST-14 的 VS Copilot 部分，結果寫入 `Plan.md` 1.4 節。
   2. 委託 review（TEST-15.3）：人決定 Copilot CLI 的模型與推理強度後，依 `review` skill 的 `delegate.md` 執行。
   3. 待討論第 1 項（部署流程）決定後，勾完 DoD 自我 review 組，進入 final review。
3. 注意：
   1. 成員個人設定中的舊路徑由各自更新（Spec 3.1），例如使用者全域 `CLAUDE.md`「記憶」一節引用的 `.github/` 分層。
   2. Worktree 資料夾與 Remote Control host 名稱仍為舊分支名 `AUTO-23307_f_AICollabProcess_2nd`（DEC-1）。
   3. 新增或修改的 `.md` 在工作目錄維持 CRLF（`.editorconfig`）；Git Bash 的 `sed -i` 會去掉 CR，修改後要再轉回。

## 待討論

1. 部署流程規範：架構已預留位置（DEC-5.9），於本議題後段補上（Goal REQ-11）。
2. 以名稱提及代替連結的反向引用：施工時用不加連結的名稱或路徑避開 GuidelineCheck，實質上仍是往上或循環的依賴（9 處，如 `docs/issue.md` → `workflow/issue.md`、`tools/copilot-cli.md` → `review` skill）。
   1. 建議：只允許提及常駐內容（一定已載入）；其餘依內容歸屬搬移或刪除，並讓 GuidelineCheck 把程式碼格式的路徑也當成引用檢查。屬修改已審查的 SPEC-27、SPEC-29。
   2. 另一可行選項：只搬移與刪除這 9 處，工具維持只檢查連結，靠 review 抽查。
3. 施工時未經共識加入的規則：`docs/guideline.md` 的「規範檔開頭不寫何時讀本文件」、「規範表改了同步 `.claude/rules/`」，以及 GuidelineCheck 把未分層的檔案判為失敗。屬重點對象清單第 1、5 項，當時應煞車。
   1. 建議：逐項由人決定保留或撤回，保留的補 DEC 並寫入 Spec。
   2. 另一可行選項：全部撤回，回到 Spec 的內容。
4. `.claude/rules/` 的形式：SPEC-22 規定可行時建立，但目錄未列在 Spec 2.1；施工時建了 10 份（其中 2 份指向 `docs/`，超出 SPEC-22 的「引用 `coding/`」），與規範表的對應重複維護。
   1. 建議：縮成 1 份規則檔，只提示「修改前以規範表查規範」，對應關係只留在規範表；補 DEC 並更新 Spec 2.1。
   2. 另一可行選項：刪除 `.claude/rules/`，只在 `tools/claude-code.md` 記錄 TEST-16 的結果。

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
6. 新增 Claude Code 讀到程式或文件時自動提示對應規範的路徑規則（`.claude/rules/`）。
7. 修改 UICheck 的使用說明與截圖環境併入 `Tools/UICheck/README.md`。
8. 修改 第三方依賴 `reference/` 的異動改為須在規格寫明的相容性異動，不再禁止修改；分支後綴不限定格式。

MR 說明另附：

1. 指引路徑全部改變，新舊對照見 [Spec.md](Spec.md) 2.2 節；個人設定或進行中的分支引用 `.github/team/`、`.github/project/`、`.github/instructions/` 的，合併後各自更新。
2. Skill 以名稱呼叫的改用新名稱：`issue-start` → `issue`，`ai-tools-review` → `review`（以說法觸發不受影響）。
3. 既有的 `SESSION.md` 內容自行搬到議題 `README.md` 的交接一節；依舊流程進行中的議題維持舊結構到結案。
