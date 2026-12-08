# 議題規劃

本文件供規劃審查：只讀本文件即可掌握怎麼驗證、怎麼施工；與規格的對照見第 3 節，規格見 [Spec.md](Spec.md)。

## 1. 測試

### 1.1 怎樣算測過

1. 檢查表的必跑檢查全部通過：Debug、Release 建置；UICheck 靜態與 `runtime`（`PathOrderDlg` 改版面）；`EditorActionCheck`；四種語系同步；GuidelineCheck。
2. 每個 TEST 都有最終一次的執行結果（第 1.4 節）。
3. 六類測試條件：

   | 條件 | 本議題的意義 | TEST |
   | --- | --- | --- |
   | 合理輸入 | 原研發報告的範例：拖曳、分區排序、旗標插入、修改圖層與加工 | TEST-6～TEST-14 |
   | 不合理輸入 | 拖到已選取的列或清單外；單選功能多選；排到旗標後選到旗標本身；單選 Action 中按修飾鍵 | TEST-6、TEST-7、TEST-9、TEST-11、TEST-12 |
   | 邊界 | 選取 0、1、2 條與全選；第一列、最後一列；拖到清單頭尾；分區只含相鄰或頭尾路徑 | TEST-6、TEST-8、TEST-9、TEST-11、TEST-12 |
   | 空值 | 沒有路徑時開啟；沒有選取；沒有起點（錨點）；旗標路徑被刪除；機構沒有管軸 | TEST-6、TEST-8、TEST-10、TEST-12、TEST-14 |
   | 例外與錯誤處理 | 排序演算法回傳空結果或缺少選取路徑的結果；拖曳中按 Esc；清單回填不發事件 | TEST-9、TEST-10、TEST-11、TEST-15 |
   | 資源釋放 | 結束後 dialog 與事件已釋放、選取限制與渲染暫停已恢復、拖曳狀態已清除 | TEST-1、TEST-10、TEST-11、TEST-15 |

### 1.2 長期性測試

TEST-1～TEST-5 是現有的必跑檢查；TEST-6～TEST-14 是本議題加入 `Tools/EditorActionCheck` 的案例，議題結束後隨該工具執行。

| TEST | 加入的規則 | 規則所在 | 本議題的執行方式 |
| --- | --- | --- | --- |
| TEST-1 | Editor 與 Action 架構（既有） | `editor-action.md`；`EditorActionCheck` | 全部案例通過，含本議題修改與新增的案例 |
| TEST-2 | UI 風格（既有） | `ui-style.md`；`UICheck` | 靜態與 `runtime` |
| TEST-3 | 建置（既有） | `testing.md` 檢查表 | `Build.bat Debug`、`Build.bat Release` |
| TEST-4 | 多語系同步（既有） | `general.md` 多語系 | 比對四種語系 |
| TEST-5 | 指引與議題文件（既有） | `GuidelineCheck` | `-Issue Doc\AUTO-22189`；抽查修改的規範條文只寫一處 |
| TEST-6 | 清單與路徑樹的選取規則 | `CommonUI` 選取規則；`EditorActionCheck` | 新案例 |
| TEST-7 | 單選時路徑樹的選取不變 | 同上 | 新案例 |
| TEST-8 | 排序順序計算 | `MyCAM` 排序輔助類別；`EditorActionCheck` | 新案例 |
| TEST-9 | 分區自動排序 | `EditorActionCheck` | 新案例，改寫既有排序案例 |
| TEST-10 | 排序清單與共用選取同步 | `editor-action.md` 第 6、7 節；`EditorActionCheck` | 新案例 |
| TEST-11 | 拖曳要求移動 | `EditorActionCheck` | 新案例 |
| TEST-12 | 手動按鈕與旗標 | `EditorActionCheck` | 改寫既有案例 |
| TEST-13 | 排序中修改路徑屬性 | `EditorActionCheck` | 新案例 |
| TEST-14 | 圓管軸向預選 | `EditorActionCheck` | 新案例 |

#### 選取規則 `TEST-6`

