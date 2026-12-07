# 議題目標

本文件供規格審查時追溯：讀完即可掌握本議題要解決什麼、做到哪裡為止。

## 1. 現況盤點

### 1.1 框架現況

1. **Editor**：`EditorBase`（`Editor/IEditor.cs`）持有 `m_DefaultAction`（`SelectObjectAction` 子類）與 `m_CurrentAction`；`StartEditAction` 以 `m_IsNextAction` 旗標結束目前 Action 後啟動下一個，`OnEditActionEnd` 在沒有下一個 Action 時重啟預設 Action。`CADEditor`、`CAMEditor`、`SimuEditor` 繼承此基底。
2. **Action**：`IEditorAction` 只有 `Start`、`End` 與 `StartAction`、`EndAction` 回呼；基底分為 `EditActionBase`、`EditCAMActionBase`（建構時帶入選中路徑）、`KeyMouseActionBase`（訂閱 viewer 與 tree 事件）。
3. **Dialog**：`EditDialogBase<T>` 提供 `Preview`、`Confirm`、`Cancel`、`Reset`；使用者關閉視窗觸發 `Cancel`。部分 dialog 另訂自己的事件（`AxisTransformDlg.FormCancel`、`StartPointDlg.Apply` 等），所有 dialog 以 `MyApp.MainForm` 為 owner 非模態顯示。
4. **選取**：CAD 用 `SelectPartAction`、CAM 與模擬用 `SelectPathAction` 作為預設 Action；編輯路徑點的 Action 把 editor 的 `SelectPathAction` 當作 `m_PathIndexAction` 傳入，自己呼叫其 `Start`/`End`，再自建 `IndexSelectAction` / `CAMIndexSelectAction` 選路徑點。

### 1.2 痛點

1. **自主中斷方式不一**：有 dialog 的 Action 以關閉 dialog 結束，但 `AxisTransformAction`、`ThreePtTransformAction`、`MeasureAction`、`CalibrationREFAction`、`CNCThreePointAction`（點選中）同時接受 Esc；`AddPointAction`、`AddLineAction`、`WireDiscreteVertexAction` 沒有 dialog，以 Esc 結束；另外所有入口「再按一次同一按鈕」也會結束 Action（`CAMEditor`、`CADEditor` 的 `IsSameAction` 判斷），三種方式並存。
2. **插斷流程重複且不一致**：多數 CAM 入口在 `StartEditAction` 前先呼叫 `EndActionIfNotDefault`，造成預設 Action 先被重啟再被結束；`ValidateBeforeOneShotEdit` 與 `ValidateBeforeActionEdit` 的結束時機不同（前者驗證前結束、後者只在驗證失敗時結束）。
3. **以禁用主視窗防止插斷**：`CAMEditor.OnEditActionStart` 對 12 種有 dialog 的 Action 發出 `RaiseWithDlgActionStatusChange`，主視窗據此禁用 `m_tsCAMFunction` 與 `m_msMode`；`StartupForm.OnCAMActionStatusChange` 又對另一組 6 種 Action 重複禁用/解禁，兩份清單不一致（例如飛行切割、進入/退出、手動排序只在主視窗清單）。原始理由「插斷時不會關閉 dialog」已不成立：各 Action 的 `End` 都會關閉自己的 dialog。CAD Action 沒有此機制。
4. **中斷時的資料行為與目標相反**：引線、過切、空移、位置補償、尺寸補償、標準圖元、進入/退出以 `m_IsConfirmed` 加備份實作「確認才生效、未確認即還原」。這些在功能盤點中屬於「無明確結束點」，目標是隨改隨生效、中斷保留最後狀態。軸向轉換以 `SetLocalTransformation` 預覽，只有按確認才套用到資料。飛邊姿態在 `End` 與切換路徑時呼叫 `SetBackupDataBack`，只在路徑沒有控制點時恢復孔姿態資料，屬兩種姿態互斥的資料規則，不是取消還原（DEC-10）。
5. **入口條件分散且有缺口**：主視窗按鈕使能（`CAMEditor.OnPathSelectionChange` 算出的 `EditableInfo`）、入口方法檢查（`ValidateBeforeActionEdit` 等）、Action 內的封鎖清單與檢查各自擋，有重複也有缺口，逐功能比對見第 1.4 節。
6. **選取封鎖與 tree 禁用並存**：有路徑點選取的 Action 以 `AddLockedPaths`、`ExcludeFromSelection` 封鎖不合理路徑；只有 dialog 的路徑 Action 因不支援換路徑而整個禁用 tree。禁用 tree 的位置分類見第 1.5 節。
7. **共用 SelectPathAction 的狀態還原不完整**：單選模式、封鎖清單、排除清單、事件訂閱由各 host Action 自行設定與還原；`End` 只清封鎖清單，排除清單沒有統一還原；`EnterSingleSelectMode` 會直接清空選取。
8. **Action 主動改變選取**：自動排序、飛行切割排序完成、手動排序在完成或操作中呼叫 `ClearSelection`、`SelectPathByID`；模擬 editor 也直接指定選取。
9. **單選/多選切換規則不一**：起點的手動/自動切換、G 碼的控制點/非控制點切換各自進出單選模式；沒有「多選時不可切回單選」的一致規則。
10. **多選參數代表值**：多選進入時，dialog 以第一條路徑的參數顯示（`LeadAction` 註記 `TODO: check all CAMData has same lead param`），使用者看到的值不代表其他路徑。
11. **Action 與主視窗的交握**：
    1. `RaiseCADActionStatusChange`、`RaiseCAMActionStatusChange`：主視窗以 `switch` 逐一點亮按鈕並重排工具列。
    2. `PathPropertyChanged`（`EditableInfo`）、`PathShapeTypeChanged`：主視窗依此設定按鈕 `Enabled`。
    3. `StartThreePointCalibration( owner, params Control[] )`：主視窗把 7 個工具列傳給 Action，由 Action 在點選中禁用。
    4. 所有 Action 以 `MyApp.MainForm` 作為 dialog 與檔案對話框的 owner。
