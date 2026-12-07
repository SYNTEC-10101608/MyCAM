# 議題規劃

本文件供規劃審查：只讀本文件即可掌握怎麼驗證、怎麼施工；與規格的對照見第 3 節，規格見 [Spec.md](Spec.md)。

本議題整體屬於常駐重點對象清單第 3 類（實作架構異動），所有 TEST、STEP 均**需人工確認**；新增與異動測試工具另屬第 1 類，已於規格審查確認（SPEC-39、SPEC-41）。

## 1. 測試

### 1.1 怎樣算測過

1. 檢查表的必跑檢查全部通過：Debug、Release 建置；UICheck 靜態與 `runtime`；四種語系同步；GuidelineCheck；本議題新增的 `EditorActionCheck`。
2. 每個 TEST 都有最終一次的執行結果（第 1.4 節）。
3. 六類測試條件：

   | 條件 | 本議題的意義 | TEST |
   | --- | --- | --- |
   | 合理輸入 | 從入口進入、編輯、關閉、插斷 | TEST-2～TEST-10 |
   | 不合理輸入 | 選中不合理路徑；單選功能選多條；有 dialog 時按 Esc；補償讓幾何失效 | TEST-2、TEST-5、TEST-11 |
   | 邊界 | 選取 0、1、2 條；排序最前最後與少於 2 條；軸向轉換為單位矩陣 | TEST-3、TEST-5、TEST-6、TEST-9 |
   | 空值 | 沒有選取進入、選取變空再選回；沒有零件時的 CAD 入口 | TEST-2、TEST-5、TEST-6 |
   | 例外與錯誤處理 | `End` 重複呼叫與清理失敗；補償失敗整批拒絕；防抖延遲的回填事件；非同步轉出 NC | TEST-2、TEST-8、TEST-10、TEST-11 |
   | 資源釋放 | 結束後 dialog、事件、選取限制、路徑點選取、tree、進度條都已釋放或恢復 | TEST-2、TEST-6、TEST-7、TEST-9、TEST-10 |

### 1.2 長期性測試

修改 `MyCAM/Editor/**` 時都要執行。TEST-1～TEST-11 是新工具 `Tools/EditorActionCheck` 的案例群組：在隱藏桌面建立主視窗，放入五類測試路徑（封閉、非封閉、標準圖元、飛切、已設孔姿態），驅動入口、選取與 dialog 事件後檢查狀態與資料。

| TEST | 加入的規則 | 規則所在 |
| --- | --- | --- |
| TEST-1 | 基底歸屬、選取元件不是 Action、建構子與 owner、Editor 型別不公開 | `editor-action.md`；`EditorActionCheck` |
| TEST-2 | 結束方式與插斷 | 同上 |
| TEST-3 | 有無明確結束點決定資料生效 | 同上 |
| TEST-4 | 多選寫入的四種類別 | 同上 |
| TEST-5 | 入口使能與對象條件單一來源 | 同上 |
| TEST-6 | 選取只由 tree 與畫布改變；清單異動以單一事件回報，Editor 依事件調整選取 | 同上 |
| TEST-7 | tree 禁用與共用選取的啟停與顯示 | 同上 |
| TEST-8 | dialog 程式回填不發事件 | 同上 |
| TEST-9 | 路徑排序 | `EditorActionCheck` |
| TEST-10 | Editor 與主視窗只以狀態事件交握 | `editor-action.md`；`EditorActionCheck` |
| TEST-11 | 補償失效時整批拒絕 | `EditorActionCheck` |
| TEST-12 | 非封閉尺寸補償的演算法 | `ContourCompensationCheck` |
| TEST-13 | UICheck 把 `ActionDialogBase` 的子類視為 dialog | `Tools/UICheck/` |

#### 架構規則 `TEST-1`

