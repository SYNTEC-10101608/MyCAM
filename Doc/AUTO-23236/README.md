# AUTO-23236 專案存檔驗證（移植到 master）

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23236_f_SavingFileVerfication_RedoOntoV51` |
| 分支起點 | `aa76d4a4`（master，含 AUTO-24118 Action 互動框架重構） |
| 原實作 | `origin/AUTO-23236_f_SavingFileVerfication`（`e7906e1d`、`196fe4d4`，起點 `ca76390a`，0.50.0 期間） |
| 類型 | feature |
| 狀態 | 階段 4 規格審查 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點（原實作與 master 的差異）、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動、REQ 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [Appendix/OriginalReport.md](Appendix/OriginalReport.md) | 附錄：原實作的研發報告（快照，需求、規格、測試規劃與實作規劃已由王棕賢審核；MR 256） |
| [Appendix/OriginalTest.cs.txt](Appendix/OriginalTest.cs.txt) | 附錄：原報告的自動測試程式（快照，以替身編譯，與現行框架不相容） |

## 交接

1. 目前階段：階段 4 規格審查，`Goal.md`、`Spec.md` 草案完成，尚未審查通過。
2. 下一步：待討論決定、人審查 `Spec.md` 通過後，進入階段 5 測試規劃（`Plan.md`）。
3. 注意：
   1. 原分支與 master 試合併有 8 檔衝突，內容見 `Goal.md` 第 1.2 節。
   2. 環境：worktree 的 `FCLTool.dll`、`PostTool.dll`、`Custom/` 已就緒。

## 待討論

1. **訊息組成與準備 DTO 移到存檔流程的類別**（SPEC-6）
   1. 問題：原報告已審核的實作規劃把訊息組成（`GetSaveErrorMessage`）與準備 DTO 放在 Action；但 Action 現在必須以 `EditorContext` 建構，要有 `Viewer` 等畫面物件，測試工具無法直接建立，驗證不到「準備資料失敗」與各情境的訊息內容。
   2. 建議：移到 `MyCAM/Helper/FileIO/` 的存檔流程類別（議題內部的 `internal` 類別），Action 只負責對話框、進度條與顯示結果；行為不變，14 個情境都能由 `SaveProjectFileCheck` 驗證。
   3. 另一可行選項：維持原規劃留在 Action；工具只驗證檔案層的 12 個情境，準備資料失敗與訊息內容改以人工測試補足。

## DoD

照抄 `workflow/review.md` 第 1 節的檢查清單。

### 1 門檻

1. [ ] 符合怎樣算測過：以 diff 查出的必跑檢查（含建置）與 `Plan.md` 的每個 TEST 都通過。

### 2 追溯

1. [ ] 每個 REQ、SPEC 都有對應的實作（STEP）與測試（TEST）。
2. [ ] 所有 production code 都記錄在 `Plan.md` 的 STEP，且內容相符。
3. [ ] 所有測試程式都記錄在 `Plan.md` 的 TEST，且內容相符。
4. [ ] 以上可追溯到 `Spec.md`，`Spec.md` 可追溯到 `Goal.md`；沒有範圍外的修改。
5. [ ] 指引、工具、第三方依賴的異動同樣可追溯。
6. [ ] 常駐重點對象清單的項目都能追溯到 DEC 與文件。
7. [ ] 修改都已 commit，STEP、REV 可對應到 commit。

### 3 功能正確性

1. [ ] 依測試條件的六類檢查。

### 4 規範

1. [ ] 以 diff 查規範表，修改的檔案符合查出的規範。

### 5 設計品質

1. [ ] 沒有不必要的重複；架構、效率、可維護性合理。

### 6 文件

1. [ ] 工具有 `README.md` 說明使用方式，且內容正確。
2. [ ] 相容性異動都有說明且完整。
3. [ ] 後續處理分類明確，沒有本議題範圍內應處理的項目。
4. [ ] 需要人工接手的待辦都有明確交代。
5. [ ] 沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。
6. [ ] 修改的指引在議題文件寫明異動與理由，並符合常駐文件通則；新增的常駐內容符合常駐門檻。
7. [ ] Release note 草稿已寫好。

### 7 final review

1. [ ] 委託或人工 review 把第 1.1～1.6 節再確認一次。
2. [ ] 第 1.6 節第 4 項交代的人工待辦都已完成。
3. [ ] Review 的每項發現都已處置完成。

## Release Note
