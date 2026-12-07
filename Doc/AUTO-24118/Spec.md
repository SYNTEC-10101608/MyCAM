# 議題規格

本文件供規格審查：只讀本文件即可掌握完成後的樣子；與需求的對照見第 4 節，決策的考量見 [Discussion.md](Discussion.md)。

本議題整體屬於常駐重點對象清單第 3 類（實作架構異動：Editor、Action、Dialog 基底與 `DataManager` 路徑清單事件的介面、權責與資料流都會改變），第 2 節所有 SPEC 均**需人工確認**；個別項目另有理由時再標記。

## 1. 操作規格

### 1.1 Action 的結束方式

| 情境 | 有 dialog | 沒有 dialog |
| --- | --- | --- |
| 自主中斷 | 關閉 dialog；畫布 Esc 不結束 | 在畫布按 Esc |
| 有明確結束點的流程走完 | 自動結束並關閉 dialog | 自動結束 |
| 再按同一入口 | dialog 帶到前景，不結束 | 無動作 |
| 按其他入口（插斷） | 選取通過該入口的驗證才先結束目前 Action 再進入；不通過只提示 | 同左 |
| 按 one shot 入口（含 Delete 鍵） | 先結束目前 Action 再執行 | 同左 |

1. 插斷沒有例外，工藝圖層、加工/不加工也先結束目前 Action（DEC-14）。
2. 主視窗在 Action 執行中不禁用功能列與模式選單。

### 1.2 中斷時的資料結果

| 類別 | 功能 | 被中斷或關閉時 |
| --- | --- | --- |
| 有明確結束點 | 模型縫補、特徵點、兩點連線、夾具設計、三點轉換、新增路徑、三點校正 | 不寫入，流程走完才生效 |
| 無明確結束點 | 其餘所有 Action | 保留最後狀態，每次編輯即生效 |

1. 無明確結束點的 dialog 刪除「確認」「取消」，改為「完成」，與關閉相同（DEC-35）；需要使用者觸發的計算（如「套用」「分割」「自動識別」）是一般編輯，按下即生效、不結束。
2. 軸向轉換以畫面快取預覽，任何方式結束都寫入累積的轉換；工件對齊按「套用」即寫入。
3. 夾具設計、三點校正分階段生效（DEC-52）：夾具「生成」即加入工件；三點校正按「完成」才儲存，關閉不儲存。
4. 飛邊姿態結束或換路徑時，沒有控制點的路徑恢復孔姿態資料：這是兩種姿態互斥的資料規則，不是取消還原（DEC-10）。

### 1.3 選取

1. 路徑在 tree 與畫布的選取，任何 Action 執行中都可操作；只有在零件上選特徵或操作操縱器的 Action 禁用 tree（DEC-5、DEC-32、DEC-42）。
2. 選取改變時，Action 以新選取為對象，dialog 重新顯示代表值，不寫入資料（DEC-40）。
3. 選取變空時 Action 不結束，dialog 停用並提示「請選擇路徑」，不保留原對象；重新選取後恢復（DEC-22）。微連的長度欄是工具參數，不隨選取重設（DEC-57）。
4. 路徑點 Action 展開路徑點時，正在編輯的路徑在畫布點不到；點到空白處或零件不清空選取，要清空改在 tree 取消（DEC-58）。
5. Action 不改變選中路徑；路徑清單異動時由 Editor 調整：刪除移出、取代者接續（單選功能取第一條）、新增不選、重排不變、讀專案檔清空（DEC-18、DEC-43）。
6. Action 結束後，選中的路徑在 tree 與畫布上仍顯示選中（DEC-59）。

### 1.4 多選參數

多選寫入分四類（DEC-36）；新增或修改支援多選的功能時先歸入其中一類，無法歸類時提出討論。