12. **第二層功能條殘留**：`StartupForm` 的 `m_tsbManualTransPlane_Click` 等 5 個處理函式已無控制項連接，`CADEditor.ApplyManualTransform` 只被這些函式呼叫；`EUIStatus` 已無第二、三層狀態。
13. **其他**：`CalibrationREFAction` 沒有任何入口；手動排序與自動排序仍是兩個 Action。
14. **程式回填會觸發參數事件**：只有數值框有 `SilentSetValue`；勾選框、下拉、單選鈕沒有共用的靜默機制，只有 `LockMSAxisDlg`、`AxisTransformDlg`、`FlyCutDlg`、`ContourEditDlg`、`ExtendedGCodeDlg`、`StartPointDlg`、`OrderDialog` 自訂旗標（DEC-50 補充）。`TraverseDlg`、`StartPointDlg`、`PatternSettingDlg` 等約 15 個 dialog 以 `.Value =`、`.Checked =`、`.SelectedIndex =` 回填時會發出事件；數值框以 `.Value =` 設定也會在防抖延遲後發出。現況因「確認才生效」而被掩蓋，改為隨改隨生效後會把回填值寫入資料（DEC-40）。
15. **Action 行為沒有自動測試**：Editor 層沒有自動測試，Action 的結束、插斷、入口與選取規則只能人工驗證（DEC-38）。
16. **路徑清單異動的通知不完整**：`DataManager.PathRemoved` 從未發出，刪除、分割、飛切解除由呼叫端自行同步；飛行切割從外部代發 `PathAdded`；`AddPath` 的安靜版參數與 `AddPartAndPathsSilently` 把「不要驚動畫面」的考量放進資料層；`NeedOptimizedIK` 這種反應策略也由 `DataManager` 發出。Editor 因此無法依單一來源調整選取，逐處盤點見第 1.9 節（DEC-43）。

### 1.3 功能與 Action 對照