1. **方法**：直接呼叫共用選取規則（純函式），以 6 個項目、各種「目前選取 + 起點 + 修飾鍵 + 點選或方向鍵」組合比對結果；另以捲到中段的長路徑樹與長清單按方向鍵。
2. **通過條件**：符合 Spec 第 1.3 節每一列；起點為空時 Shift 視為一般點選並設起點；Ctrl+R 在全選、全不選時分別得到全不選、全選；項目為 0 個時不丟例外；含 Alt 的方向鍵、A、R 不是選取指令，路徑樹與清單的選取不變；沒有目前項目時，路徑樹與清單的方向鍵從可見的第一項開始且不捲動；路徑樹的方向鍵（含 Ctrl、Shift）移到可見範圍外的節點時，該節點變為可見。

#### 單選時路徑樹不變 `TEST-7`

1. **方法**：以共用規則在「不允許多選」下輸入每種修飾鍵；另在單選 Action（如起點）與模擬中，對主樹送出 Ctrl+A、Ctrl+R 與 Ctrl/Shift 方向鍵。
2. **通過條件**：所有修飾鍵都等同一般點選或一般方向鍵，Ctrl+A、Ctrl+R 不改變選取，與修改前相同。

#### 排序順序計算 `TEST-8`

1. **方法**：直接呼叫排序輔助類別。
2. **通過條件**：
   1. 區塊移動：Spec 第 1.4 節範例；拖到第一列之前、最後一列之後；插入位置指向已選路徑時，區塊放在該位置起第一條未選路徑之前（沒有則放最後），如 `1 2 3 4` 選 2、4 插在 2 之前得 `1 2 4 3`。
   2. 分區合併：Spec 第 1.5 節範例；選取相鄰、含第一條、含最後一條、全選。
   3. 上移、下移、置頂、排到旗標後（旗標在選取路徑之前、之後）與原 `PathOrderAction` 結果相同；在頭尾時順序不變。
   4. 選取為空、或含不在清單中的 ID 時，順序不變。

#### 分區自動排序 `TEST-9`

1. **方法**：選取不連續的路徑（含一條不加工路徑），三種排序方式各按一次「排序」；另測選取 0、1、2 條與 Ctrl+A；以替身讓排序結果為空，及讓圓管排序跳過一條缺快取的選取路徑而只含部分選取路徑。圓管方向：測試路徑沿 X 排列，分組角度、間距設為最小值讓每條各成一組，直排以 Z 為管軸按順時針、逆時針，橫排以 X 為管軸按由上往下、由下往上，並記錄 dialog 送給 Action 的排序參數。切換模式：直排改分組角度、切到橫排改分組間距，再來回切換並各按一次「排序」。
2. **通過條件**：
   1. 只有選取的路徑改變位置，集中於原本第一條被選路徑的位置，未選路徑相對順序不變。
   2. 最短路徑的第一條為選取中原順序最前的路徑。
   3. 選取、旗標、圖層與加工狀態不變，排序不結束 Action。
   4. 「排序」在選取少於 2 條時停用；排序結果為空或只含部分選取路徑時順序不變並顯示提示。
   5. 送出的參數符合所選方向（直排：順時針為角度遞減、高度固定由上往下；橫排：由上往下為高度遞減、角度固定遞增）；順時針與逆時針起點相同、其餘路徑順序相反；由上往下依 X 遞減，由下往上為其反序。
   6. 來回切換後兩種模式各自保留輸入的值，送出的參數帶的是該模式的值；只顯示所選模式的分組標籤、輸入框、單位與方向選項，最短路徑只顯示起點說明；兩種模式的分組標籤文字不同（分組角度、分組間距）。

#### 清單與共用選取同步 `TEST-10`

1. **方法**：進入後比對清單列；分別從主樹、畫布、清單改變選取；移動、排序後再比對；計數 dialog 往 Action 的事件；沒有路徑時開啟。
2. **通過條件**：
   1. 清單列數、順序、圖層編號、加工符號、旗標與資料一致。
   2. 三處選取一致；從主樹或畫布改變時，回填清單不發出選取事件。
   3. 移動與排序後清單重建，選取與旗標仍在同一批路徑；Shift 起點跟著路徑：點 P4、Ctrl 點 P2 後拖到 P5 前，Shift 點 P5 選取 P2～P5 的範圍（同一批 ID、不同索引）。
   4. 超過一頁的清單捲到中段後改圖層，第一個可見列不變；被選路徑移到可見的列時也不變。
   5. 沒有路徑時清單為空，所有操作按鈕停用，「完成」可結束。
   6. 進入時已選的多條路徑保留（不再被限制為單選），結束後選取限制與渲染暫停都恢復。

