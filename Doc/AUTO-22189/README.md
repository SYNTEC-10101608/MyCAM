# AUTO-22189 [五軸切CAM] 支援分區排序

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 分支起點 | `aa76d4a4`（0.51.0，含 AUTO-24118 Action 架構重構） |
| 類型 | feature |
| 狀態 | final review 中；Review 第 7 回合待人確認 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動 |
| [Plan.md](Plan.md) | 測試（TEST）、實作（STEP）、SPEC 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [Review.md](Review.md) | Review 回合與發現（REV） |
| [OriginalReport.md](OriginalReport.md) | 原分支研發報告快照（Confluence 上也有原文），供追溯承接的規格 |

## 交接

1. 目前階段：階段 11 final review 中。Review 第 1～6 回合已處置（第 6 回合為自我 review，基準 `aa76d4a4`、受審 `b4a79df2`）。之後 final review 中人決定並已施工：DEC-12（`editor-action.md` 第 7 節第 4 項補排序以 `SetFlagNode` 畫旗標的例外）、DEC-13（排序視窗改用與主視窗側邊欄相同的圖層與加工工具列，移除「路徑屬性」卡片，清單加工欄畫同一組圖示）、DEC-14（圖層欄改小方塊色塊加編號；`CommonUI` 新增 `ClickThroughToolStrip`，主視窗 7 個工具列與排序視窗都改用，`ui-style.md` 第 4 節第 6 項與 UICheck 同步）。最後一次 Debug 與 Release 建置、`EditorActionCheck` 239 案例（Debug）、UICheck 靜態與 `runtime`、GuidelineCheck 全過；TEST-15 人工通過；Release 版 `EditorActionCheck` 人決定略過。第 4 項可否決的細節人已全部確認。DoD 只剩 final review 第 1 項。Review 第 7 回合（自我 review，基準 `b4a79df2`、受審 `9fb0469e`）有 3 項建議（REV-51 超過 120 字元的行、REV-52 加工圖示大小改取工具列 `ImageScalingSize`、REV-53 Spec 第 1.2 節表格用詞），已修正待人確認；修正後 Debug 建置、`EditorActionCheck` 239 案例、UICheck 靜態、GuidelineCheck 全過。
2. 下一步：
   1. 人確認 Review 第 7 回合的 REV-51～53（已修正，待人確認）後移除標示。
   2. 第 7 回合確認後，勾 DoD final review 第 1 項；以 `release-note` skill 定稿 release note，並組 merge log（MR 描述）列在對話中供人送 MR。
   3. push 前先詢問。
3. 注意：
   1. 原分支 `origin/AUTO-22189_f_PartitionPathSorting`（起點 0.48.0）只作規格參考，不沿用程式（DEC-1）。
   2. 現況以 AUTO-24118 合併後的 `PathOrderAction`、`PathOrderDlg` 與 `.github/coding/editor-action.md` 為準；`EditorActionCheck` 的建置與執行見其 `README.md`。
   3. 規劃審查已核可的重點對象：`Plan.md` 第 1.3 節現有測試的異動、STEP-8 第 3 項 `ArchitectureCases` 禁止 `SetSelectedIDs`、STEP-1 第 2 項 `CommonUI` 的 `InternalsVisibleTo`、STEP-7 第 1 項排序中暫時解除主路徑渲染暫停；照做，不再煞車。
   4. 環境：`MyCAM\bin\Debug` 已有 `FCLTool.dll`、`PostTool.dll`、`Custom/`；`MyCAM\bin\Release` 沒有 `FCLTool.dll`、`PostTool.dll`，`Build.bat Release` 可建過，Release 版 `EditorActionCheck` 人決定略過；不自行建置 `FCLTool`。這台是終端機（`MYCAM_UICHECK_UNATTENDED=1`），UICheck `runtime` 可直接執行。
   5. 已 push 到 `origin`（GitHub）同名分支至 `4fd66f22`；之後的 commit 尚未 push，push 前仍先詢問。
   6. 新 worktree 的 `MyCAM\bin\Debug\Resource\Language` 原本是空的，已執行 `CopyRef.bat`；修改 `Language/` 後要再執行一次，`EditorActionCheck` 的語系案例才會讀到新內容。
   7. 驗證方式：每次修改後跑 `Build.bat Debug`、`CopyRef.bat`、建置並執行 `EditorActionCheck`；動到畫面加跑 UICheck，動到文件加跑 GuidelineCheck。新案例都先以故意違規確認會失敗。
   8. 委託 review 用 `.claude/skills/review/Invoke-CopilotReview.ps1`；工作目錄根的 `REVIEW-REQUEST.md` 是第 5 回合的請求檔（`.gitignore` 排除），再委託時覆寫即可。