| 功能 | Action | 明確結束點 | 現況差異摘要 |
| --- | --- | --- | --- |
| 模型縫補 | `SewPartAction` | 有 | 無 |
| 特徵點/兩點連線 | `AddPointAction`、`AddLineAction`；包圍盒中心為 one shot | 有 | 無 |
| 建特徵點 | `WireDiscreteVertexAction` | 無（DEC-52） | 無（DEC-2） |
| 夾具設計 | `DesignSupportBracketAction` | 有 | 無 |
| 三點轉換 | `ThreePtTransformAction` | 有 | 同時接受 Esc |
| 軸向轉換/工件對齊 | `AxisTransformAction`、`ManualTransformAction` | 無 | 現為確認/取消 |
| 新增路徑 | `AddPathAction` | 有 | 無 |
| 刪除路徑 | `CAMEditor.RemovePath` | 有（one shot） | 無 |
| 分割路徑 | `SplitPathAction` | 無 | 允許未選取進入（DEC-1） |
| 標準圖元 | `PatternAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 路徑排序 | `ManualOrderAction`、`AutoSortPathAction` | 無 | 兩個 Action；主動改選取（本議題合併為單一 Action，AUTO-22189 之後再 rebase，DEC-14） |
| 飛行切割 | `FlyCutAction` | 無 | 主動改選取 |
| 起點 | `StartPointAction` | 無 | 單/多選切換自訂 |
| 方向、姿態反向、優化軸向、工藝圖層、加工/不加工 | `CAMEditor` one shot | 有 | 無 |
| 孔姿態 | `LockABAction` | 無 | 允許空選取進入 |
| 飛邊姿態 | `ToolVectorAction` | 無 | 禁用主視窗 |
| 空移 | `TraverseAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 進入/退出 | `EntryAndExitAction` | 無 | 取消還原；禁用主視窗 |
| 引線/過切 | `LeadAction`、`OverCutAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 微連、R 角、輪廓編輯 | `MicroJointAction`、`RCornerAction`、`ContourEditAction` | 無 | 禁用主視窗 |
| G 碼 | `ExtendedGCodeAction` | 無 | 單/多選切換自訂；禁用主視窗 |
| 尺寸補償、位置補償 | `PathCompensationAction`、`PathEditAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 碰撞檢查、動畫播放 | `SimuEditor` | 有 | 模擬計算前與播放中禁用 tree，範圍外（DEC-15） |
| 三點校正 | `CNCThreePointAction` | 有 | 由主視窗傳入工具列並禁用 |
| 轉出 NC | `CAMEditor.ConvertNCAsync` | 有（one shot） | 主視窗自行禁用按鈕 |
| 設定偏置、工藝設置 | `CNCUIManager` | 無 | 非 Editor Action，範圍外 |
| 量測 | `MeasureAction` | 無 | 同時接受 Esc |
| 檔案匯入/存檔/環形件 | `ReadProjectFileAction` 等 | one shot | 範圍外（DEC-3） |
| （無入口） | `CalibrationREFAction` | — | 移除（DEC-4） |

### 1.4 入口條件盤點

本議題只確保應用層（主視窗入口與 editor Action）擋住；後段演算法擋的規格與應用層不同時列後續處理（DEC-8）。各層代號：主＝主視窗按鈕使能（`EditableInfo`）；入＝`CAMEditor` 入口方法；動＝Action 內的封鎖清單或檢查。