| 類別 | 功能 | dialog 顯示 | 寫入 |
| --- | --- | --- | --- |
| 整組覆寫 | 引線、過切、空移、標準圖元 | 一致時顯示該值，否則顯示預設值 | 第一次修改即以整組參數寫入所有選中路徑（DEC-30） |
| 增量 | 尺寸補償、位置補償 | 增量從 0 開始 | 各路徑「基準＋增量」，基準為進入或選取改變時的值 |
| 逐欄位 | 孔姿態 | 沿用現況 | 只寫入修改的欄位 |
| 操作型 | 飛行切割、起點自動、G 碼非控制點、標準圖元自動辨識 | 依功能 | 按下操作即對每條路徑各自計算 |

### 1.5 功能的對象條件

選取含不合理對象時入口停用；沒有選取時可進入，dialog 停用並提示（DEC-31）；單選功能選了多條時入口可按，按下只提示不進入（DEC-21）。

| 功能 | 選取模式 | 不合理對象 |
| --- | --- | --- |
| 刪除路徑、工藝圖層、加工/不加工 | 多 | 無 |
| 方向 | 多 | 標準圖元、飛切 |
| 姿態反向 | 多 | 標準圖元 |
| 起點 | 自動多、手動單 | 非封閉、飛切 |
| 引線、過切、標準圖元 | 多 | 非封閉、飛切 |
| 飛行切割、孔姿態 | 多 | 非封閉、標準圖元 |
| 飛邊姿態 | 單 | 標準圖元、飛切、已設孔姿態的路徑（DEC-10） |
| 微連、R 角、輪廓編輯、分割路徑 | 單 | 標準圖元、飛切 |
| G 碼 | 控制點單、非控制點多 | 標準圖元、飛切 |
| 空移、位置補償、尺寸補償 | 多 | 無（尺寸補償支援非封閉，DEC-13） |
| 進入/退出、優化軸向、轉出 NC、路徑排序 | 無 | — |

1. 起點、G 碼可從單選切到多選；選了多條時不可切回單選。
2. 飛邊姿態與孔姿態互斥是唯一的規則特例（DEC-10，整合見 TODO-2）。

### 1.6 路徑排序

手動排序與自動排序合併為一個「路徑排序」Action，無明確結束點（DEC-14、DEC-33）。

1. 手動區（單選）：上移、下移、置頂；以旗標連續插入（雙擊設旗標，Enter 插入）。
2. 自動區：最短路徑（以旗標路徑為起點，DEC-34）、圓筒直排、圓筒橫排；「套用」後不結束，路徑少於 2 條時停用。
3. 排序不改變選取；結束時順序有變才做一次軸向優化。

### 1.7 轉出 NC

確認存檔後顯示進度條（產生、傳輸、指定加工檔三階段），期間主視窗停用，結束後顯示結果訊息（DEC-55）。

## 2. 實作規格

### 2.1 架構總覽

```text
Action（使用者功能，實作 IEditorAction）
EditActionBase(EditorContext)        生命週期、防重入、持有 dialog
├─ PathTargetActionBase              以選中路徑為對象
│  └─ PointEditActionBase            單一路徑＋路徑點
├─ FeaturePickActionBase             在零件上選特徵或操縱器
└─ （直接繼承）                      不隨選取改變對象

選取元件（不是 Action，由 Editor 或宿主 Action 啟停）
SelectionComponentBase → 路徑、零件、路徑點、面、線的選取

組合部件
ViewerInputHook（畫布與 tree 輸入）、ActionDialogBase（dialog 行為基底）
```

1. **主軸依操作對象繼承**：有無 dialog、是否收畫布輸入以組合處理；有無明確結束點由 Action 自己決定，不進基底。`SPEC-1`
2. **架構認知的重大異動：選取是元件，不是 Action**。現況選路徑、選零件是 Editor 閒置時的預設 Action；重整後是由 Editor 或宿主 Action 啟停的選取元件，「Action」只指使用者看得到的功能（DEC-26、DEC-28）。`SPEC-38`
3. **架構認知的重大異動：資料只回報事實，反應由 Editor 決定**。`DataManager` 是路徑清單異動唯一的通知來源，同步畫面、調整選取、IK 優化都由 Editor 依事件決定（DEC-43）。`SPEC-45`
4. **Editor 型別一律 internal**（DEC-54）。`SPEC-46`

