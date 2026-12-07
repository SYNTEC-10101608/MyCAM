# 議題規劃

本文件供規劃審查：只讀本文件即可掌握怎麼驗證、怎麼施工；與規格的對照見第 3 節，規格見 [Spec.md](Spec.md)。

本議題整體屬於常駐重點對象清單第 3 類（實作架構異動），所有 TEST、STEP 均**需人工確認**；新增測試工具與異動現有測試工具另屬第 1 類，已於規格審查確認（SPEC-39、SPEC-41）。

## 1. 測試

### 1.1 怎樣算測過

1. **檢查表**：以 diff 查出的必跑檢查全部通過：C# 程式（`Build.bat Debug`、`Build.bat Release`）、畫面（UICheck 靜態與 `runtime`，本議題新增 `PathOrderDlg` 並改動多個 dialog 版面）、使用者可見文字（四種語系同步）、指引與議題文件（`GuidelineCheck -Issue Doc\AUTO-24118`），以及本議題加入的 `MyCAM/Editor/**` 一列（`EditorActionCheck`，SPEC-41）。
2. **TEST**：本節每個 TEST 都有最終一次的執行結果（第 1.4 節）。
3. **六類測試條件的對應**：

   | 條件 | 本議題的意義 | TEST |
   | --- | --- | --- |
   | 合理輸入 | 從入口進入各 Action、編輯參數、關閉、插斷；選中合理路徑 | TEST-2～TEST-10 |
   | 不合理輸入 | 選中不合理路徑（非封閉、標準圖元、飛切、已設孔姿態）時的入口與封鎖；單選功能選多條；有 dialog 時按 Esc；補償參數讓幾何失效 | TEST-5、TEST-2、TEST-11 |
   | 邊界 | 選取 0、1、2 條；排序的最前、最後與路徑少於 2 條；軸向轉換累積為單位矩陣；兩種模式剛好選一條時切換單選 | TEST-3、TEST-5、TEST-6、TEST-9 |
   | 空值 | 沒有選取進入、Action 中選取變空再選回；沒有零件時的 CAD 入口；沒有 dialog 的 Action 再按入口 | TEST-2、TEST-5、TEST-6 |
   | 例外與錯誤處理 | `End` 重複呼叫只執行一次；結束途中再插斷；補償失敗整批拒絕並寫 log；數值框防抖計時器在回填範圍結束後才觸發（UI 執行緒的延遲事件）；非同步轉出 NC 先結束目前 Action | TEST-2、TEST-8、TEST-10、TEST-11 |
   | 資源釋放 | Action 結束後 dialog 已釋放、事件已解除（dialog、選取改變、畫布輸入）、選取限制已還原、路徑點選取元件已銷毀、tree 與共用選取已恢復、排序暫停的顯示已恢復；轉出 NC 結束後進度條已關閉、主視窗已恢復 | TEST-2、TEST-6、TEST-7、TEST-9、TEST-10 |

### 1.2 長期性測試

議題結束後，修改 `MyCAM/Editor/**` 時都要執行，等於為專案加入的規則。TEST-1～TEST-11 是新工具 `Tools/EditorActionCheck` 的案例群組（SPEC-39，DEC-38）：在隱藏桌面建立主視窗，以程式放入測試資料，驅動入口、選取與 dialog 事件，檢查目前 Action、dialog、tree、選取、入口使能與資料；dialog 的使用者操作以發出 dialog 事件或設定控制項模擬，不經真實滑鼠。

測試資料（各案例共用）：一個零件；路徑五類各至少兩條：封閉輪廓、非封閉輪廓、標準圖元、飛切群組、已設孔姿態的封閉輪廓。

| TEST | 加入的規則 | 規則所在 | 本議題的執行方式 |
| --- | --- | --- | --- |
| TEST-1 | Action 依操作對象歸屬基底；選取元件不是 Action；建構子與 dialog owner；Editor 型別不公開 | `coding/editor-action.md`；`EditorActionCheck` | 自動 |
| TEST-2 | 結束方式與插斷 | 同上 | 自動 |
| TEST-3 | 有無明確結束點決定資料生效 | 同上 | 自動 |
| TEST-4 | 多選寫入的四種類別 | 同上 | 自動 |
| TEST-5 | 入口使能與對象條件單一來源 | 同上 | 自動 |
| TEST-6 | 選取只由 tree 與畫布改變；路徑清單異動只由 `DataManager` 以單一事件回報淨變化，Editor 依事件調整選取 | 同上 | 自動 |
| TEST-7 | tree 禁用與共用選取的啟停 | 同上 | 自動 |
| TEST-8 | dialog 程式回填不發事件 | 同上 | 自動 |
| TEST-9 | 路徑排序的操作規格 | `EditorActionCheck` | 自動 |
| TEST-10 | Editor 與主視窗只以狀態事件交握 | `coding/editor-action.md`；`EditorActionCheck` | 自動 |
| TEST-11 | 補償失效時整批拒絕並寫 log（自 `ContourCompensationCheck` 移入） | `EditorActionCheck` | 自動 |
| TEST-12 | 非封閉尺寸補償的演算法 | `ContourCompensationCheck` | 自動 |
| TEST-13 | UICheck 把 `ActionDialogBase` 的子類視為 dialog | `Tools/UICheck/`（`CheckStatic.ps1`、`LayoutRunner.cs`） | 自動 |

#### 架構規則 `TEST-1`

1. **方法**：以反射列出 `MyCAM.exe` 中實作 `IEditorAction` 的類別、選取元件與命名空間為 `MyCAM.Editor` 或其子命名空間的型別。
2. **通過條件**：
   1. 每個 Action 的基底符合 Spec 第 2.2 節第 7 項的歸屬表，沒有例外（含讀檔、存檔、DXF 匯入、環形件的檔案 Action，DEC-53）。
   2. 所有 Action 的公開建構子第一個參數為 `EditorContext`，建構子不帶路徑清單。
   3. `SelectionComponentBase` 的子類不實作 `IEditorAction`；`EditActionType` 沒有 `SelectObject`、`ManualOrder`、`AutoSortPath`、`CalibrationREF`。
   4. Action 與 dialog 的 IL 不引用 `MyApp.MainForm`、`StartupForm` 與 `TreeView.Enabled` 的 setter，Action 不呼叫 `ClearSelection`、`SelectPathByID`。
   5. `MyCAM.Editor` 與其子命名空間沒有對組件外可見的型別（`Type.IsVisible` 為假）；巢狀型別依有效可見性判斷，外層 `internal` 時不另要求（SPEC-46）。

#### 結束方式與插斷 `TEST-2`

1. **方法**：對每個 Action 從入口進入後，分別執行：
   1. 有 dialog：發出 `CloseRequested`；按「完成」；在畫布送 Esc；再按同一入口；按另一個 Action 入口；按 one shot 入口（方向、刪除路徑、工藝圖層、加工/不加工、Delete 鍵）。
   2. 沒有 dialog：在畫布送 Esc；再按同一入口；按另一個入口。
   3. 例外：對目前 Action 連續呼叫兩次 `End`；在 `EndAction` 回呼中再呼叫入口。
2. **通過條件**：
   1. 關閉、「完成」、Esc（無 dialog）、插斷、one shot 都使目前 Action 結束；結束後目前 Action 為 `null` 或新 Action，one shot 有執行。
   2. 有 dialog 時 Esc 不結束；三點校正點選中的 Esc 只取消點選。
   3. 再按同一入口：同一個 Action 實例仍在執行，有 dialog 時 dialog 未關閉且為前景視窗。
   4. `End` 的結束處理只執行一次，巢狀呼叫不拋例外，最後只有一個 Action 在執行。
   5. 資源：結束後 dialog 已 `IsDisposed`；再發出 dialog 事件、選取改變、畫布滑鼠鍵盤事件，已結束的 Action 都不會收到（以計數器檢查）。

#### 資料生效 `TEST-3`

1. **方法**：
   1. 無明確結束點的 Action：修改參數（發出 `ParamChanged` 或對應操作）後立即讀資料；再分別以關閉、「完成」、插斷結束後讀資料。
   2. 有明確結束點的 Action：在流程中途插斷與關閉後讀資料；走完流程後讀資料。
   3. 軸向轉換：累積一段位移與旋轉後分別以關閉、插斷結束；另測累積後「重設」再結束。工件對齊：按「套用」後讀資料並確認 Action 仍在執行。
   4. 飛邊姿態：在已有孔姿態資料、沒有控制點的路徑上進入後換路徑與結束。