| 功能 | 目標對象條件 | 現況應用層 | 應用層差異 | 後段（僅供參考） |
| --- | --- | --- | --- | --- |
| 起點 | 不支援非封閉、飛切 | 主：非封閉、飛切禁用；動：封鎖非封閉與飛切，`TryChangePath` 再查 | 重複，無缺口 | `StartPointHelper` 跳過特殊點 |
| 方向 | 不支援標準圖元、飛切（DEC-11） | 主：非輪廓、飛切禁用 | 一致 | 各 PathCache 皆支援反向 |
| 引線 | 不支援非封閉、飛切；引出線不支援標準圖元 | 主：非封閉禁用，**飛切可進入**；動：標準圖元關閉引出線 | 缺擋飛切 | `ContourCache` 只在封閉時加引線 |
| 過切 | 不支援非封閉、飛切 | 主：非封閉、飛切禁用 | 一致 | `ContourCache` 只在封閉時加過切 |
| 標準圖元 | 不支援非封閉、飛切（DEC-17） | 主：只在選到飛切時禁用，**非封閉可進入** | 缺擋非封閉 | `PatternRecognizeHelper` 拒絕非封閉 |
| 飛行切割 | 不支援非封閉、標準圖元 | 主：從不禁用；動：封鎖非輪廓、非飛切 | 缺擋非封閉 | — |
| 孔姿態 | 不支援非封閉、標準圖元 | 主：非輪廓禁用；入：允許空選取；動：封鎖非輪廓、非飛切 | 缺擋非封閉；允許空選取 | — |
| 飛邊姿態 | 不支援標準圖元、飛切；特例擋特殊姿態路徑（DEC-10） | 主：多選、非輪廓、飛切、特殊姿態禁用；動：封鎖非輪廓與特殊姿態 | 一致 | — |
| 姿態反向 | 不支援標準圖元 | 主：非輪廓禁用 | 一致 | — |
| 微連、R 角、輪廓編輯 | 不支援標準圖元、飛切；單選 | 主：多選、非輪廓、飛切禁用；入：單選；動：封鎖非輪廓（輪廓編輯入口另查類型） | 重複，無缺口 | — |
| G 碼 | 不支援標準圖元、飛切（入口直接擋，DEC-12）；控制點單選、非控制點多選 | 主：非輪廓、飛切禁用；入：允許多選；動：封鎖非輪廓 | 一致 | — |
| 尺寸補償 | 選中的 Path，支援非封閉（DEC-13） | 主：非封閉禁用；入：再查非封閉；動：計算時再查 | 三層都擋非封閉 | `ContourOffsetHelper` 拒絕非封閉，本議題一併支援（DEC-13） |
| 空移、位置補償 | 選中的 Path | 主：從不禁用 | 一致 | — |
| 分割路徑 | 不支援標準圖元；單選 | 主：無；入：允許未選取；動：封鎖非輪廓 | 允許未選取 | — |

另 `OnPathSelectionChange` 遇到第一條非封閉路徑即 `break`，其後路徑的非輪廓檢查不會執行，依預期規則修正（DEC-8）。

### 1.5 禁用 tree 盤點

`TreeView.Enabled` 的 41 處設定分屬 13 個檔案（多為禁用與解禁成對），依「畫布操作對象與 tree 是否一致」分類（DEC-5）：

| 分類 | 位置 | 處置方向 |
| --- | --- | --- |
| 在 part 上選特徵，畫布對象與 tree 不一致 | `AddPointAction`、`AddLineAction`、`WireDiscreteVertexAction`、`ThreePtTransformAction`、`ManualTransformAction`、`MeasureAction`、`SelectFaceAction`、`SelectWireAction`（新增路徑的子步驟）、`CNCThreePointAction`（點選中） | 保留 |
| 操作操縱器，畫布對象與 tree 不一致 | `AxisTransformAction`（隱藏零件與路徑，只顯示操縱器） | 保留 |
| 對路徑操作 | `CAMEditor.OnEditActionStart`：引線、過切、空移、標準圖元、位置補償、尺寸補償 | 移除 |
| 模擬 | `SimuEditor`（16 處）：模擬結果未計算前與播放中禁用 | 維持，範圍外（DEC-15） |
| 移除對象 | `CalibrationREFAction` | 隨 Action 移除 |

### 1.6 AUTO-22189 現況

本議題先行，不以 AUTO-22189 為前提；排序規格由本議題訂定（`Spec.md` 第 1.6 節），AUTO-22189 之後再 rebase 到本議題的成果上（DEC-14 修訂）。