4. 施工中已定、可由人否決的細節（人已於 final review 全部確認）：
   1. STEP-1 `SelectionRule`：
      1. 介面拆成 `Click`、`Move( MoveDirection )`、`SelectAll`、`Reverse`、`GetKeyCommand`，以 `State`（選取索引、起點、目前項目）輸入輸出。
      2. 輸出另含「目前項目」，作為方向鍵的起始項目；現有路徑樹以最後選取的節點當起始項目，Shift+↑ 越過起點後會卡住。
      3. 選取以遞增索引表示，不保留選取先後順序。
      4. 沒有目前項目時，按方向鍵從可見的第一項開始（路徑樹為 `TopNode`，清單為第一個可見列），由控制項以「點選該項」交給 `SelectionRule` 計算，與 0.51.0 相同（REV-7）；清單一併改是為了與路徑樹同一規格，原 review 只指路徑樹。含 Alt 的按鍵不是選取指令，交回控制項預設處理（REV-12）；0.51.0 的路徑樹原本也會攔 Alt+方向鍵，這點與 0.51.0 不同，人已確認維持。
   2. STEP-2 `MultiSelectTreeView`：
      1. 項目順序用全部節點的前序；節點不收合，與可見順序相同。
      2. `SelectedNodes` 維持依選取先後：仍被選的保留原順序，新加入的依顯示順序接在後面。
      3. 每次操作只發一次 `SelectionChanged`；Shift 點選、方向鍵、Ctrl+A 以前會先發一次清空的中間狀態。
      4. Spec 第 1.3 節第 2 項（放開時才改為單選）只用在可拖曳的清單，路徑樹照舊在按下時選取。
      5. 以程式設定選取時，方向鍵的起始項目是最後選取的節點。
      6. 測試以反射呼叫私有的 `ClickNode` 模擬修飾鍵點選；模擬案例以反射呼叫模擬入口，因為測試路徑沒有機構時入口停用。
      7. 方向鍵移動後對目前節點 `EnsureVisible`，跨頁時捲到可見（REV-7）；它會展開父節點，但路徑樹都會先 `ExpandAll` 且禁止收合，所以不會有展開的效果。
   3. STEP-3 `ThemedDataGridView`：
      1. 公開成員：`IsSelectionRuleEnabled`、`IsDragReorderEnabled`（預設關閉，拖曳需同時開啟規則）、`SelectedRowsChanged`、`RowMoveRequested`（新增 `RowMoveRequestedEventArgs`：遞增的列索引、依移動前順序「插在第 n 列之前」）、`GetSelectedRowIndexList`、`SetSelectedRowIndexes`（另有指定 Shift 起點列的多載）、`GetAnchorRowIndex`、`BeginFill`（回傳 `IDisposable`，可巢狀）。
      2. 開啟規則時自動設定 `MultiSelect`、`FullRowSelect`；列上的左鍵按下不交給 base，所以不發 `MouseDown`、`CellMouseDown`。
      3. 選取只由規則或 `SetSelectedRowIndexes` 改變；base 自行改的選取（焦點、新增列、`ClearSelection`）一律還原；Home、End、PageUp、PageDown、Space 依 DEC-8 不作用。
      4. 只有選取真的改變才發 `SelectedRowsChanged`（路徑樹點選唯一被選的節點仍會發）。
      5. `SetSelectedRowIndexes` 設入相同選取時保留 Shift 起點；指定的起點列只要在清單範圍內就採用，不在選取中也一樣（REV-4、REV-19）。選取索引或起點改變時，目前項目重設到起點；兩者都沒變時保留目前項目，例如只改圖層後方向鍵仍從原本延伸到的列繼續（REV-33）。回填的捲動依序判斷兩條（REV-35）：(1) 選取的列（索引集合）改變，且選中列都不完整可見時，捲到可顯示（列 `Visible`）的選中列中最靠近目前項目者（同距離取索引小者），多選時整組不一定都進入畫面；選中列全部不可顯示時改判 (2)（REV-44）。是否改變以回填前完整的選取集合比較，清單縮短後已不存在的舊選取列也算改變（REV-43）；`SelectedRowsChanged` 仍只在目前列數內的選取改變時發出。(2) 否則目前項目移動且不完整可見時，捲到目前項目（REV-21）。選取與目前項目都不變的回填不捲動（REV-16）。凍結列本來就可見，不捲動；捲動只以可見的可捲動列計算，隱藏列不佔畫面（REV-29、REV-36）；仍假設列等高。
      6. 落點只接受列的儲存格或列標題，依上下半部決定插在前或後；捲軸、欄右側與最後一列下方的空白、欄標題為無效落點，要放到最後需拖到最後一列的下半部；插入位置可以是被拖曳的列（例如拖到前一列的下半部），由使用端放在其後第一條未選列之前（REV-1）。只有沒按 Ctrl、Shift 的按下才準備拖曳；跨過拖曳門檻時再檢查一次，按著 Ctrl 或 Shift 就取消這次按下，不拖曳，放開也不改選取（REV-5、REV-20）；測試以反射呼叫私有的 `MovePress` 帶入修飾鍵。
      7. 插入線用 `ThemeColors.ACCENT`、寬 2 像素；上下緣半列高內或超出清單時每 50ms 捲一列。
   4. STEP-4 `PathOrderHelper`（`MyCAM/Helper/CAM`）：
      1. 方法：`MoveBlock`（插入位置與 `RowMoveRequestedEventArgs.InsertIndex` 同義）、`MergeSorted`（傳入排序後的選取路徑，整組放在其中最前一條的位置）、`MoveUp`、`MoveDown`、`MoveToTop`、`MoveAfterFlag`、`GetCylinderAxis`；回傳 `List<string>`。
      2. 不可移動時回傳與原順序相同的複本，呼叫端比對有變才寫入。
      3. 多選的上移、下移、置頂、排到旗標後：選取路徑依目前順序集中成一組再移動，與拖曳、分區排序一致；按鈕依 Spec 第 1.2 節只在單選時可用，單選結果與原 `PathOrderAction` 逐一比對相同。另一選項是每條各移一格。
      4. 排序結果不是恰好的本次選取路徑（數量、重複或 ID 集合不符，例如圓管排序跳過缺快取的路徑）時，由 `PathOrderAction` 在寫入前擋下，不改順序並以 `Log_SortFailed` 提示，與空結果相同（REV-2）；`MergeSorted` 簽章不變，註解註明由呼叫端確認排序結果完整。
      5. `GetCylinderAxis` 回傳 `Editor.Dialog.CylinderAxisType`，讓 `Helper` 新增引用 `Editor.Dialog` 的 internal enum（同專案）；另一選項是移到 `PathOrderAction` 轉換。機構資料為 null、非五軸、`TubeDir` 為 `None` 時為 Z。
   5. STEP-5 `PathOrderAction` 與 `PathOrderDlg` 交握：
      1. 新增公開成員 `PathDataChanged`（`Action<IReadOnlyList<string>>`）、`IsProcessChanged`（與進入時比較，寫回原值不算有變）。
      2. 提示時機：選取改變與進入時都不提示；只在操作被要求而選取不符時提示（沒選取「請選擇路徑」、多選「只能選擇一個路徑」）；`Log_InsufficientPaths` 改為「請選擇 2 條以上的路徑」。
      3. 「設為旗標」「排到旗標後」分別與雙擊、Enter 共用處理；排到旗標後旗標移到被移動的路徑（沿用原行為）；選到旗標本身時 Enter 不動作也不提示。
      4. dialog 與 Action 以列索引交握，Action 以最後一次回填的路徑 ID 清單對應；新增 `PathOrderRow`（列資料，dialog 與 Action 之間使用）。
         1. 重建清單前 Action 呼叫 dialog 的 `GetAnchorRow` 取起點列轉成路徑 ID，回填時轉回新列索引；主樹或畫布改選取時不指定起點（REV-4）。這是 Action 向 dialog 讀值，`editor-action.md` 第 5 節只寫「Action → dialog 只呼叫方法」，判斷不衝突；另一做法是 `SelectedRowsChanged` 帶起點列，但起點改了而選取沒改時不發事件會漏掉。
         2. 拖曳重排後目前項目跟著起點，Shift+↓ 延伸後再重排，下一次 Shift+↓ 從起點重新延伸。
      5. dialog 事件：`SelectedRowsChanged`、`MoveRowsRequested`、`SetFlagRequested`、`MoveAfterFlagRequested`（原 `InsertRequested` 改名）、`LayerChangeRequested`、`ProcessChangeRequested`；回填：`SetPathRows`、`SetFlagRow`、`SetSelectedRows`、`SetPropertyEnabled`、`SetManualEnabled`、`SetApplyEnabled`、`SetCylinderAxis`。
      6. 「排序」使能改依選取數（原依路徑總數）。
      7. 改寫的既有案例：`an order back where it started is not optimized at the end` 原本未選取時按鈕已停用，案例在什麼都沒做的情況下通過，改為先全選。
      8. REV-13 只對本議題 diff 中新增或改寫的宣告補 `private`，同檔未改動的舊常數、欄位、方法維持原樣，同一區塊會混用；另一做法是兩檔（`PathOrderAction`、`PathOrderDlg`）全部補齊，稍超出範圍。
      9. `EditorActionCheck` 在程序內固定 zh-TW（`CheckRunner` 於 `MyApp.Initialize()` 後以反射設定 `CurrentUILanguage`，不寫設定檔，結束還原），雙語系案例在案例內切 zh-CN 後還原（REV-30 延伸，DEC-11 人已同意）。
   6. STEP-6 `PathOrderDlg` 版面：
      1. 視窗 624×738：左「路徑清單」卡片（保留語系鍵 `m_pnlPathList`）內放清單與直式工具列 `m_tsLayer`（DEC-13），右側無外觀 `Panel m_pnlOperation` 包手動排序、自動排序兩張卡片（DEC-9：已寫進 `ui-style.md` 第 4、5 節）。
      2. 加工欄畫工具列按鈕的同一組圖示（儲存格值為語系文字「加工」「不加工」，圖示依儲存格 `Tag`）；旗標 `🚩` 為文字符號；旗標字色用預設，未比照主樹用紅色。
      3. `SetPathRows` 重建後還原第一個可見列，列數變少時夾到最後一列；目前項目改變（如置頂、上移）時仍捲到該列使其可見，重建後第一列已是目前儲存格時也一樣（REV-16、REV-21）。
      4. 圖層欄在一般底色上畫 12 像素的小方塊色塊、間隔 4 像素後接編號，整組置中，選中列照常反白（DEC-14）；各欄內容與標題置中（程式設定 `Alignment`，避免 Designer 區域變數）。
      5. 手動排序按鈕依 Spec 排為「置頂、上移、下移」；「套用」改為「排序」（控制項名稱仍為 `m_btnApply`）；`m_lblStartPath` 改為「以選取中順序最前的路徑為起點」。
      6. 已自動驗證：開啟選取規則後雙擊仍能設旗標；拖曳中 Esc 只取消拖曳；清單有焦點時 Enter 觸發「排到旗標後」。
      7. 直排、橫排的分組標籤以控制項名稱 `m_lblRotationBandwidth`、`m_lblExtrusionBandwidth` 為語系鍵，文字為「分組角度」「分組間距」，移除 `m_lblBandwidth`（REV-17）；同名鍵語意改變（`m_lblStartPath`、`m_btnApply`、`Log_InsufficientPaths` 等）列於 Spec 第 3 節，客製語系檔須更新（REV-15）。
      8. Spec 第 3 節「客製語系檔須更新的鍵」也列了 `m_lblInsertGuide`（語意沒變，只是用詞對齊新按鈕名稱）；可刪。
      9. DEC-13 的實作：`PathLayerColor.ApplySwatchColors` 供主視窗與排序視窗共用色塊上色；`DialogBase.OnLoad` 比照主視窗替對話框內的工具列設字型（`MainWindowBase.ApplyToolStripFont` 改為 internal 共用）；排序視窗移除「顯示選中路徑一致的圖層」（`SetLayer`、`NO_LAYER`），因工具列與側邊欄一樣不顯示目前圖層；語系鍵移除 `m_pnlProperty`、`m_lblLayer`，`m_btnProcess`、`m_btnNoProcess` 改為 `m_tsbProcess`、`m_tsbNoProcess`，新增工具提示用的 `Layer`（比照主視窗）；這些鍵都是本議題新增，不影響 0.51.0 的客製語系檔。
      10. DEC-14 的實作：`ClickThroughToolStrip` 只在 `ToolStrip` 回覆 `MA_ACTIVATEANDEAT` 時改為 `MA_ACTIVATE`，其他行為不變；主視窗 7 個工具列（`m_tsCAMFunction`、`m_tsMachiningFunction`、`m_tsSimuFunc`、`m_tsFileFunction`、`m_tsCADFunction`、`m_tsLayer`、`m_tsViewerToolBar`）都改用，選單 `MenuStrip` 不換；自動測試以 `GetMessagePos` 擺放滑鼠位置，因為隱藏桌面上 `Cursor.Position` 與工具列讀的位置不同。
   7. STEP-7 `CAMEditor`：
      1. 排序的路徑資料改變另寫 `OnPathOrderDataChanged`（暫時解除主路徑渲染暫停重畫、更新樹顏色、更新入口使能），不共用 `OnPathDataChanged`。
      2. 結束時對全部路徑重設樹顏色（0.51 已有的問題，稍超出議題範圍，改動一行）；排序中移走旗標時，由 `PathOrderAction` 以 `PathDataChanged` 只傳原旗標路徑，由 Editor 重設其顏色（DEC-10）。樹重建後的舊節點與結束時不傳，所以結束時的全路徑重設仍需保留；事件名稱「資料改變」比此情境寬，已在註解寫明。
      3. 只改圖層結束時不做軸向優化（Spec 第 1.1 節「順序或加工狀態有變」）。
      4. 主路徑原始線在測試路徑上不顯示、隱藏桌面 3D 空白，畫面上的重畫與顏色留給 TEST-15 目視。
   8. STEP-8 規範：
      1. `editor-action.md` 第 7 節第 1 項把 `SetSelectedIDs` 加入「不呼叫」清單，並寫唯一例外（dialog 清單的使用者選取，`PathOrderAction`）；第 4 項補上排序以 `SetFlagNode` 畫旗標的例外（DEC-12，人已決定）。
      2. `ui-style.md` 第 4 節表格「唯讀清單與欄」改為「清單與欄（唯讀，或可拖曳排序）」。
      3. `ArchitectureCases` 以型別名稱 `PathOrderAction` 放行（含其 lambda 與巢狀型別）；違規驗證以 `SewPartAction` 呼叫 `SetSelectedIDs`，案例失敗。

