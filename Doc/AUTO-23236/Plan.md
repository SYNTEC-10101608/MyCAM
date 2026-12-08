# 議題規劃

本文件供規劃審查：只讀本文件即可掌握怎麼驗證、怎麼施工；與規格的對照見第 3 節。

## 1. 測試

### 1.1 怎樣算測過

1. 檢查表的必跑檢查：C# 程式（`Build.bat Debug`、`Build.bat Release`）、Editor 與 Action（`EditorActionCheck`）、使用者可見文字（4 語系同步）、指引與議題文件（`GuidelineCheck`），以及本議題新增的存檔流程（`SaveProjectFileCheck`，SPEC-2）。
2. 下列每個 TEST 都有最終一次的執行結果。
3. 六類測試條件的對應：

   | 類別 | 涵蓋 |
   | --- | --- |
   | 合理輸入 | TEST-1 存成新檔、覆蓋既有檔；TEST-4 實際操作存檔與讀回 |
   | 不合理輸入 | TEST-1 暫存檔或正式檔被改成無效 XML、內容被改動（雜湊不符） |
   | 邊界 | TEST-1 檔名 218 / 219 個 UTF-16 碼元 |
   | 空值 | TEST-2 存檔對話框取消（沒有路徑）；TEST-4 沒有工件時存檔 |
   | 例外與錯誤處理 | TEST-1 準備資料與序列化拋例外、原檔或備份檔被鎖住、進度回報時拋例外；存檔在 UI 執行緒同步執行，沒有跨執行緒存取 |
   | 資源釋放 | TEST-1 每個情境檢查暫存檔與備份檔的保留或清除，並在結束時刪除所有檔案（檔案未被存檔流程鎖住才刪得掉）；TEST-2 取消後 Action 結束一次；TEST-4 進度條關閉、主視窗恢復可用 |

### 1.2 長期性測試

議題結束後仍要執行，等於為專案加入的規則。

| TEST | 加入的規則 | 規則所在 | 本議題的執行方式 |
| --- | --- | --- | --- |
| TEST-1 | 修改存檔流程必跑 `SaveProjectFileCheck` | 檢查表（SPEC-2） | 建置後執行工具 |
| TEST-2 | 檔案對話框按取消即結束 Action | Editor 與 Action 規範第 3 節（SPEC-1）、`EditorActionCheck` | 執行 `EditorActionCheck` 全部案例 |

#### 存檔流程的 14 個情境 `TEST-1`

