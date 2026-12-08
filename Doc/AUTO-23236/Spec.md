# 議題規格

本文件供規格審查：只讀本文件即可掌握完成後的樣子；與需求的對照見第 4 節，決策的考量見 [Discussion.md](Discussion.md)。

存檔流程、進度條與錯誤處理的規格沿用[原研發報告](Appendix/OriginalReport.md)「規格描述」，已由王棕賢審核（DEC-1：規格與範圍不變）；本文件只寫原報告沒寫明、與原實作有出入，或因現行規範與架構而調整的部分。

## 1. 操作規格

1. **存檔流程**：依原報告「存檔流程」的 6 個步驟；暫存檔與備份檔與正式檔放在同一資料夾，檔名為 `<正式檔名>.<GUID>.tmp`、`<正式檔名>.<GUID>.bak`。
2. **進度條**：依原報告「進度條顯示」的主階段、子步驟與進度區間；標題「儲存專案」，主題為檔名。進度條期間主視窗停用，結束後恢復，與其他進度條相同。
3. **存檔對話框按取消**：結束存檔功能，不寫入任何檔案（DEC-2：取消即明確退出）。
4. **訊息**：顯示在日誌面板；錯誤等級另以訊息框顯示（日誌的既有行為），因此先關閉進度條再顯示訊息，比照轉出 NC。

   | 情況 | 等級 | 內容 |
   | --- | --- | --- |
   | 沒有工件 | 警告 | 尚無工件能夠匯出專案檔（沿用） |
   | 存檔成功 | 提示 | 專案已儲存：<完整路徑> |
   | 原報告「錯誤處理」的各失敗情境 | 錯誤 | 失敗的階段（如「檢查暫存檔 XML 失敗」），換行附系統的錯誤原因；檔名過長與準備資料沒有結果時沒有系統原因，只顯示階段 |
   | 更新正式檔失敗、檢查正式檔 XML 或 SHA-256 失敗、檔名過長 | 錯誤 | 上一列再換行附「請確認備份檔（…）及暫存檔（…）是否存在。」；沒有候選路徑時顯示 `-`。更新正式檔失敗時可能只完成一部分，仍列出嘗試建立的備份檔路徑 |
   | 清除備份檔失敗 | 警告（存檔仍成功） | 無法清除備份檔，請確認：<備份檔路徑> |
   | 清除暫存檔失敗 | 警告（附在失敗訊息之後） | 無法清除暫存檔，請確認：<暫存檔路徑> |
   | 其他非預期例外 | 錯誤 | 儲存檔案時發生錯誤：<原因>（沿用） |

5. **檔名長度**：正式檔名（含 `.sfa`）最多 218 個 UTF-16 碼元，因為暫存檔、備份檔名多 37 個字元，不得超過檔案系統單一名稱的 255 上限；超過時不建立暫存檔、不更新原檔。完整路徑超過系統上限時同樣視為檔名過長。

## 2. 實作規格

### 2.1 規範

1. **檔案對話框取消即結束**：Editor 與 Action 規範（`.github/coding/editor-action.md`）第 3 節加一項：以系統檔案對話框（開檔、存檔）取得檔案的 Action，按取消即結束；這是第 2 項「有 dialog 時以關閉 dialog 結束」的特例，因為系統檔案對話框是 modal，不經 dialog 事件交握。**需人工確認**：第 1 類異動現有規範（DEC-2 已決定寫入）。`SPEC-1`
2. **檢查表加一列**：`.github/coding/testing.md` 檢查表新增「存檔流程：`MyCAM/Helper/FileIO/SaveProjectFile*.cs`、`MyCAM/Editor/Action/CAD/SaveProjectFileAction.cs`」，必跑 `Tools\SaveProjectFileCheck`，通過條件為全部通過。**需人工確認**：第 1 類異動現有規範（DEC-3 已決定）。`SPEC-2`

### 2.2 測試工具

1. **新增 `SaveProjectFileCheck`**：`Tools/SaveProjectFileCheck/` 主控台程式，參考建置好的 `MyCAM.exe`，經 `InternalsVisibleTo`（`MyCAM/Properties/AssemblyInfo.cs` 加一行）直接呼叫存檔流程，不使用替身。涵蓋原報告「測試規劃」的 14 個情境；故障由進度回報的回呼注入（在指定步驟鎖檔、改檔、拋例外）。每個情境在系統暫存資料夾自建的子資料夾執行，結束後只刪除自己建立的檔案。輸出與結束碼比照 `EditorActionCheck`（每情境一行 `PASS` / `FAIL`，最後一行總計；0 全部通過、1 有失敗、2 無法執行）；附 `README.md` 寫建置與執行方式（DEC-3）。`SPEC-3`
2. **修改 `EditorActionCheck` 的存檔取消案例**：`HandshakeCases` 的「a cancelled save keeps running…」改為檢查：按取消後存檔 Action 結束，且開始、結束、`ActionCompleted` 各一次；之後再結束不再回報。**需人工確認**：第 1 類異動現有測試工具（DEC-2 已決定）。`SPEC-4`

### 2.3 程式