1. **分支**：`origin/AUTO-22189_f_PartitionPathSorting`（`aec28e55`），分支點 `7829c338`（2026-11-16），落後 `master` 27 個 commit；與本分支試合併有 17 個檔案衝突（舊排序 dialog 與語系被 AUTO-23254 修改後在 22189 刪除、`EditActionType` 列舉、`StartupForm`、`AssemblyInfo`）。
2. **內容**：以 `PathOrderAction` 與 `PathOrderDlg`（可拖拉的路徑清單 `DraggableGridView`）合併手動與自動排序；新增 `SelectionController` 處理清單的選取模式與鍵盤操作；`SelectPathAction` 新增 `SelectPathsByID` 供清單同步選取。
3. **已符合本議題目標**：關閉 dialog 即結束、不還原；不再禁用主視窗；選取與 tree 雙向同步。
4. **與本議題目標的落差**：
   1. 排序 Action 執行中，工藝圖層、加工/不加工入口轉交 `PathOrderAction.ChangePathProperties`，不插斷；本議題不採用此例外（DEC-14 修訂）。
   2. 排序後與屬性變更後以 `SetSelection` 重設選取（清單重排後的還原，屬清單異動）。
   3. 仍沿用再按入口即結束與 `EndActionIfNotDefault` 的舊入口寫法。
5. **需注意**：`StartupForm.SOFTWARE_Version`、`SOFTWARE_Name` 與 `AssemblyInfo` 的版本被改成舊值（0.47.0），合併時不可帶入。

### 1.7 Action 與 Dialog 基底

1. **Action 繼承鏈**：`EditActionBase` 之下分 `KeyMouseActionBase`（收畫布與 tree 事件）、`EditCAMActionBase`（建構時帶路徑清單）與直接繼承三支。
   1. `KeyMouseActionBase` 同時是選取元件（`SelectObjectAction`、`IndexSelectActionBase`、`SelectFaceAction`、`SelectWireAction`）與選特徵類功能 Action 的基底；新增路徑、夾具設計、三點校正也在選特徵，卻直接繼承 `EditActionBase`。
   2. 以選中路徑為對象的 13 個 Action 只有 5 個繼承 `EditCAMActionBase`；其餘各自重寫路徑清單、`PropertyChanged` 與共用選取的啟停。
   3. 編輯路徑點的 7 個 Action 各自實作換路徑、路徑點選取的建立與銷毀、排除路徑。
   4. 選取元件實作 `IEditorAction`：`SelectPathAction`、`SelectPartAction` 作為預設 Action 在閒置時由 Editor 啟動，其餘只被宿主 Action 內嵌；`IndexSelectAction` 的 `ActionType` 借用 `SelectObject`。
2. **分類軸不一致**：現有基底依「怎麼收輸入」與「建構時有沒有帶路徑」分類，規格依操作對象、單選/多選與路徑點、有無 dialog、有無明確結束點分類；有無 dialog 與明確結束點都沒有在基底表達，各 Action 自行處理。
3. **建構子**：參數組合有 6 種以上、順序不一，路徑在建構時固定，與「選取改變就換對象」衝突。
4. **Dialog 基底**：外觀層 `CommonUI.Forms.DialogBase`（外框、字型、色彩、語系、首次載入置中）之上有兩種行為層：
   1. `FormBase`：`Show( owner )` 每次顯示都置中。
   2. `EditDialogBase<T>`：早期參數編程功能的機制，以 `Preview(T)`、`Confirm(T)`、`Reset(T)` 回傳整組參數並在確認時自己關閉；8 個 dialog 的型別參數只是 `<object>`，實際走自訂事件。
   3. 另有新增路徑、三點校正的 dialog 直接繼承 `DialogBase`，沒有關閉語意。
5. **重複程式**：dialog 開關與防重入（25 個 Action）、換路徑（8 個）、封鎖清單（9 個）、路徑點選取（7 個）、取消還原（7 個）、tree 禁用（12 個）等行為相同的程式碼分散各處，整合清單見 `Spec.md` 第 2.9 節。
6. **共用按鈕文字**：`ui-style.md` 規定確定、取消、重設、預覽、關閉以 `ThemedButton.CommonText` 指定、集中在 `CommonUI` 語系檔；`CommonButtonText` 沒有「完成」（DEC-41）。

### 1.8 測試工具現況