2. **通過條件**：
   1. 無明確結束點：修改即寫入，任何結束方式都保留最後狀態，與修改後立即讀到的資料相同。
   2. 有明確結束點：中途結束的資料與進入前相同，預覽已清除；走完流程才寫入並自動結束。
   3. 軸向轉換結束時資料等於累積轉換；累積為單位矩陣時資料不變且沒有寫入。工件對齊套用即寫入、Action 不結束。
   4. 飛邊姿態換路徑或結束時，沒有控制點的路徑恢復進入前的孔姿態資料。

#### 多選寫入 `TEST-4`

1. **方法**：各類別選兩條參數一致與兩條參數不一致的路徑進入，讀 dialog 顯示值，修改一個參數，再修改第二個參數，再改變選取。
2. **通過條件**：
   1. 整組覆寫（引線、過切、空移、標準圖元手動指定）：一致時顯示該值，不一致時顯示預設值或 0；進入與換選取時資料不變；第一次修改後所有選中路徑的整組參數都等於 dialog 上的值。
   2. 增量（尺寸補償、位置補償）：增量欄位從 0 開始；每條路徑寫入「基準＋增量」，連續修改不累加；選「歸零」時基準為 0；換選取後以新選取當下的值為基準。
   3. 逐欄位（孔姿態）：只有被修改的欄位寫入所有選中路徑，其他欄位各自不變。
   4. 操作型（飛行切割、起點自動、G 碼非控制點、標準圖元自動辨識）：按下操作後每條路徑各自計算的結果與單獨對該路徑操作相同。

#### 入口使能與對象條件 `TEST-5`

1. **方法**：
   1. 對五類路徑的單選、混合多選與空選取，記錄 `EntryEnableChanged` 的內容；另測非封閉路徑排在標準圖元之前的選取（現況 `break` 錯誤）。
   2. 對每個以選中路徑為對象的入口：空選取按下；單選功能選兩條按下；one shot 空選取按下。
   3. 進入後以 tree 與畫布的選取 API 嘗試選取不合理路徑；結束後再試一次。
   4. CAD：沒有零件、有零件未選、選中零件時的入口使能。
2. **通過條件**：
   1. 每個入口的使能等於 Spec 第 1.5 節的表：選中含不合理對象即停用，只看合理與否不看數量；`CAMActionRule` 與表逐列一致。
   2. 空選取可進入，dialog 參數停用並提示「請選擇路徑」；單選功能選多條提示「只能選擇一個路徑進行編輯」且不進入；one shot 空選取提示「請先選擇路徑」且不執行。
   3. 進入後不合理路徑在 tree 與畫布都選不到，選中路徑不因套用限制而改變；結束後可再選取。
   4. 模型縫補需選中零件，其餘 CAD 入口有零件即可用。

#### 選取規則與路徑清單異動 `TEST-6`

1. **方法**：
   1. 以選中路徑為對象的 Action 中改變選取、清空選取、再選回。
   2. 路徑點 Action（微連、R 角、輪廓編輯、飛邊姿態、分割路徑、起點手動、G 碼控制點）選中路徑後檢查路徑點選取元件與畫布可點性。
   3. 起點、G 碼：選一條時切到多選再切回；選兩條時嘗試切回單選。
   4. 清單異動：刪除一條與多條選中路徑；把兩條選中路徑設為飛切群組；解除飛切（多選與單選功能各一次）；以異動範圍解除再建立飛切（重建，現況沒有此操作，DEC-49）；讓飛切建立失敗而回滾；分割選中路徑；新增路徑；排序（`MovePath`、`SetSortedPathIDList`）；讀專案檔（`ResetDataManger`）。每次記錄 `PathListChanged` 的次數與內容。
   5. CAD 模式下以環形件或 DXF 匯入新增路徑、刪除選中路徑以外的資料後切回 CAM。
   6. 微連選一條路徑後，以真實畫布點擊依序點路徑點、零件、空白處、另一條路徑，再在 tree 取消選取（DEC-58）。
2. **通過條件**：
   1. 換選取後 Action 以新選取為對象且資料不變；清空時 Action 不結束、參數停用並提示、路徑點收起；選回後恢復編輯並顯示代表值。
   2. 正在編輯點位的路徑在畫布點不到，但在 tree 與選取集合中仍選中；換路徑或清空時舊的路徑點選取元件已銷毀。
   3. 一條時可來回切換；兩條時切回單選失敗、選取不變、選項停用。
   4. 每個操作只發一次事件，內容等於淨變化：刪除為 `Removed`；飛切為成員 → 群組；解除為群組 → 成員；重建為舊群組 → 新群組；回滾不發事件；分割為原路徑 → 分段，取代關係中含原起點者為第一順位，清單中的分段順序與現況相同；新增為 `Added`；排序只有 `IsReordered`；讀專案檔為 `IsReset`。
   5. 選取依 Spec 第 1.3 節第 5 項：刪除移出；飛切改選群組；解除時多選功能選全部成員、單選功能選最前一條；重建改選新群組；回滾、新增、排序不變；分割選含原起點的一段；讀專案檔清空。tree 與畫面和資料一致，被移除路徑的渲染資料已清除；含新增、移除或取代時執行一次 IK 優化，純重排與整份替換不執行。另以 `BeginPathListChange` 直接驗證合併規則：巢狀範圍、取代串接、互相抵銷、範圍內拋出例外。
   6. CAM 未運作期間不處理事件；切回 CAM 後 tree 與畫面和資料一致，選取中已不存在的路徑被剔除。
   7. 點路徑點、零件、空白處時選取、路徑點與 Action 都不變；點另一條路徑時改選並編輯該路徑的路徑點；tree 取消選取時清空並收起路徑點。拿掉修正時案例失敗。

#### tree 與共用選取 `TEST-7`

1. **方法**：閒置時、各 Action 執行中、結束後，檢查 `TreeView.Enabled`、共用選取元件是否運作（以 tree 與畫布 API 選取），以及 Delete、Ctrl+A、Ctrl+R（路徑選取沒有空白鍵切換顯示，DEC-48）；各 Action 結束後與「優化軸向」、加工/不加工之後，比對 tree 與畫布顯示的選取（DEC-59）。
2. **通過條件**：
   1. 閒置與 `UsesPathSelection` 為真的 Action 執行中：tree 可用，選取可操作，鍵盤操作有效，Delete 先結束目前 Action 再刪除。
   2. `UsesPathSelection` 為假的 Action 執行中：tree 停用、共用選取停止；結束後兩者恢復，選取集合與進入前相同。
   3. 三點校正整個 Action 期間 tree 停用（DEC-32）。
   4. 各 Action 結束後與重畫全部路徑的 one shot 之後，tree 選中的節點與畫布選中的路徑都等於選取集合，包括飛邊姿態隱藏再顯示路徑、路徑點 Action 結束、結束時軸向優化重畫的情況。拿掉修正時案例失敗。

#### dialog 回填 `TEST-8`

1. **方法**：對每個 dialog 計數往 Action 的參數事件，依序觸發三種回填時機：初始化（進入、換選取、清空選取）、dialog 編輯的連動（如飛邊姿態改主從軸）、畫布操作的結果（以模擬事件代替拖曳）；每次回填後等待超過數值框的防抖延遲。最後模擬一次使用者修改控制項。
2. **通過條件**：三種回填都不發出參數事件、資料不變；使用者修改發出一次事件；回填範圍巢狀時，最外層結束前都不發出。

#### 路徑排序 `TEST-9`

1. **方法**：放入 5 條路徑，進入路徑排序：上移、下移、置頂（含已在最前與最後）；雙擊設旗標後以 Enter 連續插入；自動排序三種方法各套用一次；在只剩 1 條路徑的資料下進入；多選與空選取時操作手動按鈕；結束。
2. **通過條件**：順序變化符合 Spec 第 1.6 節；最前或最後時無動作；旗標隨插入移動、自動排序後仍標在同一路徑；最短路徑以旗標路徑為起點；路徑少於 2 條時「套用」停用；多選與空選取時手動按鈕停用並提示；選取在所有操作後不變；結束時順序有變才執行一次軸向優化；暫停的顯示在結束後恢復。

#### 主視窗交握 `TEST-10`

