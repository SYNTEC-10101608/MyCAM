# AUTO-23236 專案存檔驗證（移植到 master）

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23236_f_SavingFileVerfication_RedoOntoV51` |
| 分支起點 | `aa76d4a4`（master，含 AUTO-24118 Action 互動框架重構） |
| 原實作 | `origin/AUTO-23236_f_SavingFileVerfication`（`e7906e1d`、`196fe4d4`，起點 `ca76390a`，0.50.0 期間） |
| 類型 | feature |
| 狀態 | 階段 11 final review 進行中（委託 review 已完成並處置，待 TEST-4 人工測試） |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點（原實作與 master 的差異）、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動、REQ 對照 |
| [Plan.md](Plan.md) | 測試（TEST）、實作（STEP）、SPEC 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [Review.md](Review.md) | Review 回合與處置（REV） |
| [Appendix/OriginalReport.md](Appendix/OriginalReport.md) | 附錄：原實作的研發報告（快照，需求、規格、測試規劃與實作規劃已由王棕賢審核；MR 256） |
| [Appendix/OriginalTest.cs.txt](Appendix/OriginalTest.cs.txt) | 附錄：原報告的自動測試程式（快照，以替身編譯，與現行框架不相容） |

## 交接

1. 目前階段：階段 11 final review 進行中，只剩 TEST-4。最近的審查點為規劃審查，2026-12-08 由人確認通過。STEP-1～6 已施工，各一個 commit；必跑檢查全部通過（`Build.bat Debug`、`Release`、`EditorActionCheck`、`SaveProjectFileCheck`、4 語系 ID 一致、`GuidelineCheck`），TEST-1～3 通過，結果見 `Plan.md` 第 1.4 節；自我 review 見 `Review.md` 第 1 回合（無必修），DoD 第 2～6 組已勾選，release note 草稿已寫。final review 委託 GitHub Copilot CLI（gpt-6.2-astra、high）為 `Review.md` 第 2 回合，REV-4～11 已依人的決定處置（`829eb260`、`25e060d6`、`b13c0dd9`），修正後必跑檢查重跑通過；人決定不再跑增量回合，DoD 第 7 組第 1、3 項已勾選。
2. 下一步：
   1. 人執行 TEST-4（`Plan.md` 第 1.3 節的 8 個步驟，第 8 步為 REV-4 新增的鎖檔失敗），AI 把結果記入 `Plan.md` 第 1.4 節，通過後勾選 DoD 第 1 組；不通過時依議題流程第 4 節回溯修正。
   2. 人逐項確認第 3 項的細節；TEST-4 通過後勾選 DoD 第 7 組第 2 項。
   3. final review 通過後定稿 release note，依 release-note skill 組 merge log；push 前詢問 remote 與分支。
3. 施工中已定、可由人否決的細節：
   1. `SaveProjectFileHelper.Save` 只把進度回呼的例外轉成 `UnexpectedError`；其他非預期例外（如路徑含非法字元）照原實作向外拋，由 Action 的 `catch` 顯示「儲存檔案時發生錯誤」。
   2. 準備資料的委派回傳 `null` 視為 `PrepareProjectDataFailed`，不附原因（REV-7）。
   3. 回呼例外發生在更新正式檔之後時，`UnexpectedError` 的訊息不列備份檔路徑，與原實作相同。
   4. 檔名過長時訊息仍附「請確認備份檔（-）及暫存檔（-）是否存在」，與 `Spec.md` 第 1 節第 4 項、原實作相同。
   5. 檔名過長的訊息不附例外原因，因為 .NET 的例外訊息未翻譯（REV-7）；其他階段仍附系統原因。
   6. `SaveProjectFileCheck` 以程式內的 zh-TW 預設文字比對訊息全文；修改 Action 的預設文字時要同步修改工具常數（工具 `README.md` 已寫明）。
   7. `EditorActionCheck` 刪除只有舊取消案例使用的 `FileActionLog` 成員（`Count` 的索引多載、`IndexOf`）。
4. 注意：
   1. 原實作在 `origin/AUTO-23236_f_SavingFileVerfication`（`e7906e1d`、`196fe4d4`）；已依 `Plan.md` 移植，未 merge 或 cherry-pick。
   2. TEST-4 為人工測試，交給人執行。
   3. 環境：worktree 的 `FCLTool.dll`、`PostTool.dll`、`Custom/` 已就緒，`bin\Debug\Resource\Language` 已以 `CopyRef.bat` 補齊；Git Bash 改檔後執行 `unix2dos`（`.cs` 加 `-m` 保留 BOM）。
   4. 已 push 到 `origin`（GitHub）同名分支並設定上游；之後 push 前仍先詢問 remote 與分支。

## 待討論

無。

## DoD

照抄 `workflow/review.md` 第 1 節的檢查清單。

### 1 門檻

1. [ ] 符合怎樣算測過：以 diff 查出的必跑檢查（含建置）與 `Plan.md` 的每個 TEST 都通過。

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
5. [x] 沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。
6. [x] 修改的指引在議題文件寫明異動與理由，並符合常駐文件通則；新增的常駐內容符合常駐門檻。
7. [x] Release note 草稿已寫好。

### 7 final review

1. [x] 委託或人工 review 把第 1.1～1.6 節再確認一次。
2. [ ] 第 1.6 節第 4 項交代的人工待辦都已完成。
3. [x] Review 的每項發現都已處置完成。

## Release Note

1. 新增 儲存專案時先寫入暫存檔並檢查 XML 與 SHA-256，確認無誤才更新正式檔，更新後再次檢查；更新前失敗時原檔不變，更新後檢查失敗時舊內容保留在備份檔，並提示備份檔與暫存檔位置。
2. 新增 儲存專案的進度條，顯示準備、寫入、更新各階段。
3. 新增 儲存專案失敗時依失敗階段顯示原因，成功時顯示儲存路徑。
4. 修改 儲存專案對話框按取消時即結束儲存功能。
5. 修改 專案檔名（含副檔名）超過 218 個字元時不儲存並提示檔名過長。