#### 拖曳要求移動 `TEST-11`

1. **方法**：在隱藏桌面建立開啟拖曳排序的 `ThemedDataGridView`，以反射送出滑鼠按下、移動、放開與 Esc；另以 dialog 的移動事件驅動 `PathOrderAction`。
2. **通過條件**：
   1. 拖到列的上半部／下半部，發出的插入位置分別為該列之前／之後。
   2. 目標為已選取的列、拖到清單外、垂直捲軸上、清單內列以外的空白處、按 Esc 後放開：不發出事件，拖曳狀態清除。
   3. 在已選取的列按下後未移動就放開：只選該列，不發出移動事件；按著 Ctrl 或 Shift 按下後移動、放開：只改選取，不拖曳、不發出移動事件。
   4. Action 收到事件後的順序符合 Spec 第 1.4 節範例，選取不變；以滑鼠把選取的第 2、4 列拖到第 1 列的下半部，順序變為 `1 2 4 3`；把設為不加工的第 4 條拖到第 1 列的上半部，順序變為 `4 1 2 3`，不加工仍在同一條路徑（以路徑 ID 驗），清單符號跟著該列。
   5. 開啟選取規則時，Home、End、PageUp、PageDown、Space 單獨按或加上 Ctrl、Shift 都不改變選取與目前列、不發事件，之後方向鍵從原本的列移動（DEC-8）。

#### 手動按鈕與旗標 `TEST-12`

1. **方法**：沿用並改寫既有的上移、下移、置頂、雙擊與 Enter 案例；新增「設為旗標」「排到旗標後」；選第一列、最後一列、無選取、多選、選到旗標本身；旗標設在第 2 條，對已經緊接在旗標後的第 3 條按「排到旗標後」。
2. **通過條件**：符合 Spec 第 1.2 節的按鈕使能表；排到旗標後的結果與旗標移動同既有案例；已在旗標後的路徑排到旗標後時順序不變、不提示、旗標移到該路徑；旗標在拖曳、排序後仍指向同一路徑，清單與主樹都顯示旗標符號；旗標路徑被刪除後「排到旗標後」停用。

#### 排序中修改路徑屬性 `TEST-13`

1. **方法**：選一條與多條（圖層不同）路徑，選擇工藝圖層，按加工、不加工；只改加工狀態不改順序就結束；什麼都不改就結束。另從 `PathOrderAction` 開始，先下移一次，再選兩條路徑，分別按主視窗的工藝圖層、不加工、加工按鈕；以及不選路徑時按這三個按鈕。
2. **通過條件**：
   1. 只有選中路徑的圖層或加工狀態改變，Action 不結束；清單、主樹顏色與畫布同步更新。
   2. 選中路徑圖層不一致時，圖層選擇不顯示值；沒有選取時三個控制項停用。
   3. 只改加工狀態時結束後做一次軸向優化；什麼都沒改時不做。
   4. 主視窗的工藝圖層、加工、不加工按鈕先結束排序：排序 Action 只結束一次，已改的順序保留，只寫入選中路徑；沒有選取時同樣結束排序，顯示「請先選擇路徑」，順序、圖層與加工狀態不變。

#### 圓管軸向預選 `TEST-14`

1. **方法**：把機構資料的管軸設為 X、Y、Z、未設定後分別開啟排序，選圓管直排。
2. **通過條件**：圓管軸向分別預選 X、Y、Z、Z。

### 1.3 議題限定測試

| TEST | 主題 | 時機 | 執行者 |
| --- | --- | --- | --- |
| TEST-15 | 清單與路徑樹的實際操作 | 動態 | 人工 |

現有測試的異動（**需人工確認**：第 1 類，異動現有測試工具）：