1. **`ContourCompensationCheck`**：22 個案例中 21 個測補償演算法、序列化相容、標準圖元、`ContourCache` 與 NC 輸出；`TestCompensationActionRejectsInvalidBatch` 以舊建構子 `( DataManager, List<string> )` 反射建立 `PathCompensationAction` 並呼叫 `IsGeomConstraintExceedsLimit`，基底重整後會失敗（DEC-39）。
2. **UICheck**：`CheckStatic.ps1` 以基底名稱 `DialogBase|FormBase|EditDialogBase<.+>` 判定 dialog；`LayoutRunner` 的略過清單只有 `FormBase`；改用 `ActionDialogBase` 後兩者會誤報（DEC-39）。

### 1.9 路徑清單異動盤點

`DataManager` 是 `internal`，只在 MyCAM 內使用；事件 `PathAdded`、`PathRemoved`、`NeedOptimizedIK` 由 `CAMEditor` 在建構子訂閱，所以 CAD 模式下新增路徑也會觸發 CAM 的重繪，安靜版參數因此存在（DEC-43）。

| 位置 | 操作 | 現況的通知 |
| --- | --- | --- |
| `AddPathAction`、`SelectWireAction` | 新增 | `AddPath` 發出 `PathAdded` 與 `NeedOptimizedIK` |
| `PlaceRingShapeAction`、`GlassDXFImportAction`（CAD） | 新增（含零件） | 安靜版，不發；CAM 在 `EditStart` 全量同步 |
| `ReadProjectFileAction`（CAD） | 整份替換（`ResetDataManger`） | 不發；靠 `PartChanged` 與切到 CAM 時全量同步 |
| `CAMEditor.RemovePath`（含 Delete 鍵） | 刪除多條 | 呼叫端逐條清渲染、同步 tree |
| `FlyCutAction` 建立 | `AddFlyCutGroup`：成員移出清單、群組插入 | 從外部代發 `PathAdded` |
| `FlyCutAction` 解除、建立失敗回滾 | `RemovePath( 群組 )`：群組移除、成員放回；回滾另以 `SetSortedPathIDList` 還原順序 | 呼叫端自行處理 |
| `SplitPathAction` | 安靜版加入分段、`SetSortedPathIDList`、`RemovePath` 原路徑 | 以 `SplitCompleted` 回呼 `CAMEditor` 收尾 |
| `ManualOrderAction` | `PathRemoveAt` 加 `PathInsert` | 呼叫端刷新 |
| `CAMEditor` 自動排序 | `SetSortedPathIDList` | 呼叫端刷新並清選取 |

`CAMEditor.ShowAllCAMData` 除了重畫，也以 `SyncPaths`、`SyncPathTree` 重建畫布路徑清單與 tree（AUTO-22661 飛切起），重建 tree 會丟掉 tree 上的選取；呼叫端除了清單異動，還有只為重畫而呼叫的軸向優化（「優化軸向」、飛邊姿態與鎖定 AB 結束、排序結束、加工/不加工）與進入/退出的資料改變。飛邊姿態以 `ErasePath` 隱藏正在編輯的路徑、結束時以 `DisplayPath` 重新顯示，重新顯示的路徑在畫布上不帶選取；路徑點選取元件開始與結束時清除畫布選取。分支起點每個 Action 結束後選取重新開始，所以看不出這兩點（DEC-59：本盤點漏列，於 TEST-21 發現）。

零件的事件（`PartChanged`、`PartRemoved`、`FeatureAdded`）未盤點，列後續處理（DEC-46，TODO-6）。

## 2. 目標

1. **單一生命週期**：每個 Action 只有一種自主中斷方式（有 dialog 關閉視窗、無 dialog 按 Esc），插斷一律走目前 Action 的結束流程再進入下一個 Action。
2. **可預期的資料結果**：中斷時是否保留編輯結果只由「是否有明確結束點」決定。
3. **入口條件單一來源**：每個功能的對象條件只定義一處，入口使能、選取封鎖由同一份條件推得。
4. **選取單一控制層**：選取只經由 tree 與 view，`SelectObjectAction` 是唯一控制層；Action 只封鎖不合理對象，不改變選取，結束時還原所有改過的狀態。
5. **Action 與主視窗解耦合**：Action 不知道主視窗；主視窗只透過 Editor 的少量狀態事件更新外觀。
6. **資料只回報事實，反應由 Editor 決定**：路徑清單的任何異動都由 `DataManager` 以單一事件回報，Editor 依事件同步畫面、調整選取與優化。