1. **方法**：以反射檢查所有 Action、選取元件與 `MyCAM.Editor` 的型別。
2. **通過條件**：基底符合 SPEC-8；建構子第一個參數為 `EditorContext`、不帶路徑；選取元件不是 Action；Action 與 dialog 不引用主視窗、不設定 tree 的 `Enabled`、不改選取；Editor 型別對組件外不可見。

#### 結束方式與插斷 `TEST-2`

1. **方法**：每個 Action 分別以關閉、「完成」、Esc、再按同一入口、其他入口、one shot 入口結束；另測 `End` 重複呼叫與清理失敗。
2. **通過條件**：符合 Spec 第 1.1 節；`End` 只執行一次；結束後 dialog 已釋放，不再收到任何事件。

#### 資料生效 `TEST-3`

1. **方法**：修改參數後以各種方式結束並讀資料；有明確結束點者中途結束；軸向轉換、工件對齊、飛邊姿態另測。
2. **通過條件**：符合 Spec 第 1.2 節。

#### 多選寫入 `TEST-4`

1. **方法**：各類別選參數一致與不一致的兩條路徑，讀顯示值、修改、換選取。
2. **通過條件**：符合 Spec 第 1.4 節。

#### 入口使能與對象條件 `TEST-5`

1. **方法**：對五類路徑的各種選取記錄入口使能；空選取與多選按入口；進入後嘗試選不合理路徑；CAD 入口。
2. **通過條件**：符合 Spec 第 1.5 節，`CAMActionRule` 與表一致。

#### 選取規則與路徑清單異動 `TEST-6`

1. **方法**：Action 中換選取、清空、選回；路徑點 Action 在畫布點路徑點、零件、空白處與另一條路徑（DEC-58）；各種清單異動（刪除、飛切建立與解除、回滾、分割、新增、排序、讀檔、CAD 模式下的匯入）。
2. **通過條件**：符合 Spec 第 1.3 節；每次操作只發一次事件，內容等於淨變化；tree 與畫面和資料一致。

#### tree 與共用選取 `TEST-7`

1. **方法**：閒置、各 Action 中與結束後，檢查 tree、共用選取與鍵盤操作；各 Action 結束後與重畫全部路徑的 one shot 之後比對 tree 與畫布顯示的選取（DEC-59）。
2. **通過條件**：只有 `UsesPathSelection` 為假的 Action 停用 tree 與共用選取，結束後恢復；tree 與畫布顯示的選取等於選取集合。

#### dialog 回填 `TEST-8`

1. **方法**：依三種回填時機觸發回填並等過防抖延遲，最後模擬一次使用者修改。
2. **通過條件**：回填不發參數事件、資料不變；使用者修改發一次。

#### 路徑排序 `TEST-9`

1. **方法**：手動、旗標插入、三種自動排序、只有 1 條路徑、多選與空選取時操作。
2. **通過條件**：符合 Spec 第 1.6 節。

#### 主視窗交握 `TEST-10`

1. **方法**：進入與結束各 Action 時讀狀態事件與主視窗；三點校正；Action 中轉出 NC；讀檔、存檔與存檔取消。
2. **通過條件**：狀態事件各一次，主視窗不被禁用；轉出 NC 時進度條期間主視窗停用，結束後恢復並顯示結果；讀存檔的開始、結束、完成各一次。

#### 補償失效整批拒絕 `TEST-11`

1. **方法**：從尺寸補償入口選含失效路徑的批次再修改參數（自 `ContourCompensationCheck` 移入）。
2. **通過條件**：整批拒絕並寫 log，資料不變，dialog 退回上一次被接受的值。

#### 非封閉尺寸補償 `TEST-12`

1. **方法**：直線、折線、含圓弧的非封閉輪廓做正負補償與法向補償；兩點與反向等失效輸入。
2. **通過條件**：符合 SPEC-35；失效輸入依現有處理；原有案例仍通過。

#### UICheck 認得 ActionDialogBase `TEST-13`

1. **方法**：執行 `UICheck.bat` 與 `UICheck.bat runtime`。
2. **通過條件**：全部通過，所有 `ActionDialogBase` 子類都被檢查。