1. `DirectActionCases.cs` 路徑排序案例依新規格改寫：最短路徑起點由旗標改為選取中最前的路徑（DEC-2）；「排序」改為需選取 2 條以上，原本未選取就套用的案例改為先全選；進入時多選不再提示。
2. `ArchitectureCases.cs` 禁止 Action 與 dialog 呼叫 `SetSelectedIDs`，只允許 `PathOrderAction`（STEP-8）。

#### 清單與路徑樹的實際操作 `TEST-15`

以原研發報告的測試規劃為基礎，改為本規格的行為；在規格螢幕上以 zh-TW、zh-CN 各操作一次。

1. 表中數字代表初始路徑的身分（名稱），不是清單的順序欄：清單順序欄永遠顯示 `1…n`，須以路徑名稱判讀結果。
2. 每列操作前重設為初始順序 `1 2 3 4 5 6`。

| 操作流程 | 預期結果 |
| --- | --- |
| 按住 3，移到 1 的上半部放開 | 藍線在 1 上方；順序 `3 1 2 4 5 6` |
| 按住 2，移到 4 的下半部放開 | 順序 `1 3 4 2 5 6` |
| Ctrl 選 5、3，放開 Ctrl，拖到 1 下半部 | 順序 `1 3 5 2 4 6` |
| 選 2，Shift 選 4，拖到 6 下半部 | 選取 2、3、4；順序 `1 5 6 2 3 4` |
| Ctrl 選 2、4，放開 Ctrl 後直接點 2 | 只選 2，順序不變；主樹與畫布同步 |
| 拖曳 2、4 到 2 或 4 上 | 禁止游標、沒有插入線；順序不變 |
| 拖 2 到清單外放開 | 禁止游標；順序不變，插入線清除 |
| 拖曳中按 Esc 再放開 | 拖曳取消，順序不變；可繼續選取與拖曳 |
| 超過一頁的清單，拖曳中轉滾輪、拖到下緣 | 清單捲動，插入線跟著更新；可放到最後一列下方，反向亦可 |
| 主樹與清單分別試 Spec 第 1.3 節每一列 | 結果相同，三處選取同步 |
| 開啟起點（單選）後在主樹按 Ctrl、Shift、Ctrl+Shift 點選與方向鍵 | 都只單選，與修改前相同 |
| 模擬頁的主樹同上 | 與修改前相同 |
| 排序中改工藝圖層、加工狀態 | 清單色塊與符號、主樹顏色、畫布顏色立即更新 |
| 目視視窗版面、旗標符號、插入線、圓管示意圖 | 符合 UI 規範，文字未截斷 |

### 1.4 執行結果

| TEST | 結果 | 備註 |
| --- | --- | --- |
| TEST-1 | 通過 | `EditorActionCheck` Debug：225 cases, 0 failed；Release 未跑（`MyCAM\bin\Release` 缺 `FCLTool.dll`） |
| TEST-2 | 通過 | UICheck 靜態 33 designer files 0 problems；`runtime` zh-TW、zh-CN 各 44 screens 0 problems，controls 56 cases 0 problems |
| TEST-3 | 部分 | `Build.bat Debug` 成功；`Build.bat Release` 未跑（同 TEST-1） |
| TEST-4 | 通過 | `PathOrderDlg`、`PathOrderAction` 四語系 ID 序列相同；程式使用的鍵都存在 |
| TEST-5 | 通過 | GuidelineCheck PASS；`SetSelectedIDs` 例外、可拖曳排序清單各只寫一處 |
| TEST-6～TEST-14 | 通過 | 含於 TEST-1：`SelectionRuleCases`、`PathOrderListCases`、`PathOrderActionCases`、`DirectActionCases`；每個新案例都做過違規驗證 |
| TEST-15 | 未執行 | 人工；含各 STEP 留下的目視與實機項目（見 `README.md` 交接） |

## 2. 實作

### 2.1 施工順序

由下往上：先 `CommonUI` 的選取規則與清單能力（可獨立測試），再 `MyCAM` 的順序計算，再 Action 與 dialog，最後規範、語系與測試案例的收尾。每個 STEP 完成後建置並跑 `EditorActionCheck`。

```mermaid
flowchart LR
  S1[STEP-1 選取規則] --> S2[STEP-2 路徑樹改用] --> S3[STEP-3 清單拖曳]
  S4[STEP-4 順序計算] --> S5[STEP-5 Action]
  S3 --> S6[STEP-6 Dialog]
  S5 --> S6 --> S7[STEP-7 Editor 反應] --> S8[STEP-8 規範與語系]
```

