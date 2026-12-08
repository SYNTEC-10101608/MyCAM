# SaveProjectFileCheck

檢查專案存檔流程的自動測試程式：以真實的 `SaveProjectFileHelper.Save` 存檔，由進度回報的回呼在指定步驟注入故障，檢查結果、留下的檔案與 `SaveProjectFileAction.ShowResult` 組成的訊息。

## 1. 範圍

1. 14 個情境：存成新檔、覆蓋既有檔、準備資料拋例外、序列化拋例外、暫存檔 XML 無效、暫存檔雜湊不符、原檔被鎖、正式檔 XML 無效、正式檔雜湊不符、備份檔清除失敗、暫存檔 XML 無效且清除失敗、進度回報拋例外且清除失敗、檔名 218 與 219 個 UTF-16 碼元。
2. 每個情境檢查：結果與例外、進度步驟（成功時依序 10 個，失敗時停在注入的步驟）、資料夾內只留下預期的檔案、原檔與備份檔的內容、訊息的數量、等級與全文。
3. 成功時另檢查存出的檔案與 `XmlSerializer` 直接序列化同一份專案資料的位元組完全相同，且可讀回。
4. 存檔對話框、進度條畫面與 Action 的開始、結束不在範圍內，由 `EditorActionCheck` 與人工測試補足。

## 2. 建置與執行

在 repo 根目錄的 Visual Studio Developer PowerShell 執行：

```powershell
.\Build.bat Debug
msbuild .\Tools\SaveProjectFileCheck\SaveProjectFileCheck.csproj /t:Build /p:Configuration=Debug /p:Platform=AnyCPU
.\Tools\SaveProjectFileCheck\bin\Debug\SaveProjectFileCheck.exe
```

1. 測試專案以 `ProjectReference` 參考 `MyCAM.csproj`，建置時一併建置 MyCAM 並把組件複製到工具的輸出目錄；Release 把上述指令的 `Debug` 都換成 `Release`。
2. 不需要設定 PATH，也不需要 `FCLTool.dll`、`PostTool.dll` 或 `Custom/`：存檔流程不載入 OCCT 等原生 DLL。
3. 不需要參數。
4. 輸出：每個情境一行 `PASS` 或 `FAIL` 加情境名稱，`FAIL` 之後列出不符的預期或例外；最後一行為 `<情境數> cases, <失敗數> failed`。
5. 結束碼：0 全部通過、1 有情境失敗、2 無法執行（參數錯誤、找不到系統暫存資料夾、無法載入 MyCAM 的存檔流程）。

## 3. 運作方式

1. MyCAM 以 `InternalsVisibleTo` 開放 `internal` 成員，工具直接呼叫 `SaveProjectFileHelper.Save` 與 `SaveProjectFileAction.ShowResult`，不建立 Action 與畫面物件。
2. 每個情境在系統暫存資料夾建立 `MyCAM-SaveProjectFileCheck-<GUID>` 子資料夾，結束時只刪除自己建立的原檔與存檔流程產生的 `<檔名>.<GUID>.tmp`、`.bak`，再刪除空的子資料夾；不遞迴刪除，留下其他檔案時該情境失敗。
3. 檔名邊界的情境以 `\\?\` 開頭的路徑執行，只檢查檔名長度，不受完整路徑長度影響。
4. 工具的輸出目錄沒有語系檔，訊息為 `SaveProjectFileAction` 的程式內預設文字（zh-TW），工具以這些文字比對全文；修改預設文字時同步修改 `Program.cs` 的常數。

## 4. 新增情境

1. 在 `Program.cs` 的 `Scenario` 加一項，並在 `GetCaseName` 與 `SaveCase` 的各個預期（結果、例外、步驟數、保留的檔案、訊息）補上該情境。
2. 故障在 `SaveCase.OnProgress` 依步驟注入。
3. 新增情境時故意拿掉被檢查的處理，確認情境會失敗再還原。