## 3. 範圍

### 3.1 範圍內

1. `MyCAM/Editor/` 下的 Editor、Action、Dialog 基底，以及第 1.3 節範圍外以外的所有 Action。
2. `StartupForm` 中與 Action 交握的部分。
3. 功能盤點表中的操作規格調整。
4. 新增一份精簡的 Action 架構規範（DEC-7）。
5. Action、Dialog 基底與建構的重整，以及行為相同的重複程式整合（DEC-25～DEC-27）。
6. 尺寸補償的非封閉支援，含 `ContourOffsetHelper` 演算法（DEC-13）。
7. 以單一 MR 完成（DEC-6）。
8. dialog 程式回填的事件阻擋與回填時機（DEC-40），以及「完成」共用按鈕文字（DEC-41）。
9. Action 行為的長期性自動測試工具，與現有測試工具的配合異動（DEC-38、DEC-39）。
10. `DataManager` 的路徑清單異動事件與 `NeedOptimizedIK` 的移轉（DEC-43、DEC-45）。

### 3.2 範圍外

1. CNC 面板（設定偏置、工藝設置）。
2. 檔案匯入、存檔、環形件匯入等 one shot 檔案 Action 的檔案處理流程（DEC-3）；例外是配合路徑清單異動事件，修改這些 Action 呼叫 `DataManager` 的地方（DEC-44），以及建構改用 `EditorContext`、Editor 對它們走一般流程（DEC-53）。
3. 模擬（`SimuEditor`）的 tree 禁用（DEC-15）。
4. 後段演算法與應用層規格不一致的調整（DEC-8，見 `FollowUp.md`）。
5. Undo/Redo 機制。
6. AUTO-22189 擴充的可拖拉清單元件本身。
7. 零件事件（`PartChanged`、`PartRemoved`、`FeatureAdded`）的整理（DEC-46，TODO-6）。

## 4. 需求

### 自主中斷統一 `REQ-1`

1. 有 dialog 的 Action 只能以關閉 dialog 自主中斷；沒有 dialog 的 Action 只能以 Esc 自主中斷。
2. 再按同一入口不結束 Action：有 dialog 時帶到前景，沒有 dialog 時無動作（DEC-16）。

### 插斷統一 `REQ-2`

1. Action 執行中觸發另一個 Action 入口時，先走目前 Action 的結束流程（有 dialog 則關閉），再進入下一個 Action 的開始流程。
2. 移除以禁用主視窗防止插斷的機制。

### 中斷時的資料行為 `REQ-3`

1. 有明確結束點的 Action：流程走完才更新資料，被中斷不更新。
2. 無明確結束點的 Action：編輯隨改隨生效，被中斷保留最後狀態，dialog 不提供取消還原（DEC-9）；以快取畫面預覽的 Action（軸向轉換、工件對齊）結束時確保結果套用到資料。

### 入口使能與對象封鎖 `REQ-4`

1. 單選 Action：選中一個合理對象，或沒有選取時可進入；沒有選取時進入後參數編程封鎖，要求先選中對象（DEC-31）。
2. 多選 Action：選中的對象全部合理，或沒有選取時可進入（同上）。
3. 進入後要求 `SelectPathAction` 封鎖不合理對象，退出後還原。
4. 「合理對象」的條件每個功能只定義一處，至少在應用層（入口與 editor Action）擋住；後段演算法的規格與應用層不同時列後續處理（DEC-8）。
5. 不支援飛切路徑的功能：起點、方向、飛邊姿態、微連、R 角、輪廓編輯、引線、過切、G 碼、標準圖元（DEC-11、DEC-12、DEC-17）。

### 單選/多選切換 `REQ-5`