### 1.3 議題限定測試

| TEST | 主題 | 時機 | 執行者 |
| --- | --- | --- | --- |
| TEST-14 | 舊機制移除 | 靜態 | AI |
| TEST-15 | 重複程式整合與輸入掛接 | 靜態 | AI |
| TEST-16 | 規範內容 | 靜態 | 自動＋AI |
| TEST-17 | 語系與相容性 | 靜態＋動態 | 自動＋AI |
| TEST-18 | 測試工具說明 | 靜態 | AI |
| TEST-19 | EditorActionCheck 抓得到錯誤 | 動態 | AI |
| TEST-20 | 既有專案的 NC 輸出不變 | 動態 | AI＋人工 |
| TEST-21 | 真實滑鼠與目視操作 | 動態 | 人工 |

現有測試的異動：`ContourCompensationCheck` 的 Action 案例移到 TEST-11，新增非封閉案例；UICheck 改認 `ActionDialogBase`。

#### 舊機制移除 `TEST-14`

1. **方法**：在 `MyCAM/` 搜尋被取代的類別、事件與方法名稱（`EditDialogBase`、`m_DefaultAction`、`EditableInfo`、`PathAdded` 等）。
2. **通過條件**：都不存在；tree 的 `Enabled` 只在 Editor 設定，路徑清單事件只由 `DataManager` 發出。

#### 重複程式整合與輸入掛接 `TEST-15`

1. **方法**：對照 SPEC-28 檢查整合位置與原位置。
2. **通過條件**：重複碼只剩一份，保留在各 Action 的差異有註明理由。

#### 規範內容 `TEST-16`

1. **方法**：GuidelineCheck；通讀 `editor-action.md` 與規範表、`ui-style.md`、檢查表的異動。
2. **通過條件**：工具 PASS；`editor-action.md` 只留重構後仍需文件才能理解的規則，兩項認知異動與特例各一節；同一規則只寫一處。

#### 語系與相容性 `TEST-17`

1. **方法**：比對四種語系；以舊版語系檔與舊檔名、新檔名的客製檔執行。
2. **通過條件**：符合 Spec 第 3 節；舊語系檔可正常執行。

#### 測試工具說明 `TEST-18`

1. **方法**：依兩個工具的 `README.md` 從乾淨的建置輸出執行。
2. **通過條件**：照 README 可建置與執行，輸出與說明相符。

#### EditorActionCheck 抓得到錯誤 `TEST-19`

1. **方法**：逐一植入錯誤（選取限制未還原、回填不經範圍、再按入口結束、少擋飛切、結束時還原資料）後執行。
2. **通過條件**：每個錯誤都使對應案例失敗，還原後全部通過。

#### 既有專案的 NC 輸出不變 `TEST-20`

1. **方法**：以人提供的專案檔、機構檔與後處理配置，分支起點與本分支各讀檔後不編輯直接轉出 NC 並比對。編輯後的寫入行為由 TEST-3、TEST-4、TEST-21 涵蓋，不另比對。
2. **通過條件**：兩版 NC 相同，或差異都是規格的預期變更。

#### 真實滑鼠與目視操作 `TEST-21`

1. **方法**：人在主視窗操作自動測試涵蓋不到的部分：真實點選路徑點與特徵、點歪不清空（DEC-58）、Action 結束後的選取顯示（DEC-59）、dialog 前景與置中、「完成」按鈕外觀、路徑排序旗標、非封閉尺寸補償、主視窗不被禁用、CAD 匯入後切回 CAM、模型縫補與夾具設計的完成、三點校正寫入、孔姿態畫面不閃動、轉出 NC 進度條。
2. **通過條件**：各項符合 Spec。

### 1.4 執行結果

最終一次為 2026-12-07（STEP-15 後）：Debug、Release 建置成功，`EditorActionCheck` 157 個案例全過，GuidelineCheck PASS；UICheck 為 2026-12-06 的結果，之後沒有改畫面。