1. **方法**：訂閱 Editor 的 `ActionStatusChanged`，進入與結束各 Action；在 Action 執行中讀主視窗功能列與模式選單的 `Enabled`；進入三點校正並點選；在 Action 執行中呼叫轉出 NC。另在沒有控制器（`MyApp.CNCIP` 為空）時轉出 NC：存檔對話框填入暫存檔名並確認，主視窗停用時讀「轉出NC」按鈕並以程式按下，結果訊息框以關閉回答；期限在開存檔對話框前開始計算，到期時關閉仍開著的對話框。CAD 模式下以主視窗按鈕讀檔（檔案對話框取消）、存檔（填入暫存檔名確認），另一次存檔在對話框取消後再讀檔；計數 CAD Editor 的 `ActionStatusChanged` 與 Action 的 `ActionCompleted`。
2. **通過條件**：每次進入與結束各發出一次對應的狀態事件，主視窗對應按鈕的點亮狀態一致；功能列與模式選單在任何 Action 中都可用；三點校正不改變主視窗工具列；轉出 NC 前目前 Action 已結束。轉出 NC 時進度條顯示期間主視窗停用、「轉出NC」按鈕不可用，按下不會開始第二次轉出（存檔對話框只出現一次）；轉出的 Task 沒有失敗、期限內完成，NC 檔已寫出且非空；結束後進度條關閉、主視窗恢復，結果訊息在進度條關閉、主視窗恢復後寫入 log 一次，內容為「成功轉出、未連線控制器」（SPEC-47）。讀檔、存檔的開始、結束與 `ActionCompleted` 各一次，存檔寫出非空的專案檔；存檔對話框取消時 Action 不結束、不發 `ActionCompleted`，讀檔時才結束（DEC-53）。

#### 補償失效整批拒絕 `TEST-11`

1. **方法**：把 `ContourCompensationCheck` 的 `TestCompensationActionRejectsInvalidBatch`（含其中的標準圖元拒絕案例）改為從尺寸補償入口進入，選中含缺幾何、收縮崩潰、不支援標準圖元的批次，再發出參數事件。
2. **通過條件**：與原案例相同：整批拒絕、log 筆數與內容相符、所有路徑的補償值與 `ContourCache` 不變、dialog 退回上一次被接受的值；合法批次不被拒絕。唯一差異是非封閉輪廓不再視為幾何不可用（SPEC-35），改為與封閉輪廓相同以偏移結果判斷。

#### 非封閉尺寸補償 `TEST-12`

1. **方法**：`ContourCompensationCheck` 新增案例：直線、折線、含圓弧的非封閉輪廓各做正負尺寸補償與尺寸加法向補償；另測只有兩點與補償量使線段反向的輸入。
2. **通過條件**：各點與原輪廓的距離等於補償量；首尾端點沿端點切線的法向偏移，沒有延伸或補角（DEC-20）；法向補償結果與封閉路徑規則相同；失效輸入依現有失效處理回報；原有 22 個案例仍通過。

#### UICheck 認得 ActionDialogBase `TEST-13`

1. **方法**：執行 `UICheck.bat` 與 `UICheck.bat runtime`。
2. **通過條件**：全部通過；靜態檢查與 `LayoutRunner` 的 dialog 清單包含所有改繼承 `ActionDialogBase` 的 dialog（含 `PathOrderDlg`），`ActionDialogBase` 本身被略過。

### 1.3 議題限定測試

執行者「自動」為現有或新增的測試工具，「AI」為 AI 操作並判讀，「人工」需要人操作或目視。

| TEST | 主題 | 時機 | 執行者 |
| --- | --- | --- | --- |
| TEST-14 | 舊機制移除 | 靜態 | AI |
| TEST-15 | 重複程式整合與輸入掛接 | 靜態 | AI |
| TEST-16 | 規範內容 | 靜態 | 自動＋AI |
| TEST-17 | 語系與相容性 | 靜態＋動態 | 自動＋AI |
| TEST-18 | 測試工具說明 | 靜態 | AI |
| TEST-19 | EditorActionCheck 抓得到錯誤 | 動態 | AI |
| TEST-20 | 既有專案的 NC 輸出不變 | 動態 | 人工 |
| TEST-21 | 真實滑鼠與目視操作 | 動態 | 人工 |

現有測試的異動：`ContourCompensationCheck` 的 `TestCompensationActionRejectsInvalidBatch` 移到 `EditorActionCheck`（TEST-11），新增非封閉案例（TEST-12）；UICheck 的 dialog 基底判定與略過清單加入 `ActionDialogBase`（TEST-13）。

#### 舊機制移除 `TEST-14`

1. **方法**：在 `MyCAM/` 搜尋 `EditDialogBase`、`RaiseWithDlgActionStatusChange`、`OnCAMDlgActionStatusChange`、`EndActionIfNotDefault`、`IsSameAction`、`m_DefaultAction`、`m_IsConfirmed`、`CreateLockList`、`AddLockedPaths`、`ExcludeFromSelection`、`EnterSingleSelectMode`、`EditableInfo`、`PathPropertyChanged`、`PathShapeTypeChanged`、`CalibrationREF`、`ManualOrderAction`、`AutoSortPathAction`、`OrderDialog`、`AutoSortPathDlg`、`m_tsbManualTransPlane_Click`、`ApplyManualTransform`、`KeyMouseActionBase`、`PathAdded`、`PathRemoved`、`shouldTriggerEvent`、`shouldNotify`、`AddPartAndPathsSilently`、`SplitCompleted`；檢查 `StartThreePointCalibration` 的簽名、`TreeView.Enabled` 的設定位置、`NeedOptimizedIK` 與 `PathListChanged` 的宣告與發出位置、`PathInsert`、`PathRemoveAt` 的存取層級。
2. **通過條件**：上列名稱都不存在；`StartThreePointCalibration` 不接收控制項；`TreeView.Enabled` 只在 `EditorBase` 與 `SimuEditor` 設定；`NeedOptimizedIK` 只在 `LockABAction`、`ToolVectorAction`；`PathListChanged` 只由 `DataManager` 發出；`PathInsert`、`PathRemoveAt` 為私有。

#### 重複程式整合與輸入掛接 `TEST-15`

1. **方法**：逐列對照 Spec 第 2.9 節的表，檢查整合位置與原位置；檢查 `SelectionComponentBase`、`FeaturePickActionBase` 透過 `ViewerInputHook` 掛接事件。
2. **通過條件**：每列的重複碼只剩整合位置一份，原位置沒有殘留的相同邏輯；行為有差異而保留在各 Action 的部分有註明理由；畫布與 tree 的事件掛接只在 `ViewerInputHook`。

#### 規範內容 `TEST-16`

1. **方法**：執行 `GuidelineCheck.bat -Issue Doc\AUTO-24118`；通讀 `coding/editor-action.md`，對照 SPEC-36 列出的主題；檢查 `rules-by-file.md`、`ui-style.md`、`testing.md` 的異動。
2. **通過條件**：工具 PASS；SPEC-36 的每個主題都有，選取元件的認知異動與飛邊姿態特例各為獨立一節，沒有重述本議題規格細節；規範表有 `MyCAM/Editor/**` 一列；`ui-style.md` 的行為基底與共用按鈕文字已更新；檢查表有 `EditorActionCheck` 一列；同一規則只寫一處。

#### 語系與相容性 `TEST-17`

1. **方法**：比對 `Language/` 四種語系的 XML 與刪除、新增的語系檔；檢查 `CommonUI` 語系檔的「完成」；以新版開啟一份含舊鍵的客製語系檔；`EditorActionCheck` 在客製目錄先後放入舊檔名 `SelectWireAction`、新檔名 `SelectWireComponent` 的客製檔（含可辨識的 `NoPathSelected` 字串），讀選線元件取得的字串，結束後刪除放入的檔案。
2. **通過條件**：符合 Spec 第 3 節：刪除的語系檔不存在、新增的四種語系同步、主視窗排序按鈕只剩一組字串、「完成」只在 `CommonUI` 新增一次；含舊鍵的語系檔可正常啟動；新檔名的客製字串生效，舊檔名的不再讀到（DEC-56）。

#### 測試工具說明 `TEST-18`

1. **方法**：依 `Tools/EditorActionCheck/README.md` 與 `Tools/ContourCompensationCheck/README.md` 的步驟，從乾淨的建置輸出執行一次。
2. **通過條件**：照 README 即可建置與執行，結束碼與輸出說明相符；README 說明前置條件（建置、執行期檔案）、案例群組與失敗時的輸出。

#### EditorActionCheck 抓得到錯誤 `TEST-19`