### 2.2 Action 基底

1. **`IEditorAction`**：新增 `Activate`（再按同一入口）與 `UsesPathSelection`（為假時 Editor 停止共用選取並禁用 tree）。`SPEC-2`
2. **`EditActionBase`**：`End` 只執行一次，清理失敗時仍關閉 dialog 並發出結束通知；持有至多一個 dialog。`SPEC-3`
3. **`EditorContext`**：所有 Action 以 `( EditorContext, 專屬參數 )` 建構，Editor 資源與 dialog owner 由它提供，不引用主視窗（DEC-25、DEC-53）。`SPEC-4`
4. **`PathTargetActionBase`**：依 `CAMActionRule` 套用選取限制；對象取自目前選取，選取改變與變空各有一個掛點；提供單選/多選切換與 `PathDataChanged`（DEC-22、DEC-51）。`SPEC-5`
5. **`PointEditActionBase`**：對象為單一路徑時建立路徑點選取元件並讓該路徑在畫布點不到，對象改變時重建、清空時銷毀（DEC-58）。`SPEC-6`
6. **`FeaturePickActionBase`**：`UsesPathSelection` 為假；沒有 dialog 時 Esc 結束。`SPEC-7`
7. **歸屬**：`PathTargetActionBase` 為引線、過切、空移、尺寸補償、位置補償、標準圖元、飛行切割、孔姿態；`PointEditActionBase` 為微連、R 角、輪廓編輯、飛邊姿態、分割路徑、起點、G 碼；`FeaturePickActionBase` 為特徵點、兩點連線、建特徵點、三點轉換、軸向轉換、工件對齊、量測、新增路徑、夾具設計、三點校正；其餘直接繼承。`SPEC-8`

### 2.3 Editor 流程

1. **進入 Action 的單一流程**：同類 Action 呼叫 `Activate`，否則結束目前 Action、依 `UsesPathSelection` 啟停共用選取，再啟動新 Action（DEC-16）。`SPEC-9`
2. **one shot 入口**：先結束目前 Action 再執行，沒有例外。`SPEC-10`
3. **移除禁用主視窗**。`SPEC-11`

### 2.4 Dialog 基底與交握

1. **事件交握**：dialog → Action 只發事件，Action → dialog 只呼叫方法；dialog 不改資料、不自己關閉、不向 Action 查詢（DEC-23）。`SPEC-12`
2. **`ActionDialogBase`**：取代 `EditDialogBase<T>`；使用者關閉時取消關閉並發出 `CloseRequested`，由 Action 決定；提供 `SetEditEnabled` 停用編輯並提示。`SPEC-13`
3. **置中顯示**：保留首次載入與每次顯示置中（DEC-24）。`SPEC-14`
4. **按鈕**：無明確結束點以「完成」結束；有明確結束點以「完成」或流程的功能按鈕為完成點（DEC-9、DEC-35、DEC-52）。「完成」為 `CommonUI` 共用按鈕文字（DEC-41）。**需人工確認**：UI 操作規格變更、`CommonUI` 共用列舉新增值。`SPEC-15`
5. **程式回填**：回填包在 `BeginFill()` 範圍內不發事件，數值框另以 `SilentSetValue` 設定（防抖延遲會漏擋）；回填時機只有初始化、dialog 編輯的連動、畫布操作的結果三種；各 dialog 的自訂旗標改用範圍（DEC-40、DEC-50）。`SPEC-40`

### 2.5 選取元件與輸入

1. **選取元件**：選取類 Action 改名為 `…Component`，不實作 `IEditorAction`（DEC-26）。`SPEC-16`
2. **輸入掛接**：畫布與 tree 鍵盤事件的掛接集中到 `ViewerInputHook`。`SPEC-17`

### 2.6 入口條件

