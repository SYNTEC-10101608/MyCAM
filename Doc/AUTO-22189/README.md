# AUTO-22189 [五軸切CAM] 支援分區排序

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 分支起點 | `aa76d4a4`（0.51.0，含 AUTO-24118 Action 架構重構） |
| 類型 | feature |
| 狀態 | 階段 8 程式實作 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動 |
| [Plan.md](Plan.md) | 測試（TEST）、實作（STEP）、SPEC 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |

## 交接

1. 目前階段：規格審查、規劃審查皆於 2026-12-07 由人確認通過；進入階段 8 程式實作。
2. 下一步：從 STEP-1 開始施工，依 `CLAUDE.local.md` 的長時間施工方式進行。
3. 注意：
   1. 原分支 `origin/AUTO-22189_f_PartitionPathSorting`（起點 0.48.0）只作規格參考，不沿用程式；原研發報告的測試規劃在階段 5 依本規格改寫（DEC-1）。
   2. 現況以 AUTO-24118 合併後的 `PathOrderAction`、`PathOrderDlg` 與 `.github/coding/editor-action.md` 為準。

## 待討論

無。

## DoD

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
