# AUTO-24118 重構 Editor/Action/Dialog 互動框架

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 分支起點 | `3af58216`（RLS_0.50.0） |
| 類型 | feature（重構，可接受規格與架構異動） |
| 狀態 | 規格修訂待再審（階段 5 測試規劃中發現盤點補充，DEC-38～DEC-41） |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：規格審查曾於 2026-12-05 通過；階段 5 測試規劃中發現盤點補充（DEC-38～DEC-41），已修訂 `Goal.md`（REQ-12、REQ-13、第 1.2 節第 14～15 項、第 1.7 節第 6 項、第 1.8 節）與 `Spec.md`（SPEC-15、SPEC-36、SPEC-37 修訂，新增 SPEC-39～SPEC-41），等人再審修訂部分。
2. 下一步：人表示修訂部分「審查通過」後，以 issue skill 從階段 5 接續，撰寫 `Plan.md` 的測試（讀議題文件第 3.3、3.4 節與 `coding/testing.md` 第 3 節），長期性測試以 `EditorActionCheck`（SPEC-39、SPEC-41）為主，非封閉尺寸補償放 `ContourCompensationCheck`；再寫實作規劃（階段 6），到階段 7 規劃審查停下。施工第一步先驗證 `EditorActionCheck` 的可行性（DEC-38）。
3. 注意：
   1. 本議題整體屬於重點對象清單第 3 類（實作架構異動），`Spec.md` 第 2 節開頭統一聲明需人工確認。
   2. **盤點異動必停（DEC-37）**：後續任何階段（規劃、施工、測試、review）發現 `Goal.md` 的現況盤點或 `Spec.md` 依據的現況有誤、有新的補充，都屬本議題重點：停下受影響的工作，在對話提出並寫入待討論，決定後把最終結果記錄到主文件與 `Discussion.md`。
   3. worktree 的 `FCLTool.dll`、`PostTool.dll`、`Custom/` 已就緒。
   4. 本議題先行，AUTO-22189 之後再 rebase 到本議題的成果上（DEC-14 修訂）；路徑排序規格見 `Spec.md` 第 1.6 節。
   5. 這台電腦的 `python` 是 Windows Store 空殼，不能用來改檔；Git Bash 的 `sed -i` 與 heredoc 會產生 LF，改完 `.md` 後執行 `unix2dos` 轉回 CRLF。
   6. 尚未 push；push 前先問人 remote 與分支。

## 待討論

無。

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

### final review

1. [ ] 委託或人工 review 把第 1～6 段再確認一次。
2. [ ] 第 6 段第 4 項交代的人工待辦都已完成。
3. [ ] Review 的每項發現都已處置完成。

## Release Note