1. **方法**：在暫存修改（不提交）中逐一植入錯誤後執行工具：`End` 不還原選取限制；某個 dialog 回填不經回填範圍；再按入口改回結束 Action；`CAMActionRule` 少擋飛切；無明確結束點的 Action 結束時還原資料。
2. **通過條件**：每個植入的錯誤都使對應 TEST 失敗，輸出指出案例與差異；還原後全部通過。

#### 既有專案的 NC 輸出不變 `TEST-20`

1. **方法**：人以 `master` 與本分支各開啟同一組自備的專案檔（含引線、過切、微連、飛切、標準圖元、G 碼），不編輯直接轉出 NC，比對輸出；另各以相同參數在一條路徑上編輯引線與空移後轉出比對。repo 目前沒有測試用專案檔，準備方式見 TODO-5。
2. **通過條件**：兩版 NC 相同。

#### 真實滑鼠與目視操作 `TEST-21`

1. **方法**：人依下表在主視窗操作。

   | 項目 | 步驟 | 預期結果 | 實際結果 |
   | --- | --- | --- | --- |
   | 路徑點 | 微連、分割路徑、起點手動、G 碼控制點：在畫布點選路徑點；微連另點選已存在的微連並修改長度 | 點得到路徑點，正在編輯的路徑本身點不到；點選已存在的微連時 dialog 顯示其長度，修改後畫面隨之更新 | |
   | 特徵點選 | 特徵點、兩點連線、建特徵點、三點轉換、工件對齊、量測、新增路徑、夾具設計、三點校正：在零件上點選，按 Esc | 點選正常；tree 停用；無 dialog 的 Esc 結束，有 dialog 的 Esc 不結束 | |
   | 夾具設計 | 選面後按「下一步」、調整參數、「生成」，再分別「儲存」與「略過」；另一次在參數步驟關閉 | 預覽隨參數更新；生成後加入夾具並結束；參數步驟關閉時預覽清除、不加入夾具（`EditorActionCheck` 的測試零件縫合選面不會結束，生成流程只能人工測試） | |
   | 軸向轉換 | 拖曳操縱器後按其他入口 | 畫面即時預覽；插斷後零件停在拖曳後的位置，存檔再開位置相同 | |
   | dialog 前景與置中 | 開 dialog 後點主視窗，再按同一入口；開各 dialog | dialog 回到前景；每次顯示都置中 | |
   | 「完成」按鈕 | 開各無明確結束點的 dialog | 沒有確認與取消，「完成」為主要按鈕樣式，四種語系文字正確 | |
   | 路徑排序 | 在 tree 與畫布雙擊、按 Enter；自動排序後檢視順序號 | 旗標圖示正確移動；只顯示路徑與順序號，結束後恢復顯示 | |
   | 非封閉尺寸補償 | 對非封閉路徑做正負尺寸補償 | 路徑往預期側偏移，端點不延伸 | |
   | 主視窗 | 各 Action 執行中操作功能列與模式選單 | 不被禁用，按下即插斷 | |
   | CAD 匯入後切回 CAM | 開啟既有專案檔、匯入環形件、匯入 DXF 後各切到 CAM | 路徑與 tree 完整顯示，沒有殘留或重複的路徑 | |
   | 模型縫補 | 選中零件進入，按「完成」 | 縫補後結束（`EditorActionCheck` 的測試零件縫合會卡住，只能人工測試） | |
   | 路徑排序只有 1 條路徑 | 只留 1 條路徑時進入路徑排序 | 「套用」停用 | |
   | 三點校正寫入 | 連線控制器後點選三點、完成計算，再按「完成」 | 寫入校正結果並結束 | |
   | 孔姿態寫入的畫面 | 開啟順序號，在孔姿態執行中改角度、切換一般/特殊模式 | 路徑與工件不閃回未轉換的位置；飛邊姿態按鈕隨模式啟停 | |
   | 轉出 NC 進度條 | 不連線控制器轉出 NC；再連線控制器轉出 NC，進度條期間嘗試點主視窗 | 確認存檔後顯示「轉出NC」進度條，期間主視窗停用；有控制器時依序顯示產生、傳輸 NC 檔案與指定加工檔階段；結束後進度條關閉、主視窗恢復，並顯示結果訊息 | |
   | 路徑點點歪 | 微連、起點手動、G 碼控制點、飛邊姿態：選一條路徑後在畫布點空白處與零件，再點另一條路徑；最後在 tree 取消選取 | 點空白處與零件時選取、路徑點與 dialog 都不變；點另一條路徑時改編輯該路徑；tree 取消選取後路徑點收起、dialog 停用（DEC-58） | |
   | Action 結束後的選取顯示 | 選一條路徑進入飛邊姿態按「完成」；同樣進入孔姿態按「完成」；按「優化軸向」；切換加工/不加工 | tree 與畫布都仍選中同一條路徑（DEC-59） | |

2. **通過條件**：每列實際結果與預期相符。

### 1.4 執行結果

日期為 2026-12-06；STEP-15 後於 2026-12-07 重跑 Debug、Release 建置、`EditorActionCheck` 全部案例與 GuidelineCheck。`EditorActionCheck` 指 `Tools\EditorActionCheck\bin\Debug\EditorActionCheck.exe`（157 個案例，0 失敗）。