| TEST | 結果 | 備註 |
| --- | --- | --- |
| TEST-1 | 通過 | 涵蓋全部 32 個 Action |
| TEST-2 | 通過 | 含 `End` 清理與關閉都失敗的案例 |
| TEST-3 | 通過 | 模型縫補與夾具生成在 TEST-21 |
| TEST-4 | 通過 | |
| TEST-5 | 通過 | |
| TEST-6 | 通過 | 拿掉 STEP-15 的修正時，點選案例在點零件時失敗 |
| TEST-7 | 通過 | 拿掉 STEP-15 的修正時，選取顯示案例失敗 |
| TEST-8 | 通過 | |
| TEST-9 | 通過 | 路徑少於 2 條在 TEST-21 |
| TEST-10 | 通過 | 有控制器時的傳輸階段在 TEST-21 |
| TEST-11 | 通過 | |
| TEST-12 | 通過 | `ContourCompensationCheck` 24 個案例 |
| TEST-13 | 通過 | zh-TW、zh-CN 各 44 個畫面 |
| TEST-14 | 通過 | |
| TEST-15 | 通過 | |
| TEST-16 | 通過 | |
| TEST-17 | 通過 | 舊版語系檔執行 `EditorActionCheck` 通過 |
| TEST-18 | 通過 | |
| TEST-19 | 通過 | 5 種植入錯誤各自被抓到 |
| TEST-20 | 通過 | 3 個專案（Mix 機型）：2 個相同；1 個只有存了尺寸補償的非封閉路徑不同，為 SPEC-35 的預期變更，分支起點無法產生這種資料 |
| TEST-21 | 通過 | 人於 2026-12-07 操作；發現的兩個問題已依 DEC-58、DEC-59 修正 |

Release 版 `EditorActionCheck` 只能對 Debug 版 MyCAM 執行（`MyCAM\bin\Release` 缺 C++ DLL），人於 2026-12-06 接受為環境限制。

## 2. 實作

### 2.1 施工順序

1. 先驗證測試工具可行，再建基底與 Editor 流程；各 Action 依基底分組遷移，最後刪除舊機制。
2. 每個 STEP 補上該範圍的 `EditorActionCheck` 案例，結束時建置成功、案例全過。
3. 發現現況盤點有誤時停下受影響的 STEP，提出討論（DEC-37）。

### 2.2 實作步驟

施工中決定的實作細節見 [Discussion.md](Discussion.md) 附錄 B。

#### 測試工具可行性 `STEP-1`

1. 建立 `Tools/EditorActionCheck`，驗證能建立測試路徑、改變選取、讀到目前 Action 與 dialog。

#### 基底與 dialog 基底 `STEP-2`

1. 新增 `EditorContext`、新版 `IEditorAction`、`EditActionBase`、`ViewerInputHook`、`ActionDialogBase` 與「完成」；UICheck 改認新基底；加 `InternalsVisibleTo`。

#### 選取元件與 Editor 流程 `STEP-3`

1. 選取類 Action 改為選取元件，新增 `SelectionConstraint`；Editor 改持有共用選取，入口改走單一流程。

#### 入口條件與主視窗交握 `STEP-4`

1. 新增 `CAMActionRule` 與 `EntryEnableChanged`；主視窗改以對照表處理狀態，刪除禁用主視窗與第二層功能條殘留。

#### 路徑清單異動與選取 `STEP-5`

1. `DataManager` 新增 `PathListChanged` 與異動範圍，刪除舊事件與安靜版；呼叫端改用新 API；`CAMEditor` 依事件同步並調整選取。

#### 非封閉尺寸補償 `STEP-6`

1. `ContourOffsetHelper` 支援非封閉輪廓，補 TEST-12。

#### 以選中路徑為對象的 Action `STEP-7`

1. 新增 `PathTargetActionBase`，遷移引線、過切、空移、尺寸補償、位置補償、標準圖元、飛行切割、孔姿態；刪除取消還原，改為隨改隨生效。