1. **對象條件單一來源**：`CAMActionRule` 定義第 1.5 節的表，入口使能、入口驗證、選取限制都由它推得。`SPEC-18`
2. **入口使能**：Editor 以 `EntryEnableChanged` 通知主視窗，取代 `EditableInfo` 等事件，並修正現況遇非封閉即 `break` 的錯誤（DEC-21、DEC-31）。`SPEC-19`
3. **CAD 入口**：模型縫補需選中零件，其餘有零件即可用。`SPEC-20`

### 2.7 選取控制層

1. **共用選取由 Editor 擁有**：閒置時運作；`UsesPathSelection` 為真的 Action 期間持續運作，為假時停止（DEC-28、DEC-48）。`SPEC-21`
2. **選取限制**：`ApplyConstraint( SelectionConstraint )` 限制可選路徑、單選與畫布不可點的路徑，釋放即還原，不改變選中路徑；帶有宿主圖形（路徑點）時，點到空白處或零件不改變選取（DEC-58）。`SPEC-22`
3. **選取的調整與顯示**：清單異動時 Editor 依第 1.3 節第 5 項調整選取（DEC-18、DEC-43）；tree 與畫布路徑清單只在清單改變時重建，只重畫時不重建；Action 結束時重新映射一次選取的顯示（DEC-59）。`SPEC-23`
4. **tree 禁用**：只由 Editor 依 `UsesPathSelection` 設定；模擬維持現狀（DEC-15、DEC-32）。`SPEC-24`

### 2.8 主視窗交握

1. **狀態事件**：Editor 對主視窗只保留 `ActionStatusChanged`、`EntryEnableChanged` 與檔案匯入事件，主視窗以對照表取代 `switch`。`SPEC-25`
2. **三點校正**：不再接收主視窗控制項。`SPEC-26`
3. **刪除第二層功能條殘留**。`SPEC-27`
4. **轉出 NC 的進度條**（第 1.7 節，DEC-55）。**需人工確認**：擴大範圍的新使用者行為，人已同意。`SPEC-47`

### 2.9 重複程式整合

1. 行為完全相同的重複程式整合到基底、`CAMActionRule` 或 `ViewerInputHook`，行為有差異者保留；渲染暫停與恢復另立議題（DEC-27、DEC-29）。`SPEC-28`

### 2.10 Action 調整

1. **移除 `CalibrationREFAction`**（DEC-4）。`SPEC-29`
2. **路徑排序**：兩個排序 Action 與入口合併為 `PathOrderAction`（第 1.6 節）。**需人工確認**：兩個入口合併。`SPEC-30`
3. **無明確結束點的資料生效**：參數事件即寫入，多選依第 1.4 節（DEC-9、DEC-36）。`SPEC-31`
4. **快取預覽結束時套用**：軸向轉換結束時寫入累積轉換，單位矩陣時略過；工件對齊改為「套用」。`SPEC-32`
5. **有明確結束點**：流程走完才寫入，中斷時清除預覽（DEC-52）。`SPEC-33`
6. **飛邊姿態特例**：保留第 1.5 節第 2 項的特例；孔姿態改變路徑是否為孔姿態時通知 Editor 刷新入口（DEC-10）。`SPEC-34`

### 2.11 尺寸補償的非封閉支援

1. `ContourOffsetHelper` 支援非封閉輪廓：端點沿切線法向偏移，不延伸、不補角（DEC-13、DEC-20）。`SPEC-35`

### 2.12 規範

1. **Action 架構規範**：新增 `coding/editor-action.md`，只寫重構後仍需文件才能理解的規則，兩項認知異動與飛邊姿態特例各為一節（DEC-7）。**需人工確認**：新增規範。`SPEC-36`
2. **UI 風格規範**：`ui-style.md` 的行為基底改為 `ActionDialogBase`，共用按鈕文字加「完成」（DEC-41）。**需人工確認**：異動現有規範。`SPEC-37`
3. **檢查表**：修改 `MyCAM/Editor/**` 時執行 `EditorActionCheck`（DEC-38）。**需人工確認**：異動現有規範。`SPEC-41`