| TEST | 結果 | 備註 |
| --- | --- | --- |
| TEST-1 | 通過 | `EditorActionCheck` `ArchitectureCases` 6 個案例，涵蓋全部 32 個 Action（含 STEP-13 遷移的 4 個檔案 Action，沒有排除）；暫時讓 `SaveProjectFileAction` 引用 `MyApp.MainForm`，引用檢查案例失敗並指出該類別，還原後通過；暫時把 `FlyCutParam` 改回 `public`，「editor types are not public」失敗並指出該型別，還原後通過 |
| TEST-2 | 通過 | `EditorActionCheck` `ActionFlowCases` 28 個案例（one shot 含方向、刪除路徑、Delete 鍵、工藝圖層、加工/不加工；含 `OnEnd` 拋例外時仍關閉 dialog 並結束 Action，呼叫端收到 `OnEnd` 的例外，REV-17；`OnEnd` 與關閉 dialog 都拋例外時仍結束 Action，呼叫端收到最後一個、即關閉 dialog 的例外，REV-31、REV-45，暫時把關閉與結束通知改回同一個 `finally`，此案例失敗、結束通知 0 次，暫時吞掉關閉的例外，此案例因收到 `OnEnd` 的例外而失敗，還原後通過），另含 `FeaturePickCases` 的結束方式；dialog 前景未自動檢查（TEST-21） |
| TEST-3 | 通過 | `EditorActionCheck` `PathTargetCases`、`FeaturePickCases`、`DirectActionCases`、`PointEditCases` 的資料生效案例；模型縫補「完成」、夾具設計生成列 TEST-21 |
| TEST-4 | 通過 | `EditorActionCheck` 多選寫入 3 個案例與起點、G 碼的操作型案例 |
| TEST-5 | 通過 | `EditorActionCheck` `EntryEnableCases` 6 個案例；`PathTargetCases` 的孔姿態切換模式後飛邊姿態入口隨之更新、選取不變（REV-14）；孔姿態改角度不通知 Editor、切換模式各通知一次（REV-32），暫時改回每次寫入都通知，此案例失敗，還原後通過 |
| TEST-6 | 通過 | `EditorActionCheck` `PathListCases` 8 個案例與 `PointEditCases`；`PathTargetCases` 的引線、過切、尺寸補償各 1 個空選取案例：顯示預設值並釋放原對象，重選另一條時以新對象為基準（REV-19）；`PointEditCases` 的微連長度跨路徑沿用：點選路徑 A 的既有微連帶出其長度，清空選取後在路徑 B 尚無微連的點新增，新微連的長度等於 A 的長度（DEC-57，REV-50），暫時在選取變空時把長度欄重設為預設值，此案例失敗，還原後通過；IK 優化次數以共用路徑的 `CAMFactorChanged` 計數，整份替換直接送事件給 `CAMEditor` 檢查；`PointEditCases` 的畫布點選（DEC-58）：點路徑點、零件、空白處保留選取與路徑點，點另一條路徑改選，tree 取消選取清空，拿掉 STEP-15 的程式修正時此案例在點零件時失敗 |
| TEST-7 | 通過 | `EditorActionCheck` `SelectionStateCases` 7 個案例、`ActionFlowCases` 的 Delete 鍵案例與 `FeaturePickCases`；選取顯示案例（DEC-59）在拿掉 STEP-15 的程式修正時失敗：飛邊姿態、孔姿態、優化軸向、加工/不加工後 tree 沒有選中，起點、飛邊姿態、輪廓編輯、微連、R 角、分割路徑結束後畫布沒有選中 |
| TEST-8 | 通過 | `EditorActionCheck` 各 dialog 的回填案例與巢狀範圍案例 |
| TEST-9 | 通過 | `EditorActionCheck` `DirectActionCases` 路徑排序 7 個案例，含多選進入後重排、選取不變（REV-12）與順序移回原位時結束不優化（REV-13）；路徑少於 2 條列 TEST-21 |
| TEST-10 | 通過 | `EditorActionCheck` `HandshakeCases` 7 個案例；暫時拿掉 `ConvertNCAsync` 顯示進度條的呼叫，轉出 NC 進度條案例失敗（主視窗沒有在進度條下停用），還原後通過。轉出 NC 案例取回 Task 結果，刪暫存檔前檢查 NC 檔非空，比對 log 為 `NCExportSuccessNoController` 的字串，並在結果寫入 log 時檢查進度條已關、主視窗已恢復（REV-36）；以標題與完整訊息辨認結果訊息框並計數恰一次，其他非檔案對話框判為失敗（REV-47）；以下植入各使它失敗、還原後通過：結果移到進度條關閉前顯示、產生 NC 失敗、改用傳輸成功的訊息、轉出拋例外（案例顯示該例外）、無控制器時不跳訊息框（訊息框 0 次）。期限改在開存檔對話框前開始（REV-37），暫時不填檔名時案例在 30 秒期限關閉對話框並失敗，後續案例照常執行。讀檔（取消對話框）、存檔（寫出暫存專案檔）、存檔取消後讀檔 3 個案例（REV-34）：收到 Action 開始通知時即訂閱 `ActionCompleted`（REV-46），開始、結束、`ActionCompleted` 各一次；存檔取消時尚無結束與完成，讀檔開始前存檔的結束與完成各恰一次，之後對舊存檔 Action 再呼叫 `End` 不重發；暫時拿掉讀檔、存檔 `Start` 的 `base.Start()`、讓存檔取消時結束、取消時發出 `ActionCompleted`、或只在存檔寫完時發出 `ActionCompleted`（插斷時漏發），對應案例失敗，還原後通過。存檔案例的結束 CAD Action、還原標題、切回 CAM 放在不依賴刪檔的 `finally`，刪檔失敗記入失敗訊息（REV-48）；暫時讓案例鎖住暫存檔，存檔案例以刪檔失敗的訊息失敗，後續案例照常通過；有控制器時的傳輸與指定加工檔階段列 TEST-21 |
| TEST-11 | 通過 | `EditorActionCheck` 「size compensation refuses a batch any path cannot take」 |
| TEST-12 | 通過 | `ContourCompensationCheck`（Debug）24 個案例，含非封閉直線、折線、圓弧、兩點與線段反向 |
| TEST-13 | 通過 | `UICheck.bat runtime`：靜態 33 個 Designer 0 問題；zh-TW、zh-CN 各 44 個畫面 0 問題，含全部 25 個 `ActionDialogBase` 子類（含 `PathOrderDlg`）；REV-21 改為 `internal` 後重跑結果相同 |
| TEST-14 | 通過 | 原始碼搜尋 28 個名稱皆不存在（只剩 `bin` 中舊的建置輸出語系檔）；其餘位置與存取層級符合 |
| TEST-15 | 通過 | 保留的 `FlyCutAction.TryChangePath` 有註明理由；tree 的 `SelectionChanged`（`SelectObjectComponent`）與 `NodeDoubleClicked`（`PathOrderAction`）為各自專用事件，未經 `ViewerInputHook` |
| TEST-16 | 通過 | `GuidelineCheck -Issue Doc\AUTO-24118` PASS；`editor-action.md` 涵蓋 SPEC-36 各主題，規範表、`ui-style.md`、檢查表已更新 |
| TEST-17 | 通過 | `Language/` 102 組四語系鍵值一致（刪除 `EditDialogBase` 四個檔後；`LoadingProgress` 新增的 4 個轉出 NC 鍵四種語系同步）；以 `git diff -M 3af58216` 核對，刪除 6 個（含 `EditDialogBase`）、新增 3 個、改名 3 個語系檔（各四種語系）與增刪的鍵都符合 Spec 第 3 節，四種語系的鍵異動相同，主視窗排序按鈕只剩 `m_tsbPathOrder` 一組，「完成」只在 `CommonUI` 新增；以分支起點的 48 個舊版語系檔覆蓋 `MyCAM\bin\Debug` 後執行 `EditorActionCheck` 133 個案例通過；`EditorActionCheck` `LanguageCases` 在 `MyCAM\bin\Debug\Custom\Language` 放入舊檔名 `SelectWireAction_<目前語系>.xml` 時選線元件讀到的字串與產品語系檔的非空 `NoPathSelected` 完全相同，放入新檔名 `SelectWireComponent_<目前語系>.xml` 時讀到客製的 `NoPathSelected`（REV-35、REV-44）；客製檔以 `FileMode.CreateNew` 建立，已有同名檔時不覆寫並判失敗，結束只刪除本次建立的檔案（REV-43）；暫時把選線元件的語系檔名改回 `SelectWireAction`、刪除產品語系檔的 `NoPathSelected`、預先放入舊檔名或新檔名的客製檔，此案例各自失敗，預先放入的檔案內容不變，還原後通過 |
| TEST-18 | 通過 | 刪除兩個工具的 `bin`、`obj` 後依 README 建置與執行，結束碼 0，輸出與說明相符 |
| TEST-19 | 通過 | 5 種植入錯誤各自使案例失敗（選取限制未還原 69 個、標準圖元回填不經範圍 1 個、再按入口結束 32 個、引線少擋飛切 1 個、引線結束還原 1 個），還原後 133 個案例通過 |
| TEST-20 | 待人工 | 專案檔由人自備（TODO-5） |
| TEST-21 | 待人工 | |

檢查表：

| 必跑檢查 | 結果 |
| --- | --- |
| `Build.bat Debug`、`Build.bat Release` | 建置成功（Review 第 5 回合修正後重跑） |
| `UICheck.bat`、`UICheck.bat runtime` | 全部通過（REV-21 改了 dialog 的可見性後重跑 `runtime`：zh-TW、zh-CN 各 44 個畫面 0 問題；Review 第 5 回合修正後重跑靜態：33 個 Designer 0 問題） |
| 四種語系同步 | 一致（102 組；`EditDialogBase` 已刪除） |
| `GuidelineCheck -Issue Doc\AUTO-24118` | PASS（Review 第 5 回合修正後重跑）；抽查未見重複條文 |
| `EditorActionCheck` | Debug 156 個案例通過（Review 第 5 回合修正後重跑，執行後 `MyCAM\bin\Debug\Custom\Language` 沒有殘留檔案）；Release 建置的工具對 Debug 版 MyCAM 133 個案例通過（階段 9，當時的案例數）；`MyCAM\bin\Release` 缺 `FCLTool.dll`、`PostTool.dll`，對 Release 版 MyCAM 無法執行（啟動即停住，無輸出），環境限制，人於 2026-12-06 接受 |

## 2. 實作

### 2.1 施工順序

1. 先驗證測試工具可行（DEC-38），不可行時停下回報，改以靜態檢查加人工測試。
2. 再建基底與 Editor 流程，過渡期新舊介面並存，各 Action 依基底分組遷移，最後刪除舊機制。
3. 每個 STEP 同時補上該範圍的 `EditorActionCheck` 案例；STEP 結束時 `Build.bat Debug` 成功，且當時已有的案例全部通過。
4. 遷移中發現現況盤點有誤或有新補充時，依 DEC-37 停下受影響的 STEP，寫入待討論。

### 2.2 實作步驟

#### 測試工具可行性 `STEP-1`

1. 建立 `Tools/EditorActionCheck`（獨立 csproj，參考 `MyCAM`，與 `ContourCompensationCheck` 相同，不加入 `MyCAM.sln`），在隱藏桌面依 `Program.Main` 的方式啟動主視窗。
2. 驗證三件事：不靠零件以程式建立五類測試路徑（封閉、非封閉、標準圖元、飛切群組、已設孔姿態）；以 tree 與畫布的選取 API 改變選取；從現有的一個入口（引線）進入並讀到目前 Action 與 dialog。
3. 三件事都可行才繼續；任一不可行時停下回報。