1. **方法**：`Build.bat Debug` 後建置並執行 `Tools\SaveProjectFileCheck`（依其 `README.md`）。每個情境呼叫真實的 `SaveProjectFileHelper.Save`，準備資料的委派由工具提供，進度回報的回呼在指定步驟注入故障，再以 Action 的 static 訊息方法組成訊息，收集到清單中比對。情境與注入方式沿用[原測試程式](Appendix/OriginalTest.cs.txt)：

   | 情境 | 注入 | 預期結果 | 檔案 |
   | --- | --- | --- | --- |
   | 存成新檔 | 無 | `Success`，提示「專案已儲存」 | 不留暫存檔、備份檔 |
   | 覆蓋既有檔 | 無 | `Success` | 清除暫存檔與備份檔 |
   | 準備資料拋例外 | 委派拋例外 | `PrepareProjectDataFailed`，訊息含例外原因 | 原檔不變；只回報準備步驟 |
   | 序列化拋例外 | 委派回傳 `DataManagerDTO` 的子類別，序列化器拒絕 | `WriteTempFileFailed` | 原檔不變、清除暫存檔 |
   | 暫存檔 XML 無效 | 檢查暫存檔 XML 前寫入 `<invalid` | `VerifyTempXmlFailed` | 原檔不變、清除暫存檔 |
   | 暫存檔雜湊不符 | 比對雜湊前附加一個字元 | `VerifyTempHashFailed` | 原檔不變、清除暫存檔 |
   | 原檔被鎖 | 更新前以獨佔方式開啟原檔 | `UpdateProjectFileFailed`，訊息含暫存檔路徑 | 原檔不變、保留暫存檔且為有效 XML |
   | 正式檔 XML 無效 | 檢查正式檔 XML 前寫入 `<invalid` | `VerifyProjectXmlFailed`，訊息含備份檔路徑 | 保留正式檔與備份檔，備份為原內容 |
   | 正式檔雜湊不符 | 比對雜湊前附加一個字元 | `VerifyProjectHashFailed`，訊息含備份檔路徑 | 同上 |
   | 備份檔清除失敗 | 清理前以唯讀共享開啟備份檔 | `Success`，另有「無法清除備份檔」警告 | 保留備份檔，為原內容 |
   | 暫存檔 XML 無效且清除失敗 | 同「暫存檔 XML 無效」並開啟暫存檔 | `VerifyTempXmlFailed`，另有「無法清除暫存檔」警告 | 原檔不變、保留暫存檔 |
   | 進度回報拋例外且清除失敗 | 檢查暫存檔 XML 時開啟暫存檔並拋例外 | `UnexpectedError`，顯示「儲存檔案時發生錯誤」，另有「無法清除暫存檔」警告 | 原檔不變、保留暫存檔 |
   | 檔名 218 個碼元 | 無 | `Success` | 清除暫存檔與備份檔 |
   | 檔名 219 個碼元 | 無 | `PathLengthExceeded` | 原檔不變、不建立暫存檔 |

   另外檢查：成功情境的進度步驟依序為原報告的 10 個；存出的檔案與 `XmlSerializer` 直接序列化同一 DTO 的位元組完全相同，且可讀回；每個情境的訊息數量與等級正確，沒有多餘訊息。
2. **通過條件**：14 個情境全部 `PASS`，結束碼 0。
3. **新增案例的有效性**：施工時逐一拿掉被檢查的處理（如略過雜湊比對、成功時不清除備份檔、清理失敗時不回報），確認對應情境會 `FAIL` 再還原；結果記在執行結果的備註。

#### 存檔對話框取消即結束 `TEST-2`

1. **方法**：建置並執行 `Tools\EditorActionCheck`（依其 `README.md`）的全部案例；其中修改後的存檔取消案例在存檔對話框按取消，檢查存檔 Action 已結束，開始、結束、`ActionCompleted` 各一次，之後再呼叫 `End()` 不再回報。施工時暫時讓取消不結束，確認此案例會失敗。
2. **通過條件**：全部案例通過（含既有的存檔成功案例），結束碼 0。

### 1.3 議題限定測試

| TEST | 主題 | 時機 | 執行者 |
| --- | --- | --- | --- |
| TEST-3 | 程式與規格逐項比對 | 靜態 | AI |
| TEST-4 | 實際操作存檔 | 動態 | 人工 |

現有測試的異動：`EditorActionCheck` 的存檔取消案例改為檢查取消即結束（SPEC-4）。

#### 程式與規格逐項比對 `TEST-3`

1. **方法**：逐項對照 `Spec.md` 第 1 節與原報告「規格描述」：進度條的主階段、子步驟名稱與進度區間；錯誤處理表每列的檔案處置與訊息；4 個語系的新 ID 齊全且對應 `Spec.md` 第 1 節第 4 項；Action 不引用 `MyApp.MainForm`、清理在 `OnEnd`。
2. **通過條件**：每項都一致；不一致處已修正程式或文件。

#### 實際操作存檔 `TEST-4`