### 2.13 測試工具

1. 新增長期性自動測試工具 `EditorActionCheck`；`ContourCompensationCheck` 碰到 Action 的案例移入新工具，並新增非封閉補償案例；UICheck 改認 `ActionDialogBase`；兩個工具以 `InternalsVisibleTo` 存取內部型別（DEC-38、DEC-39、DEC-47）。**需人工確認**：新增與異動測試工具。`SPEC-39`

### 2.14 路徑清單異動

本節的認知異動見 SPEC-45。

1. **單一事件**：`DataManager.PathListChanged( PathListChange )` 回報新增、移除、取代（含接續順序）、重排與整份替換；刪除安靜版參數（DEC-43）。`SPEC-42`
2. **異動範圍**：一次操作包在 `BeginPathListChange()` 內，只發一次淨變化；取代關係只由 `DataManager` 的組合操作記錄，呼叫端不代發事件（DEC-43、DEC-49）。`SPEC-43`
3. **Editor 的反應**：`CAMEditor` 依事件同步畫面、清除渲染資料、調整選取，含新增、移除或取代時做 IK 優化；刪除 `DataManager.NeedOptimizedIK`（DEC-44、DEC-45）。`SPEC-44`

## 3. 相容性異動

輸入：

1. **專案檔、機構檔、後處理配置、`AppSetting.xml`**：不變；既有專案轉出的 NC 不變（TEST-20）。
2. **語系檔**：排序、校正參考點與 `EditDialogBase` 的語系檔刪除；新增 `PathOrderAction`、`PathOrderDlg`、`PathTargetActionBase`；選面、選線、選路徑的語系檔改名為 `*Component`，用舊檔名的客製檔不再生效，產品不提供轉換（DEC-56）；部分鍵刪除或改用共用字串，客製檔中多出的鍵不影響執行。四種語系異動相同，逐檔清單以 `git diff` 為準。

輸出：無。

## 4. REQ 對照

| REQ | SPEC |
| --- | --- |
| REQ-1 自主中斷統一 | SPEC-2、SPEC-3、SPEC-7、SPEC-9、SPEC-12、SPEC-13 |
| REQ-2 插斷統一 | SPEC-9、SPEC-10、SPEC-11、SPEC-30 |
| REQ-3 中斷時的資料行為 | SPEC-15、SPEC-31、SPEC-32、SPEC-33、SPEC-34 |
| REQ-4 入口使能與對象封鎖 | SPEC-5、SPEC-18、SPEC-19、SPEC-20、SPEC-22 |
| REQ-5 單選/多選切換 | SPEC-5、SPEC-18、SPEC-22 |
| REQ-6 選取控制層 | SPEC-5、SPEC-6、SPEC-16、SPEC-17、SPEC-21、SPEC-22、SPEC-23、SPEC-24 |
| REQ-7 多選參數代表值 | SPEC-5、SPEC-31 |
| REQ-8 Action 與主視窗解耦合 | SPEC-4、SPEC-11、SPEC-25、SPEC-26、SPEC-27、SPEC-29、SPEC-47 |
| REQ-9 功能操作規格 | SPEC-8、SPEC-18、SPEC-34、SPEC-35 |
| REQ-10 Action 架構規範 | SPEC-36、SPEC-37 |
| REQ-11 基底整合與重複程式整合 | SPEC-1～SPEC-8、SPEC-13、SPEC-16、SPEC-17、SPEC-28、SPEC-38、SPEC-46 |
| REQ-12 Dialog 程式回填 | SPEC-15、SPEC-36、SPEC-40 |
| REQ-13 Action 行為的自動測試 | SPEC-39、SPEC-41 |
| REQ-14 路徑清單異動的通知 | SPEC-23、SPEC-36、SPEC-42、SPEC-43、SPEC-44、SPEC-45 |