#### 基底與 dialog 基底 `STEP-2`

1. 新增 `EditorContext`、新版 `IEditorAction`（`Activate`、`UsesPathSelection`）、`EditActionBase`（防重入、dialog 持有）、`ViewerInputHook`、`ActionDialogBase`（`CloseRequested`、`CloseByAction`、`SetEditEnabled`、回填範圍）。
2. `CommonButtonText` 新增「完成」，`CommonUI` 語系檔四種語系同步。
3. UICheck 的 `CheckStatic.ps1`、`LayoutRunner.cs` 改認 `ActionDialogBase`。
4. 舊的 `EditDialogBase<T>`、`KeyMouseActionBase` 暫留，供尚未遷移的 Action 使用。
5. `MyCAM` 加 `InternalsVisibleTo`（`EditorActionCheck`、`ContourCompensationCheck`）；兩個工具改以型別直接存取 `internal` 成員，只有 `private` 成員用反射（DEC-47）。
6. 補 TEST-1 的工具骨架與案例（遷移完成前只檢查已遷移的類別）。

#### 選取元件與 Editor 流程 `STEP-3`

1. 選取類 Action 改為 `…Component`，新增 `SelectionComponentBase`、`SelectObjectComponent` 的共用選取同步、`SelectionConstraint` 與 `ApplyConstraint`；舊的封鎖與單選 API 暫留。
2. `EditorBase` 以 `m_SelectionComponent` 取代 `m_DefaultAction`，實作 `StartEditAction`（同類呼叫 `Activate`）、`RunOneShot`、依 `UsesPathSelection` 啟停共用選取與設定 tree；刪除 `EditActionType.SelectObject`。
3. `CAMEditor`、`CADEditor` 各入口改走新流程，移除 `EndActionIfNotDefault` 與 `IsSameAction`。
4. 補 TEST-2（結束、再按入口、插斷、one shot）與 TEST-7 的案例。

#### 入口條件與主視窗交握 `STEP-4`

1. 新增 `CAMActionRule`（Spec 第 1.5 節的表），`EditorBase` 計算並發出 `EntryEnableChanged`，入口驗證依規則合併到 `EditorBase`；CAD 入口條件。
2. `ActionStatusChanged` 合併到 `EditorBase`；`StartupForm` 改以 `EditActionType` 對應按鈕的表處理狀態與使能，刪除 `EditableInfo`、`PathPropertyChanged`、`PathShapeTypeChanged` 的訂閱與禁用主視窗的處理（`RaiseWithDlgActionStatusChange`、`OnCAMDlgActionStatusChange`）。
3. `StartThreePointCalibration` 不再接收控制項；刪除第二層功能條殘留與 `ApplyManualTransform`。
4. 補 TEST-5、TEST-10 的案例。

#### 路徑清單異動與選取 `STEP-5`

1. `DataManager`：新增 `PathListChanged`、`PathListChange`、`BeginPathListChange`（淨變化合併、取代串接與抵銷）、`ReplacePath`、`MovePath`；`AddFlyCutGroup`、`RemovePath( 群組 )` 記錄取代關係；刪除 `PathAdded`、`PathRemoved`、`NeedOptimizedIK` 與安靜版參數，`AddPartAndPathsSilently` 改名；`PathInsert`、`PathRemoveAt` 改為私有。
2. 呼叫端：`CAMEditor.RemovePath`、`FlyCutAction`（建立、解除、回滾包在範圍內，刪除代發 `PathAdded`）、`SplitPathAction`（改用 `ReplacePath`，刪除 `SplitCompleted`）、`ManualOrderAction`（改用 `MovePath`，STEP-11 隨該 Action 刪除）、自動排序；檔案 Action 只改呼叫 `DataManager` 的地方（DEC-44）。
3. `CAMEditor`：`EditStart` 訂閱、`EditEnd` 解除並在 `EditStart` 剔除選取中不存在的路徑；依事件同步 tree 與畫面、清渲染資料、依 SPEC-23 調整選取、含新增或取代時做 IK 優化。
4. 補 TEST-6 的清單異動案例；`ContourCompensationCheck` 若用到被改名或刪除的成員一併調整。

#### 非封閉尺寸補償 `STEP-6`

1. `ContourOffsetHelper.ApplyOffset` 支援非封閉輪廓（DEC-20）。
2. `ContourCompensationCheck` 新增 TEST-12 的案例，`README.md` 同步。

#### 以選中路徑為對象的 Action `STEP-7`

1. 新增 `PathTargetActionBase`（選取模式、限制套用與還原、`OnTargetsChanged`/`OnTargetsCleared`、`PathDataChanged`、不可選取提示）。
2. 遷移引線、過切、空移、尺寸補償、位置補償、標準圖元、飛行切割、孔姿態與其 dialog：改繼承新基底、刪除取消還原與「確認」「取消」、加「完成」、參數事件即寫入並依四類寫入、回填經回填範圍（`LockMSAxisDlg`、`FlyCutDlg` 的自訂旗標改用回填範圍）；尺寸補償刪除非封閉檢查；刪除各自的 `CreateLockList`、`TryChangePath`、`PropertyChanged` 與 tree 設定。
3. 把 `TestCompensationActionRejectsInvalidBatch` 移到 `EditorActionCheck`（TEST-11），自 `ContourCompensationCheck` 刪除；補 TEST-3、TEST-4、TEST-6、TEST-8 的對應案例。

#### 編輯路徑點的 Action `STEP-8`

1. 新增 `PointEditActionBase`（路徑點選取元件的建立、重建、銷毀與畫布不可點）。
2. 遷移微連、R 角、輪廓編輯、飛邊姿態、分割路徑、起點、G 碼與其 dialog；起點、G 碼的單選/多選切換改用 `TrySwitchToSingle`、`SwitchToMulti`；飛邊姿態保留特例（SPEC-34）；`ContourEditDlg`、`ExtendedGCodeDlg`、`StartPointDlg` 的自訂旗標改用回填範圍。
3. 補對應的 TEST-3、TEST-4、TEST-6、TEST-8 案例。

#### 在 part 上選特徵的 Action `STEP-9`

1. 新增 `FeaturePickActionBase`（`UsesPathSelection` 為假、`ViewerInputHook`、無 dialog 時 Esc 結束）。
2. 遷移特徵點、兩點連線、建特徵點、三點轉換、軸向轉換、工件對齊、量測、新增路徑、夾具設計、三點校正與其 dialog；軸向轉換 `End` 一律套用累積轉換，`AxisTransformDlg` 的自訂旗標改用回填範圍；工件對齊改為「套用」；三點校正加「完成」，關閉與插斷不寫入（DEC-52）；有明確結束點者中斷時清除預覽不寫入。
3. 補對應的 TEST-2、TEST-3、TEST-7、TEST-8 案例。

#### 直接繼承的 Action 與路徑排序 `STEP-10`

1. 遷移模型縫補、進入/退出。
2. 新增 `PathOrderAction`、`PathOrderDlg`（Spec 第 1.6 節）與語系檔；主視窗兩個排序按鈕合併為一個，`EditActionType.ManualOrder`、`AutoSortPath` 合併為 `PathOrder`；合併列舉後舊的排序 Action 無法編譯，`ManualOrderAction`、`AutoSortPathAction`、`OrderDialog`、`AutoSortPathDlg` 與其語系檔在此一併刪除。
3. 補 TEST-9 的案例。

#### 刪除舊機制 `STEP-11`

1. 刪除 `CalibrationREFAction`、`CalibrationREFDlg`、`CAMEditor.SetCalibrationREF` 與對應語系檔。
2. 刪除 `EditDialogBase<T>`、`KeyMouseActionBase`、舊的封鎖與單選 API 與其他過渡期介面。
3. TEST-1 改為檢查全部 Action。

#### 規範與工具說明 `STEP-12`

1. 新增 `.github/coding/editor-action.md`（含 SPEC-36 列的兩項認知異動與一項特例各自獨立一節），規範表加 `MyCAM/Editor/**` 一列。
2. `ui-style.md` 第 3 節第 2 項與共用按鈕文字清單；`testing.md` 檢查表加 `EditorActionCheck` 一列。
3. `Tools/EditorActionCheck/README.md`。

#### 範圍外檔案 Action 遷移 `STEP-13`

