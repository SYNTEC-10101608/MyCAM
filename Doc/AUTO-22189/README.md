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

1. 目前階段：階段 8 程式實作；STEP-1～STEP-5 已完成並 commit（Debug 建置、UICheck 靜態、四語系鍵一致、`EditorActionCheck` 202 案例全過）。
2. 下一步：STEP-6，依 `CLAUDE.local.md` 的長時間施工方式（每個 STEP 交子 agent 依序施工，主 session 驗證後 commit）。
3. 注意：
   1. 原分支 `origin/AUTO-22189_f_PartitionPathSorting`（起點 0.48.0）只作規格參考，不沿用程式（DEC-1）。
   2. 現況以 AUTO-24118 合併後的 `PathOrderAction`、`PathOrderDlg` 與 `.github/coding/editor-action.md` 為準；`EditorActionCheck` 的建置與執行見其 `README.md`。
   3. 規劃審查已核可的重點對象：`Plan.md` 第 1.3 節現有測試的異動、STEP-8 第 2 項 `ArchitectureCases` 禁止 `SetSelectedIDs`、STEP-1 第 2 項 `CommonUI` 的 `InternalsVisibleTo`、STEP-7 第 1 項排序中暫時解除主路徑渲染暫停；照做，不再煞車。
   4. 環境：`MyCAM\bin\Debug` 已有 `FCLTool.dll`、`PostTool.dll`、`Custom/`；`MyCAM\bin\Release` 尚無 `FCLTool.dll`，跑 Release 建置或 Release 版 `EditorActionCheck` 前要先告訴人，不自行建置 `FCLTool`。這台是終端機（`MYCAM_UICHECK_UNATTENDED=1`），UICheck `runtime` 可直接執行。
   5. 尚未 push；push 前先詢問 remote 與分支。
   6. 新 worktree 的 `MyCAM\bin\Debug\Resource\Language` 原本是空的，已執行 `CopyRef.bat`；修改 `Language/` 後要再執行一次，`EditorActionCheck` 的語系案例才會讀到新內容。