#### 編輯路徑點的 Action `STEP-8`

1. 新增 `PointEditActionBase`，遷移微連、R 角、輪廓編輯、飛邊姿態、分割路徑、起點、G 碼。

#### 在零件上選特徵的 Action `STEP-9`

1. 新增 `FeaturePickActionBase`，遷移特徵點、兩點連線、建特徵點、三點轉換、軸向轉換、工件對齊、量測、新增路徑、夾具設計、三點校正。

#### 直接繼承的 Action 與路徑排序 `STEP-10`

1. 遷移模型縫補、進入/退出；新增 `PathOrderAction`、`PathOrderDlg`，刪除舊排序 Action 與入口。

#### 刪除舊機制 `STEP-11`

1. 刪除 `CalibrationREFAction`、`EditDialogBase<T>`、`KeyMouseActionBase` 與過渡期介面。

#### 規範與工具說明 `STEP-12`

1. 新增 `editor-action.md` 並加入規範表；更新 `ui-style.md`、檢查表；撰寫 `EditorActionCheck` 的 `README.md`。

#### 範圍外檔案 Action 遷移 `STEP-13`

1. 讀檔、存檔、DXF 匯入、環形件改以 `EditorContext` 建構，刪除舊建構子與舊流程（DEC-53）。

#### Review 第 3～5 回合修正 `STEP-14`

1. 依 [Review.md](Review.md) 第 3～5 回合的處置修正程式、測試與規範；包含轉出 NC 進度條（DEC-55）、Editor 型別改為 `internal`（DEC-54）、孔姿態只在姿態類別改變時通知、`End` 的例外處理。

#### TEST-21 發現的選取問題 `STEP-15`

1. 路徑點展開時點空白處不清空選取（DEC-58）；`ShowAllCAMData` 只重畫，重建移到清單改變處；Action 結束時重新映射選取的顯示（DEC-59）。補 TEST-6、TEST-7 的案例與 `editor-action.md` 第 10 節。

#### 文件精簡 `STEP-16`

1. 主文件只留重點，現況盤點明細與施工細節移到 `Discussion.md` 附錄 A、B；`editor-action.md` 刪除能從程式看出或由工具檢查的內容（SPEC-36）。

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
| SPEC-23 選取的調整與顯示 | TEST-6、TEST-7、TEST-9、TEST-21 | STEP-5、STEP-14、STEP-15 |
| SPEC-24 tree 禁用 | TEST-7、TEST-14 | STEP-3、STEP-7、STEP-9 |
| SPEC-25 Editor 對主視窗的事件 | TEST-10 | STEP-4 |
| SPEC-26 三點校正 | TEST-10、TEST-14 | STEP-4、STEP-9 |
| SPEC-27 第二層功能條殘留 | TEST-14 | STEP-4 |
| SPEC-28 重複程式整合 | TEST-15 | STEP-2～STEP-11 |
| SPEC-29 移除 CalibrationREFAction | TEST-14、TEST-17 | STEP-11 |
| SPEC-30 路徑排序 | TEST-9、TEST-14、TEST-17、TEST-21 | STEP-10、STEP-11、STEP-14 |
| SPEC-31 無明確結束點的資料生效 | TEST-3、TEST-4、TEST-11 | STEP-7、STEP-10 |
| SPEC-32 快取預覽的 Action 結束時套用 | TEST-3、TEST-21 | STEP-9 |
| SPEC-33 有明確結束點的 Action | TEST-3 | STEP-9、STEP-10 |
| SPEC-34 飛邊姿態特例 | TEST-3、TEST-5、TEST-21 | STEP-8、STEP-14 |
| SPEC-35 尺寸補償的非封閉支援 | TEST-12、TEST-20、TEST-21 | STEP-6、STEP-7 |
| SPEC-36 Action 架構規範 | TEST-16 | STEP-12、STEP-13、STEP-14、STEP-15、STEP-16 |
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