### 2.2 實作步驟

#### 共用選取規則 `STEP-1`

1. `CommonUI/Controls` 新增 internal 靜態類別：輸入項目數、目前選取（索引集合）、起點、目前項目、操作（點選 / 上 / 下）、Ctrl、Shift、是否允許多選，輸出新的選取與起點；另提供按鍵的判斷（方向鍵、Ctrl+A、Ctrl+R；含 Alt 的按鍵不是選取指令）。
2. `CommonUI/Properties/AssemblyInfo.cs` 加 `InternalsVisibleTo( "EditorActionCheck" )`，比照 `MyCAM`（AUTO-24118 DEC-47）。
3. `EditorActionCheck` 新增 `SelectionRuleCases.cs`（TEST-6、TEST-7 的規則部分），登錄到 `CheckRunner`、`.csproj` 與 README 第 4 節。

#### 路徑樹改用共用規則 `STEP-2`

1. `MultiSelectTreeView` 的滑鼠與鍵盤選取改呼叫 STEP-1，項目順序為目前的節點走訪順序；公開成員不變。沒有目前節點時方向鍵以 `TopNode` 為點選對象（與 0.51.0 相同）；方向鍵移動後以 `EnsureVisible` 捲到可見。
2. `SelectionRuleCases.cs` 加入單選 Action 與模擬中主樹按鍵的案例（TEST-7）。

#### 清單的多選與拖曳 `STEP-3`

1. `ThemedDataGridView` 新增預設關閉的屬性（多選規則、拖曳排序）與事件（選取改變、要求移動：選取的列與插入位置），以及設定 / 取得選取列、取得 Shift 起點列、設定選取時一併指定起點列、批次回填期間不發事件的方法；目前項目不變的回填不捲動清單；沒有目前項目時方向鍵以第一個可見列為點選對象，與路徑樹一致。
2. 規則沒定義的 Home、End、PageUp、PageDown、Space 不作用（DEC-8）。
3. 拖曳：只有沒按 Ctrl、Shift 的按下才準備拖曳，超過系統拖曳門檻才開始；落點只接受列的儲存格或列標題，依目標列上下半部決定插入位置並繪製插入線（`ThemeColors`）；目標為已選取的列或清單外顯示禁止游標；滾輪與上下緣自動捲動；Esc 取消；失去滑鼠捕捉時清除狀態。
4. `EditorActionCheck` 新增 `PathOrderListCases.cs`，先放清單元件本身的案例（TEST-11 第 1～3、5 項）。

#### 排序順序計算 `STEP-4`

1. `MyCAM/Helper/CAM` 新增 internal 靜態輔助類別：區塊移動、分區合併、上移、下移、置頂、排到旗標後，輸入目前順序並回傳新順序（不可移動時回傳原順序或失敗）。
2. 圓管軸向：由 `MachineData.TubeDir` 轉成 `CylinderAxisType`，沒有機構資料或 `None` 時為 Z。
3. `PathOrderListCases.cs` 加入 TEST-8。

#### PathOrderAction `STEP-5`

1. 移除單選的 `SelectionConstraint`；選取提示改依 Spec 第 1.2 節的使能表，不再在多選時提示。
2. 所有移動改用 STEP-4 計算後以 `SetSortedPathIDList` 寫入；最短路徑起點改為選取中最前的路徑；排序只交選取路徑給 `PathSortHelper`。
3. 接 dialog 的新事件：清單選取改變（`SetSelectedIDs` 轉給共用選取）、要求移動、設為旗標、排到旗標後、工藝圖層、加工狀態。
4. 共用選取改變與 `PathListChanged` 時回填清單列、選取、旗標、圖層與按鈕使能；重建清單前由 dialog 取得起點列轉成路徑 ID，回填選取時轉回新列索引傳入。
5. 路徑屬性只寫入修改的欄位，寫入後發出路徑資料改變事件（比照 `PathTargetActionBase.PathDataChanged`）；`IsOrderChanged` 之外新增「加工狀態有變」，供 Editor 判斷結束時是否優化。
6. 進入時以 STEP-4 的管軸預選圓管軸向。