## 待討論

無。

## DoD

### 1 門檻

1. [x] 符合怎樣算測過：以 diff 查出的必跑檢查（含建置）與 `Plan.md` 的每個 TEST 都通過。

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

### final review

1. [ ] 委託或人工 review 把第 1～6 段再確認一次。
2. [x] 第 6 段第 4 項交代的人工待辦都已完成。
3. [x] Review 的每項發現都已處置完成。

## Release Note

1. 新增 路徑排序支援分區排序：自動排序只排序選取的路徑，結果集中放在原本第一條選取路徑的位置，其他路徑順序不變；最短路徑以選取中順序最前的路徑為起點。
2. 新增 路徑排序視窗的路徑清單，顯示順序、工藝圖層、加工狀態與旗標，選取與路徑樹、畫面同步；可多選後拖曳整批移動。
3. 新增 路徑排序視窗旁有與主視窗側邊欄相同的圖層與加工工具列，可直接修改選取路徑的工藝圖層與加工/不加工，不需結束排序。
4. 新增 路徑排序的「設為旗標」「排到旗標後」按鈕，與雙擊、Enter 相同。
5. 修改 視窗不在前景時，主視窗與路徑排序視窗的工具列按鈕點一下就生效，不必先點一下視窗。
6. 修改 路徑樹與排序清單採用相同的點選與方向鍵選取規則，路徑樹新增 Ctrl+Shift 範圍加選。
7. 修改 圓管排序的軸向預設為機構設定的管軸，沒有設定時為 Z；直排、橫排分別顯示「分組角度」「分組間距」。
8. 修改 路徑排序的「套用」改為「排序」，需選取 2 條以上路徑；排序期間可多選路徑。

MR 說明另附：

1. 客製語系檔有語意改變或新增的鍵，須依 [Spec.md](Spec.md#3-相容性異動) 第 3 節更新。