1. `ReadProjectFileAction`、`SaveProjectFileAction`、`GlassDXFImportAction`、`PlaceRingShapeAction` 的建構子改為 `( EditorContext context, <專屬參數> )`，`Viewer`、`ViewManager` 取自 `EditorContext`；檔案對話框、DXF 參數 dialog 與載入進度條的 owner 改用 `EditorContext.DialogOwner`，不引用 `MyApp.MainForm`；讀檔、匯入、存檔的流程與 `ActionCompleted` 不變（DEC-53）。
2. 刪除 `EditActionBase( DataManager )`、`IsLegacy` 與 `EditorBase.ApplySelectionState` 中依它的舊流程；`CADEditor` 的呼叫端改傳 `m_Context`。
3. `EditorActionCheck` 的 `ArchitectureCases` 刪除 `OUT_OF_SCOPE_SET` 與相關排除，4 個 Action 列入 `EXPECTED_BASE_MAP`，歸屬 `EditActionBase`。
4. `editor-action.md` 刪除檔案 Action 不受建構規則約束的說明。

#### Review 第 3～5 回合修正 `STEP-14`

1. 程式：
   1. `CAMEditor` 依清單異動調整選取時，只在有取代關係時依選取模式限制數量，重排與刪除不截斷選取；`PathOrderAction.IsOrderChanged` 改為比較進入時與目前的路徑順序（第 1.3 節第 5 項、第 1.6 節第 7 項）。
   2. `LockABAction` 寫入姿態資料後，只在選中路徑是否為孔姿態（`SelectPathComponent.IsSpecialPath`，與 `CAMActionRule` 的判斷相同）有改變時發出 `PathDataChanged`，Editor 刷新入口；換對象時記下各對象的狀態，改角度等寫入不通知，避免 Editor 的重繪與孔姿態的模擬先後重畫（SPEC-34，REV-32）。
   3. 讀檔、存檔的 `Start` 呼叫基底，四個檔案 Action 的 `ActionCompleted` 移到 `OnEnd`；檔案處理流程不變（SPEC-3、DEC-53）。
   4. `EditActionBase.End` 以巢狀 `finally` 分別保護關閉 dialog 與結束通知：`OnEnd` 拋例外時仍嘗試關閉 dialog，關閉也拋例外時仍發出 `EndAction`；XML 與註解明訂契約只保證嘗試關閉與發出結束通知（關閉失敗時 dialog 可能未關閉），多個步驟失敗時往外拋最後一個例外，先前的例外不保留（SPEC-3，REV-31、REV-45）。
   5. `PathTargetActionBase.OnTargetsCleared` 預設以空清單呼叫 `OnTargetsChanged`，選取變空時以預設值回填並釋放原對象的資料；空移、尺寸/位置補償、標準圖元配合空清單顯示預設值，刪除只清畫面不回填的覆寫（第 1.3 節第 3 項）。
   6. 本議題新增的底層 API 補 XML 註解（`EditorContext`、`EditActionBase`、`PathTargetActionBase`、`IViewerInputReceiver`、`ViewerInputHook`、選取元件與 `SelectionConstraint`、`PathListChange`、`CAMActionRule`、`PathOrderDlg`、`CommonButtonText.Complete`），不改行為。`IndexSelectComponentBase` 的 `GetIndexMap` 與 `IndexChanged` 分開描述：對照表能存原始 CAD 索引與 `SpecialPointIndex` 的標記（CAD 點的偏移生成點 −2、CAM 點封閉輪廓結尾的 −1，CAD 點沒有 −1）；`IndexChanged` 送出無對照表時的點清單位置，或有對照表時的原始 CAD 索引與 −1，生成點不送出（REV-39、REV-49）；`SelectWireComponent.SelectDone` 寫明有選邊即交給 `DataManager.AddPath` 並結束，逐組驗證、不保證有新增（REV-40）。
   7. 刪除孤立的 `Language/EditDialogBase_*.xml`（四種語系）：`EditDialogBase` 已隨 SPEC-13 刪除，沒有程式讀取；`CopyRef.bat` 以整個資料夾同步語系檔，csproj 與建置腳本都沒有逐檔列出，不需修改（Spec 第 3 節）。
   8. `MyCAM.Editor` 命名空間的公開型別改為 `internal`（SPEC-46，REV-21，DEC-54）：`MyCAM/Editor/**` 的 35 個頂層型別（`ActionDialogBase`、`FormBase`、`CNCDlg`、`GlassDXFImportDlg` 與其他 dialog、dialog 的參數型別、`PathEditAction` 的 `RefCoordinateType`、`PathEditData`、`MarkerRenderer.cs` 的 7 個型別），以及宣告在 `MyCAM.Editor.Dialog` 的 `MyCAM/CNC/ConnectDlg`。外層改為 `internal` 後巢狀的 `PathCompensateDlg.CompensationData` 不再對外可見，不另改；Editor 以外的型別不需連帶調整（建置沒有可存取性不一致）。
   9. 轉出 NC 改用進度條（SPEC-47，REV-11，DEC-55）：`CAMEditor.ConvertNCAsync` 拆出 `AskNCFilePath` 與 `ExportAndTransmitNCAsync`，存檔確認後以 `LoadingBarManager.ShowNCExport` 顯示進度條並在 `finally` 釋放，結果訊息在釋放後顯示；`LoadingWorkflow.NCExport`、三個 `LoadingStep` 與 `LoadingHelper` 的定義與預設文字，`LoadingProgress` 語系檔四種語系新增 4 個鍵；`StartupForm.m_tsbConvertNC_Click` 刪除按鈕 `Enabled` 的切換。
2. 測試：`EditorActionCheck` 新增 7 個案例（第 1.4 節 TEST-2、TEST-5、TEST-6、TEST-9 的備註）；另新增 2 個：`ArchitectureCases` 的「editor types are not public」（TEST-1 通過條件第 5 項）、`HandshakeCases` 的「converting NC holds the main window under a loading bar」（TEST-10），`ModalDialog` 新增在存檔對話框填入檔名並確認的方法。第 4 回合新增 6 個：`ActionFlowCases` 的「a failing clean-up and a failing close still end the action」（TEST-2）、`PathTargetCases` 的孔姿態改角度不通知（TEST-5）、`HandshakeCases` 的讀檔、存檔與存檔取消 3 個（TEST-10，取代 TEST-21 的讀檔與存檔列）、新檔 `LanguageCases` 的客製語系檔名（TEST-17）；轉出 NC 進度條案例改為取回 Task 結果、檢查 NC 檔與結果訊息，期限在開存檔對話框前開始（REV-36、REV-37）；`Reflect` 新增 `SetField`（存檔案例還原主視窗標題用的欄位）。第 5 回合新增 1 個：`PointEditCases` 的微連長度跨路徑沿用（TEST-6，DEC-57，REV-50）；改強既有案例：語系案例以 `FileMode.CreateNew` 取得客製檔、只刪除本次建立的檔案，並與產品語系檔的字串完整比對（REV-43、REV-44）；`End` 雙重失敗案例斷言收到關閉 dialog 的例外（REV-45）；讀存檔案例在 Action 開始通知時即訂閱 `ActionCompleted`，存檔取消案例分別斷言取消後、讀檔開始前與再呼叫 `End` 後的結束與完成次數（REV-46）；轉出 NC 案例辨認並計數結果訊息框，其他對話框判失敗，`ModalDialog` 新增以標題與訊息辨認訊息框的方法（REV-47）；存檔案例的 UI 還原放在不依賴刪檔的 `finally`，刪檔失敗記入失敗訊息（REV-48）。
3. 指引：
   1. `editor-action.md` 第 13 節特例加入入口刷新：孔姿態的寫入讓路徑成為或不再是孔姿態時通知 Editor，只改角度不通知；理由只寫兩種姿態互斥，不寫其他 Action 的通則，因為標準圖元等其他 Action 寫入的資料也會改變入口條件（REV-38）；結尾由「唯一的特例」改為「這三條只適用於這兩種姿態」（SPEC-34、SPEC-36）。
   2. `editor-action.md` 第 1 節基底表的直接繼承由「不依選取」改為「不隨選取改變對象；需要時自行讀取選取」：模型縫補與路徑排序都會讀選取，原措辭與程式不符（SPEC-1）。
   3. `Tools/EditorActionCheck/README.md` 刪除共用部件表、案例檔案表只留主題與 TEST 對照：檔案用途看程式即可得知，重列容易與程式不同步。案例檔案表加 `LanguageCases.cs`（TEST-17），第 3 節加會寫入檔案的案例與清除方式。