1. **方法**：以 Debug 版 MyCAM 操作：
   1. 沒有工件時按存檔：日誌顯示「尚無工件能夠匯出專案檔」，不開存檔對話框。
   2. 匯入模型後按存檔，在對話框按取消：沒有寫檔；再按存檔可再次開啟對話框。
   3. 存成新檔：進度條顯示「儲存專案」與各階段，結束後關閉、主視窗恢復可用；日誌顯示「專案已儲存：<路徑>」；資料夾沒有 `.tmp`、`.bak`。
   4. 覆蓋同一檔：同上，資料夾沒有 `.tmp`、`.bak`。
   5. 以讀檔開啟剛存的檔：模型與路徑完整還原。
   6. 存檔後執行轉出 NC：轉出 NC 的進度條仍正常。
   7. 切換語系為 zh-CN、en-US 各存檔一次：進度條與日誌文字為該語系。
   8. 以其他程式鎖住已存在的專案檔（如以獨占方式開啟）再覆蓋存檔：進度條先關閉，再跳出「更新正式檔失敗」的錯誤訊息框；按確定後主視窗可用，原檔內容不變。
2. **通過條件**：每步結果符合描述。

### 1.4 執行結果

| TEST | 結果 | 備註 |
| --- | --- | --- |
| TEST-1 | PASS（14 個情境，結束碼 0；Release 同） | 有效性：逐一略過暫存檔雜湊比對、成功時不清除備份檔、清理失敗不設旗標、不顯示清除暫存檔或備份檔警告、回呼例外不轉 `UnexpectedError`、略過正式檔 XML 檢查、檔名上限改 256，對應情境皆 `FAIL`，還原後全部 `PASS`。REV-4～8 修正後重跑 PASS（Debug）；有效性：檔名過長仍附例外原因，「file name of 219 code units」`FAIL` |
| TEST-2 | PASS（157 個案例，結束碼 0） | 有效性：取消時不 `End()`，「a cancelled save ends and completes once by itself」`FAIL`。REV-4～8 修正後重跑 PASS |
| TEST-3 | PASS | 進度條、錯誤處理表、4 語系、Action 架構、檔名長度逐項一致 |
| TEST-4 | PASS（8 個步驟，人工） | 第 8 步：防毒即時掃描（Apex One）在存檔後短暫開著檔案、只允許改名，獨占鎖檔需重試到掃描結束；鎖住後覆蓋存檔跳出「更新正式檔失敗」並列出備份檔與暫存檔路徑，留下通過檢查的 `.tmp`、沒有 `.bak`（`File.Replace` 改名前即失敗），原檔不變 |

## 2. 實作

### 2.1 施工順序

由底層往上：進度條 → 存檔流程 → Action 與語系 → 測試工具 → 現有測試案例 → 規範。程式先有，測試工具才能建置；規範最後寫，內容以實作結果為準。

### 2.2 實作步驟

#### 存檔進度條 `STEP-1`

1. `MyCAM/Data/LoadingBar/LoadingBarInfo.cs`：`LoadingWorkflow` 加 `ProjectSave`；`LoadingStep` 加原報告的 10 個步驟，接在轉出 NC 的項目之後。
2. `MyCAM/Helper/LoadingBar/LoadingHelper.cs`：`LoadingText` 加標題、3 個主階段與 10 個步驟的文字與預設常數；`CreateWorkflow` 開頭比照轉出 NC，`ProjectSave` 時回傳新的 `CreateProjectSaveDefinitions()`（準備 0～10%、寫入 10～75%、更新 75～99%、完成 100%）；`ProjectSaveComplete` 列為達到 100% 的步驟。
3. `MyCAM/LoadingManager/LoadingBarManager.cs`：加 `ShowProjectSave( szFileName )`。
4. `Language/LoadingProgress_*.xml` 4 個語系加對應文字。

#### 存檔流程 `STEP-2`