1. 目前為單選時可切換到多選情境。
2. 目前為多選時不可切換到單選情境，直到使用者把選取調整為單一對象。

### 選取控制層 `REQ-6`

1. 選中路徑由整個 Editor 共用的 `SelectPathAction` 負責；選中路徑點由 host Action 在選中路徑後自建 `IndexSelectAction`。
2. Action 對 `SelectPathAction` 改過的狀態，結束時自行還原。
3. 除了清單異動（新增、刪除、重排路徑），Action 不新增、修改、刪除選中對象，只封鎖不合理對象。
4. 只有畫布操作對象與 tree 不一致的 Action（在 part 上選特徵、操作操縱器）可以禁用 tree；對路徑操作的 Action 不禁用 tree（DEC-5）。
5. 除 AUTO-22189 的可拖拉清單元件外，選取行為只由 tree 與 view 觸發，經 `SelectObjectAction` 控制。

### 多選參數代表值 `REQ-7`

1. 多選且參數不一致時，dialog 顯示預設值或 0 作為代表，不代表實際狀態；使用者第一次修改參數後才套用到所有選中對象。
2. 多選寫入方式分整組覆寫、增量、逐欄位、操作型四類，各功能的歸類記錄於規格，後續維護依此歸類（DEC-36）。

### Action 與主視窗解耦合 `REQ-8`

1. 盤點並移除 Action 與主視窗間非必要的交握，Action 不直接引用主視窗或其控制項（dialog owner 由 Editor 提供，DEC-25）。
2. 移除第二、三層功能條的殘留機制。
3. 移除沒有入口的 `CalibrationREFAction` 與其 dialog（DEC-4）。

### 功能操作規格 `REQ-9`

1. 各功能的對象、明確結束點與操作規格符合議題摘要的功能盤點表，補充分割路徑（DEC-1）與建特徵點（DEC-2），並依 DEC-10～DEC-13、DEC-17 修正飛邊姿態、方向、飛切與尺寸補償的對象條件。

### Action 架構規範 `REQ-10`

1. 把不易從程式碼看出的 Action 架構規則寫成規範，只留長期有效的原則，不重述本議題規格（DEC-7）。

### 基底與重複程式整合 `REQ-11`

1. Action 與 Dialog 的基底分類與規格的分類軸一致：依操作對象繼承，dialog 與輸入以組合處理（DEC-25）。
2. Action 與 dialog 一律以事件交握：dialog 只回報事件，流程由 Action 決定（DEC-23）；保留 dialog 置中顯示（DEC-24）。
3. 選取元件與使用者功能 Action 分開：選取從執行中的 Action 變成由 Editor 或宿主 Action 啟停的基底元件，屬架構認知的重大異動，須在議題文件與規範中特別說明（DEC-26、DEC-28）。
4. 行為完全相同的重複程式碼整合到單一位置（DEC-27）。

### Dialog 程式回填 `REQ-12`

1. 程式回填 dialog 控制項不發出參數事件，只有使用者修改才發出；阻擋由 dialog 基底統一提供，控制項已有的靜默設定照用（DEC-40）。
2. 程式只在初始化、dialog 編輯的連動、畫布操作的結果三種時機回填可編輯控制項（DEC-40）。

### Action 行為的自動測試 `REQ-13`

1. Action 的結束方式、資料生效、入口使能、選取、tree 與回填規則有可重複執行的自動測試，修改 Editor 時執行（DEC-38）。
2. 現有測試工具配合本議題的介面異動，保留原有的檢查範圍（DEC-39）。

### 路徑清單異動的通知 `REQ-14`

1. 路徑清單的任何異動（新增、刪除、取代、重排、整份替換）都由 `DataManager` 以單一事件回報，含「被移除的路徑由誰取代」；組合操作只發一次淨變化（DEC-43）。
2. 資料層不承擔畫面反應：移除安靜版參數與呼叫端代發事件，同步畫面、調整選取、IK 優化由 Editor 依事件決定（DEC-43、DEC-45）。
3. 「資料只回報事實、反應由 Editor 決定」屬架構認知的重大異動，須在議題文件與規範中特別說明（DEC-43）。