4. 議題文件：補記 DEC-57（微連長度欄是工具參數，跨路徑沿用），`Spec.md` 第 1.3 節微連一項引用，Release Note 第 5 項提醒長度欄沿用；SPEC-3 寫明 `End` 的例外契約（REV-45、REV-50）。

#### TEST-21 發現的選取問題 `STEP-15`

1. 程式：
   1. 路徑點點歪不清空（DEC-58）：`SelectionConstraint` 新增 `HasHostShape`（帶有宿主圖形判斷即為真）；`SelectObjectComponent.SyncSelectionFromView` 新增掛點 `IsMissKept`，預設為否；`SelectPathComponent` 覆寫為限制帶有宿主圖形且點選沒有命中任何路徑時保留選取。路徑點沒有展開時（起點自動、G 碼不在「控制點」、選了多條）`PointEditActionBase` 不帶宿主圖形，照常清空。
   2. 重畫不重建（DEC-59）：`CAMEditor` 新增 `SyncPathList`（`SyncPaths`、`SyncPathTree`、展開 tree），只在 `EditStart`、清單異動與整份替換時呼叫，之後照舊以 `SetSelectedIDs` 同步選取；`ShowAllCAMData` 只重畫。排序經 `PathListChanged` 的重排重建 tree，旗標仍由 `PathOrderAction` 在每次排序後重標、結束時清除。
   3. Action 結束後重新映射選取（DEC-59）：`EditorBase.OnEditActionEnd` 在共用選取仍運作時以目前選取呼叫 `SetSelectedIDs`（內容不變，不發選取改變），恢復畫布的選取顯示：飛邊姿態 `ErasePath`／`DisplayPath` 後重新顯示的路徑不帶選取，路徑點選取元件（`IndexSelectComponentBase`）開始與結束時清除畫布選取；共用選取停止過的 Action 由重新啟動時映射，不重複。
2. 測試：`PointEditCases` 的畫布點選案例改為點路徑點、零件、空白處都保留選取與路徑點，點另一條路徑時改選，tree 取消選取時清空（TEST-6）；`SelectionStateCases` 新增各 Action 結束後與「優化軸向」、加工/不加工之後 tree 與畫布的選取顯示（TEST-7），tree 只計仍在 tree 上的選中節點，因為重建後 `MultiSelectTreeView.SelectedNodes` 仍留著已移除的舊節點。
3. 指引：`editor-action.md` 第 7 節第 4 項加點空白處與零件不改變共用選取；第 10 節第 1.2 項的「不設例外」改指向新增的第 3 項（路徑點點歪不清空），新增第 4 項（tree 與畫布路徑清單只在清單改變時重建、Action 結束時重新映射選取）（SPEC-36）。
4. 議題文件：`Goal.md` 第 1.9 節補 `ShowAllCAMData` 重建 tree 與飛邊姿態隱藏路徑的現況；`Spec.md` 第 1.3 節第 3 項加例外指引、新增第 6、7 項，SPEC-6、SPEC-22、SPEC-23 依 DEC-58、DEC-59 修改；TEST-6、TEST-7 的方法與通過條件、TEST-21 新增兩列；Release Note 新增兩項。

## 3. 對照

| SPEC | TEST | STEP |
| --- | --- | --- |
| SPEC-1 主軸依操作對象繼承 | TEST-1 | STEP-2、STEP-14 |
| SPEC-2 `IEditorAction` | TEST-1、TEST-2 | STEP-2 |
| SPEC-3 `EditActionBase` | TEST-1、TEST-2 | STEP-2、STEP-13、STEP-14 |
| SPEC-4 `EditorContext` | TEST-1 | STEP-2、STEP-13 |
| SPEC-5 `PathTargetActionBase` | TEST-4、TEST-5、TEST-6 | STEP-7、STEP-14 |
| SPEC-6 `PointEditActionBase` | TEST-6、TEST-21 | STEP-8、STEP-15 |
| SPEC-7 `FeaturePickActionBase` | TEST-2、TEST-7、TEST-21 | STEP-9 |
| SPEC-8 歸屬 | TEST-1 | STEP-7、STEP-8、STEP-9、STEP-10、STEP-13 |
| SPEC-9 進入 Action 的單一流程 | TEST-2 | STEP-3 |
| SPEC-10 one shot 入口 | TEST-2、TEST-7 | STEP-3 |
| SPEC-11 移除禁用主視窗 | TEST-10、TEST-14 | STEP-4 |
| SPEC-12 事件交握 | TEST-2 | STEP-2、STEP-7～STEP-10 |
| SPEC-13 `ActionDialogBase` | TEST-2、TEST-14、TEST-17 | STEP-2、STEP-11、STEP-14 |
| SPEC-14 置中顯示 | TEST-13、TEST-21 | STEP-2、STEP-9、STEP-10 |
| SPEC-15 按鈕 | TEST-3、TEST-17、TEST-21 | STEP-2、STEP-7～STEP-10 |
| SPEC-16 選取元件與 Action 分開 | TEST-1、TEST-14 | STEP-3 |
| SPEC-17 共用的啟停與輸入掛接 | TEST-15 | STEP-2、STEP-3、STEP-9 |
| SPEC-18 對象條件單一來源 | TEST-5 | STEP-4、STEP-7、STEP-8 |
| SPEC-19 入口使能 | TEST-5 | STEP-4 |
| SPEC-20 CAD 入口 | TEST-5 | STEP-4 |
| SPEC-21 共用選取由 Editor 擁有 | TEST-7、TEST-14 | STEP-3 |
| SPEC-22 選取限制 | TEST-5、TEST-6、TEST-21 | STEP-3、STEP-11、STEP-15 |
| SPEC-23 清單異動時的選取 | TEST-6、TEST-7、TEST-9、TEST-21 | STEP-5、STEP-14、STEP-15 |
| SPEC-24 tree 禁用 | TEST-7、TEST-14 | STEP-3、STEP-7、STEP-9 |
| SPEC-25 Editor 對主視窗的事件 | TEST-10 | STEP-4 |
| SPEC-26 三點校正 | TEST-10、TEST-14 | STEP-4、STEP-9 |
| SPEC-27 第二層功能條殘留 | TEST-14 | STEP-4 |
| SPEC-28 重複程式整合 | TEST-15 | STEP-2～STEP-11 |
| SPEC-29 移除 CalibrationREFAction | TEST-14、TEST-17 | STEP-11 |
| SPEC-30 路徑排序 | TEST-9、TEST-14、TEST-17、TEST-21 | STEP-10、STEP-11、STEP-14 |
| SPEC-31 無明確結束點的資料生效 | TEST-3、TEST-4、TEST-11、TEST-20 | STEP-7、STEP-10 |
| SPEC-32 快取預覽的 Action 結束時套用 | TEST-3、TEST-21 | STEP-9 |
| SPEC-33 有明確結束點的 Action | TEST-3 | STEP-9、STEP-10 |
| SPEC-34 飛邊姿態特例 | TEST-3、TEST-5、TEST-21 | STEP-8、STEP-14 |
| SPEC-35 尺寸補償的非封閉支援 | TEST-12、TEST-21 | STEP-6、STEP-7 |
| SPEC-36 Action 架構規範 | TEST-16 | STEP-12、STEP-13、STEP-14、STEP-15 |
| SPEC-37 UI 風格規範 | TEST-16 | STEP-12 |
| SPEC-38 選取從 Action 變成基底元件 | TEST-1 | STEP-3 |
| SPEC-39 測試工具 | TEST-11、TEST-12、TEST-13、TEST-18、TEST-19 | STEP-1、STEP-2、STEP-6、STEP-7、STEP-12、STEP-14 |
| SPEC-40 程式回填 | TEST-8 | STEP-2、STEP-7、STEP-8、STEP-9 |
| SPEC-41 檢查表 | TEST-16 | STEP-12 |
| SPEC-42 單一事件 | TEST-6、TEST-14 | STEP-5 |
| SPEC-43 異動範圍與組合操作 | TEST-6、TEST-14 | STEP-5 |
| SPEC-44 Editor 的反應 | TEST-6、TEST-14、TEST-21 | STEP-5、STEP-13 |
| SPEC-45 資料只回報事實 | TEST-6、TEST-16 | STEP-5、STEP-12 |
| SPEC-46 Editor 型別一律 internal | TEST-1、TEST-13 | STEP-14 |
| SPEC-47 轉出 NC 的進度條 | TEST-10、TEST-17、TEST-21 | STEP-14 |