#### PathOrderDlg `STEP-6`

1. 依 Spec 第 1.2 節重排版面：左側 `ThemedDataGridView`（開啟多選與拖曳，欄位順序、圖層色塊、加工、旗標），右側路徑屬性、手動排序、自動排序三張 `SectionPanel`，下方「完成」；固定座標，Tab 順序以 `FixTabOrder.ps1` 重排。
2. 圖層色塊與文字色取 `PathLayerColor`；加工與旗標以符號顯示。
3. 新增事件與回填方法；回填包在 `BeginFill()` 內；重建清單前記下第一個可見列，重建後還原（列數變少時夾到最後一列）。
4. 刪除「以旗標路徑為起點」標籤，改為說明起點為選取中最前的路徑。
5. 直排、橫排的分組標籤各以自己的控制項名稱為語系鍵，文字分為「分組角度」「分組間距」（`ui-style.md` 第 4 節第 1 項）。

#### Editor 的反應 `STEP-7`

1. `CAMEditor` 在排序 Action 期間訂閱其路徑資料改變事件：更新主樹顏色、重畫這些路徑；主路徑渲染在排序中暫停，重畫這些路徑時暫時解除暫停。
2. 結束時「順序有變或加工狀態有變」才做一次軸向優化。
3. `DirectActionCases.cs` 依第 1.3 節改寫既有案例；`PathOrderActionCases.cs` 加入 TEST-9、TEST-10、TEST-11 第 4 項、TEST-12～TEST-14。

#### 規範與語系 `STEP-8`

1. `editor-action.md` 第 7 節第 1 項加上 dialog 清單使用者選取的例外（DEC-6）；`ui-style.md` 第 4 節表格的 `ThemedDataGridView` 用途改為含可拖曳排序的清單（DEC-5）。`ui-style.md` 第 4 節第 4 項的 `Panel` 用途與第 5 節第 1 項的版面加上「一張高的卡片與一欄卡片左右並排」（DEC-9）。
2. `ArchitectureCases.cs` 的禁止呼叫清單加入 `SetSelectedIDs`，只允許 `PathOrderAction`，讓規範的例外有檢查可依（現況只擋 `ClearSelection`、`SelectPathByID`）。**需人工確認**：第 1 類，異動現有測試工具的規則。
2. `Language/PathOrderDlg_*.xml`、`PathOrderAction_*.xml` 四種語系增刪鍵。
3. 執行 TEST-2～TEST-5，記錄第 1.4 節。

## 3. 對照

| SPEC | TEST | STEP |
| --- | --- | --- |
| SPEC-1 選取規則集中 | TEST-6 | STEP-1 |
| SPEC-2 路徑樹的選取行為 | TEST-6、TEST-7、TEST-15 | STEP-2 |
| SPEC-3 擴充 `ThemedDataGridView` | TEST-10、TEST-11、TEST-15 | STEP-3 |
| SPEC-4 插入線與游標 | TEST-2、TEST-15 | STEP-3 |
| SPEC-5 順序計算集中 | TEST-8、TEST-11 | STEP-4、STEP-5 |
| SPEC-6 分區排序 | TEST-9 | STEP-5 |
| SPEC-7 圓管軸向 | TEST-14 | STEP-4、STEP-5 |
| SPEC-8 解除單選限制 | TEST-10 | STEP-5 |
| SPEC-9 清單選取回寫共用選取 | TEST-1、TEST-10 | STEP-5 |
| SPEC-10 清單重建 | TEST-10、TEST-13 | STEP-5 |
| SPEC-11 旗標 | TEST-12 | STEP-5 |
| SPEC-12 路徑屬性寫入 | TEST-13、TEST-15 | STEP-5、STEP-7 |
| SPEC-13 版面 | TEST-2、TEST-15 | STEP-6 |
| SPEC-14 事件交握 | TEST-1、TEST-9、TEST-12、TEST-13 | STEP-6 |
| SPEC-15 圖層色塊 | TEST-10、TEST-15 | STEP-6 |
| SPEC-16 語系 | TEST-4 | STEP-8 |
| SPEC-17 規範 | TEST-5 | STEP-8 |