1. 新增 `MyCAM/Helper/FileIO/SaveProjectFileHelper.cs`（`internal static`），加入 `MyCAM.csproj`：
   1. 巢狀型別：`SaveResult`（含 `UnexpectedError`）與 `SaveOutcome`（結果、例外、備份檔路徑、暫存檔路徑、暫存檔是否清除失敗）。
   2. `Save( szTargetPath, Func<DataManagerDTO> prepareData, Action<LoadingStep> reportProgress )` 回傳 `SaveOutcome`：依序回報步驟，執行準備資料、寫入並同步暫存檔、驗證、`File.Replace` 或 `File.Move`、驗證正式檔、清除備份檔，成功時回報 `ProjectSaveComplete`。
   3. 寫檔、驗證、更新、清理、側檔命名的私有方法沿用原實作；回呼例外改為清理後回報 `UnexpectedError`（DEC-4）。
2. 依現行 C# 規範修正原實作的命名、存取修飾詞與未使用的例外變數（SPEC-9）。

#### 存檔 Action 與語系 `STEP-3`

1. `MyCAM/Editor/Action/CAD/SaveProjectFileAction.cs`：
   1. `Start()`：沒有工件時沿用警告並結束；存檔對話框取消即 `End()`；否則以 `m_Context.DialogOwner` 為 owner 建立進度條、呼叫 `SaveProjectFileHelper.Save`、以結果設定 `IsSaveSuccess`、`SavedFileName`，關閉進度條再顯示訊息，最後 `End()`；顯示訊息拋例外時不改變已成功的結果。
   2. `OnEnd()`：確保釋放進度條，再觸發 `ActionCompleted`。
   3. 新增 `internal static void ShowResult( SaveOutcome outcome, string szTargetPath, Action<string, MyApp.NoticeType> showMessage )` 依 `Spec.md` 第 1 節第 4 項組成訊息；`LanguageManager` 改為 `static readonly`。
   4. 存檔對話框標題改由語系檔取得。
2. `Language/SaveProjectFileAction_*.xml` 4 個語系加新訊息。
3. `Build.bat Debug`、`Build.bat Release` 通過。

#### 存檔流程測試工具 `STEP-4`

1. 新增 `Tools/SaveProjectFileCheck/`：`SaveProjectFileCheck.csproj`（比照 `ContourCompensationCheck`：`ProjectReference` 到 `MyCAM.csproj`，x64）、`Program.cs`（TEST-1 的 14 個情境，改寫自原測試程式）、`README.md`（建置、執行、輸出與結束碼、PATH 需求）。
2. `MyCAM/Properties/AssemblyInfo.cs` 加 `InternalsVisibleTo( "SaveProjectFileCheck" )`。
3. 執行 TEST-1，含新增案例的有效性檢查。

#### 存檔取消案例 `STEP-5`

1. `Tools/EditorActionCheck/HandshakeCases.cs`：`CheckSaveCancelled` 改為檢查取消即結束（SPEC-4），案例名稱與註解一併更新。
2. 暫時把 Action 的取消改回不結束，確認案例失敗後還原。
3. 執行 TEST-2。

#### 規範 `STEP-6`

1. `.github/coding/editor-action.md` 第 3 節加檔案對話框取消即結束的特例（SPEC-1）。
2. `.github/coding/testing.md` 檢查表加存檔流程一列（SPEC-2）。
3. 執行 `GuidelineCheck`。

## 3. 對照

| SPEC | TEST | STEP |
| --- | --- | --- |
| SPEC-1 檔案對話框取消即結束（規範） | TEST-2 | STEP-6 |
| SPEC-2 檢查表加一列 | TEST-1 | STEP-6 |
| SPEC-3 新增 `SaveProjectFileCheck` | TEST-1 | STEP-4 |
| SPEC-4 修改存檔取消案例 | TEST-2 | STEP-5 |
| SPEC-5 存檔 Action | TEST-2、TEST-3、TEST-4 | STEP-3 |
| SPEC-6 存檔流程 | TEST-1、TEST-3 | STEP-2、STEP-3 |
| SPEC-7 存檔進度條 | TEST-1、TEST-3、TEST-4 | STEP-1 |
| SPEC-8 語系 | TEST-3、TEST-4 | STEP-1、STEP-3 |
| SPEC-9 規範修正 | TEST-3 | STEP-2、STEP-3 |