4. 施工中已定、可由人否決的細節（交給人時一次列出）：
   1. STEP-1 `SelectionRule`：
      1. 介面拆成 `Click`、`Move( MoveDirection )`、`SelectAll`、`Reverse`、`GetKeyCommand`，以 `State`（選取索引、起點、目前項目）輸入輸出。
      2. 輸出另含「目前項目」，作為方向鍵的起始項目；現有路徑樹以最後選取的節點當起始項目，Shift+↑ 越過起點後會卡住。
      3. 選取以遞增索引表示，不保留選取先後順序。
      4. 沒有選取時按方向鍵移到第 0 項（現況是可視範圍第一個節點）。
   2. STEP-2 `MultiSelectTreeView`：
      1. 項目順序用全部節點的前序；節點不收合，與可見順序相同。
      2. `SelectedNodes` 維持依選取先後：仍被選的保留原順序，新加入的依顯示順序接在後面。
      3. 每次操作只發一次 `SelectionChanged`；Shift 點選、方向鍵、Ctrl+A 以前會先發一次清空的中間狀態。
      4. Spec 第 1.3 節第 2 項（放開時才改為單選）只用在可拖曳的清單，路徑樹照舊在按下時選取。
      5. 以程式設定選取時，方向鍵的起始項目是最後選取的節點。
      6. 測試以反射呼叫私有的 `ClickNode` 模擬修飾鍵點選；模擬案例以反射呼叫模擬入口，因為測試路徑沒有機構時入口停用。
   3. STEP-3 `ThemedDataGridView`：
      1. 公開成員：`IsSelectionRuleEnabled`、`IsDragReorderEnabled`（預設關閉，拖曳需同時開啟規則）、`SelectedRowsChanged`、`RowMoveRequested`（新增 `RowMoveRequestedEventArgs`：遞增的列索引、依移動前順序「插在第 n 列之前」）、`GetSelectedRowIndexList`、`SetSelectedRowIndexes`、`BeginFill`（回傳 `IDisposable`，可巢狀）。
      2. 開啟規則時自動設定 `MultiSelect`、`FullRowSelect`；列上的左鍵按下不交給 base，所以不發 `MouseDown`、`CellMouseDown`。
      3. 選取只由規則或 `SetSelectedRowIndexes` 改變；base 自行改的選取（焦點、Home/End、PageUp/PageDown、Space、`ClearSelection`）一律還原，這些鍵只移動目前儲存格。
      4. 只有選取真的改變才發 `SelectedRowsChanged`（路徑樹點選唯一被選的節點仍會發）。
      5. `SetSelectedRowIndexes` 設入相同選取時保留 Shift 起點，清單重建後不遺失。
      6. 落點只看列的上下半部；最後一列下方的空白與欄標題為無效落點，要放到最後需拖到最後一列的下半部；放到被拖曳列的下一列仍發事件，由使用端判斷順序不變。
      7. 插入線用 `ThemeColors.ACCENT`、寬 2 像素；上下緣半列高內或超出清單時每 50ms 捲一列。
      8. 留給 STEP-6 確認（STEP-6 處理後刪除本項）：開啟規則後雙擊列仍會發 `CellDoubleClick`（設旗標）；在 dialog 中 Esc 只取消拖曳、不關閉視窗。
   4. STEP-4 `PathOrderHelper`（`MyCAM/Helper/CAM`）：
      1. 方法：`MoveBlock`（插入位置與 `RowMoveRequestedEventArgs.InsertIndex` 同義）、`MergeSorted`（傳入排序後的選取路徑，整組放在其中最前一條的位置）、`MoveUp`、`MoveDown`、`MoveToTop`、`MoveAfterFlag`、`GetCylinderAxis`；回傳 `List<string>`。
      2. 不可移動時回傳與原順序相同的複本，呼叫端比對有變才寫入。
      3. 多選的上移、下移、置頂、排到旗標後：選取路徑依目前順序集中成一組再移動，與拖曳、分區排序一致；按鈕依 Spec 第 1.2 節只在單選時可用，單選結果與原 `PathOrderAction` 逐一比對相同。另一選項是每條各移一格。
      4. 排序結果少了某條選取路徑時，那條留在原位。
      5. `GetCylinderAxis` 回傳 `Editor.Dialog.CylinderAxisType`，讓 `Helper` 新增引用 `Editor.Dialog` 的 internal enum（同專案）；另一選項是移到 `PathOrderAction` 轉換。機構資料為 null、非五軸、`TubeDir` 為 `None` 時為 Z。
   5. STEP-5 `PathOrderAction` 與 `PathOrderDlg` 交握：
      1. 新增公開成員 `PathDataChanged`（`Action<IReadOnlyList<string>>`）、`IsProcessChanged`（與進入時比較，寫回原值不算有變）。
      2. 提示時機：選取改變與進入時都不提示；只在操作被要求而選取不符時提示（沒選取「請選擇路徑」、多選「只能選擇一個路徑」）；`Log_InsufficientPaths` 改為「請選擇 2 條以上的路徑」。
      3. 「設為旗標」「排到旗標後」分別與雙擊、Enter 共用處理；排到旗標後旗標移到被移動的路徑（沿用原行為）；選到旗標本身時 Enter 不動作也不提示。
      4. dialog 與 Action 以列索引交握，Action 以最後一次回填的路徑 ID 清單對應；新增 `PathOrderRow`（列資料，dialog 與 Action 之間使用）。
      5. dialog 事件：`SelectedRowsChanged`、`MoveRowsRequested`、`SetFlagRequested`、`MoveAfterFlagRequested`（原 `InsertRequested` 改名）、`LayerChangeRequested`、`ProcessChangeRequested`；回填：`SetPathRows`、`SetFlagRow`、`SetSelectedRows`、`SetLayer`（`NO_LAYER` 不顯示）、`SetPropertyEnabled`、`SetManualEnabled`、`SetApplyEnabled`、`SetCylinderAxis`。
      6. 「排序」使能改依選取數（原依路徑總數）。
      7. 改寫的既有案例：`an order back where it started is not optimized at the end` 原本未選取時按鈕已停用，案例在什麼都沒做的情況下通過，改為先全選。
      8. 暫行版面（STEP-6 重排）：單欄四張卡片，加工以 ✓／✗、旗標以 🚩 文字暫代；新增語系鍵 `m_pnlPathList`，STEP-6 不用卡片包清單時刪除。
      9. 留給 STEP-6 確認（處理後刪除本項）：清單有焦點時 Enter 是否先被 DataGridView 處理掉。
      10. 留給 STEP-7（處理後刪除本項）：TEST-10 沒有路徑時開啟、TEST-12 旗標路徑被刪除後「排到旗標後」停用的案例；TEST-13 的主樹與畫布顏色、結束時優化。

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