依呼叫方向：Action → 存檔流程 → 進度條 → 語系。

1. **存檔 Action**（`SaveProjectFileAction`）：只負責存檔對話框、進度條與顯示結果；存檔流程交給 SPEC-6 的類別，訊息由本類別的 `internal static` 方法組成（SPEC-6）。符合 AUTO-24118 的 Action 架構：存檔對話框與進度條的 owner 取自 `EditorContext`，不引用 `MyApp.MainForm`；進度條在顯示結果前關閉，`OnEnd` 再確保釋放；存檔對話框按取消即 `End()`（SPEC-1）；存檔對話框標題改由語系檔取得（原為寫死的中文）。`IsSaveSuccess`、`SavedFileName`、`ActionCompleted` 的意義不變。`SPEC-5`
2. **存檔流程**（`MyCAM/Helper/FileIO/SaveProjectFileHelper`）：依原報告的流程與錯誤處理，對外以列舉回報結果（原實作的 `SaveResult`：`Success`、`PrepareProjectDataFailed`、`PathLengthExceeded`、`WriteTempFileFailed`、`VerifyTempXmlFailed`、`VerifyTempHashFailed`、`UpdateProjectFileFailed`、`VerifyProjectXmlFailed`、`VerifyProjectHashFailed`，另加 `UnexpectedError`），連同例外、保留的備份檔與暫存檔路徑、暫存檔清理失敗；準備專案資料（轉 DTO）由呼叫端傳入的委派在流程內執行。進度回報的回呼拋出的例外不視為某個階段失敗，清理暫存檔後以 `UnexpectedError` 回報，顯示「儲存檔案時發生錯誤」，與原實作相同。第 1 節第 4 項的訊息由 Action 的 `internal static` 方法依結果組成並交給顯示的委派，不需建立 Action；語系檔維持以 Action 的類別名稱讀取。測試工具因此不需建立 `Viewer` 等畫面物件即可驗證全部 14 個情境（DEC-4：訊息組成與準備 DTO 改為可單獨測試）。序列化方式與原本相同，存出的 `.sfa` 與移植前逐位元組一致。**需人工確認**：原報告已審核的實作規劃把準備 DTO 與訊息組成放在 Action 的實例方法，此處調整位置以便測試（重點對象清單第 5 類，DEC-4 已決定；規劃時細節有調整，見 DEC-4）。`SPEC-6`
3. **存檔進度條**（`LoadingBarInfo`、`LoadingHelper`、`LoadingBarManager`）：新增 `LoadingWorkflow.ProjectSave`、`ShowProjectSave( 檔名 )` 與原報告的 10 個步驟；`ProjectSaveComplete` 為 100%。比照 master 的轉出 NC，在 `CreateWorkflow` 開頭以獨立方法提早回傳，不改動其他流程的定義；與轉出 NC 的列舉、文字並存。`SPEC-7`
4. **語系**：`SaveProjectFileAction_*.xml` 新增第 1 節第 4 項的訊息，`LoadingProgress_*.xml` 新增進度條文字，zh-TW、zh-CN、en-US、ru-RU 同步；既有 ID 不變。程式內的預設文字為 zh-TW。`SPEC-8`
5. **規範修正**：移植的程式依現行 C# 規範修正命名（型別前綴、`Array` 後綴）、存取修飾詞與編譯警告（未使用的例外變數），不改變行為。`SPEC-9`

## 3. 相容性異動

輸入：無。`.sfa` 讀取不變；語系檔只新增 ID，客製語系檔沒有新 ID 時顯示程式內的預設文字。

輸出：

1. **存檔時可能留下暫存檔或備份檔**：在正式檔的資料夾留下 `<正式檔名>.<GUID>.tmp` 或 `.bak`，訊息列出路徑供使用者手動處理。舊內容的位置依結果而定：
   1. 更新正式檔之前失敗：正式檔維持舊內容。
   2. 更新後檢查正式檔失敗：正式檔為未通過檢查的新內容，舊內容在 `.bak`。
   3. 成功但清除備份檔失敗：存檔成功，`.bak` 為舊內容，可刪除。
   4. 其他成功情況不留下側檔。
2. **存檔對話框按取消即結束存檔功能**：原本不結束，要等下一個功能插斷；只影響 Action 狀態，沒有寫檔。
3. **檔名過長不再存檔**：正式檔名超過 218 個 UTF-16 碼元時存檔失敗並提示；原本可存。

`.sfa` 內容與格式不變。

## 4. REQ 對照

| REQ | SPEC |
| --- | --- |
| REQ-1 存檔完整性 | SPEC-6 |
| REQ-2 存檔進度條 | SPEC-5、SPEC-7、SPEC-8 |
| REQ-3 錯誤處理與通知 | SPEC-5、SPEC-6、SPEC-8 |
| REQ-4 符合現行架構與規範 | SPEC-5、SPEC-7、SPEC-8、SPEC-9 |
| REQ-5 存檔流程的長期測試 | SPEC-2、SPEC-3 |
| REQ-6 檔案對話框按取消即結束 | SPEC-1、SPEC-4、SPEC-5 |
