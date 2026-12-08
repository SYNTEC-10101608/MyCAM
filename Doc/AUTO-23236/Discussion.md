# 討論紀錄

| DEC | 結論 |
| --- | --- |
| DEC-1 | 規格與範圍沿用原研發報告，本議題只確認程式與文件一致，並符合現行規範與架構 |
| DEC-2 | 存檔對話框按取消即結束 Action；檔案對話框取消即結束寫入 Editor 與 Action 規範，修訂 AUTO-24118 DEC-53 的存檔取消行為 |
| DEC-3 | 長期測試新增獨立工具 `Tools/SaveProjectFileCheck`，並在檢查表加一列 |
| DEC-4 | 準備 DTO 移入存檔流程；訊息組成改為 Action 的 `internal static` 方法；回呼例外以 `UnexpectedError` 回報，讓 14 個情境都能自動測試 |

## DEC-1 範圍

原實作已依[原研發報告](Appendix/OriginalReport.md)審核完成，本議題是移植到 master。**人決定：規格與範圍不變，只確認程式與文件說的一致，並且規格與架構符合目前最新的規範；測試依現行測試規範規劃長期性與議題限定測試。**

## DEC-2 存檔對話框按取消

原實作把存檔對話框按取消改為結束 Action；master 依 AUTO-24118 DEC-53 保留既有行為（取消後不結束，等下一個功能插斷），`EditorActionCheck` 有案例檢查。盤點其他檔案 Action：讀檔、環形件的開檔對話框與 DXF 匯入的參數對話框按取消都已結束 Action，只有存檔不結束。AI 建議沿用 master 的行為以維持範圍。

**人決定：採用原實作，按取消即結束。**理由：按取消就是明確告知要退出 Action；雖然與 Editor 與 Action 規範第 3 節第 2 項「有 dialog 時以關閉 dialog 結束」的一般形式不同，但檔案對話框本身是特例。**此特例寫入規範，讓規則先合理；日後另有議題調整。**本決策修訂 AUTO-24118 DEC-53 中「存檔在檔案對話框按取消時 Action 不結束」的行為，`EditorActionCheck` 的對應案例一併修改。

## DEC-3 長期測試的位置

原測試程式以替身取代 `EditActionBase`、`MyApp` 等，與 AUTO-24118 後以 `EditorContext` 建構的框架不相容。**照 AI 建議：新增獨立工具 `Tools/SaveProjectFileCheck`，比照 `ContourCompensationCheck` 經 `InternalsVisibleTo` 參考建置好的 `MyCAM.exe`，以真實的 `SaveProjectFileHelper` 執行情境，故障由進度回報的回呼注入；檢查表加一列，修改存檔流程時必跑。**另一選項「加進 `EditorActionCheck`」不採用：要在隱藏桌面啟動整個主視窗，執行較慢，故障注入也較難。

## DEC-4 讓存檔流程可單獨測試

原實作把準備 DTO 與訊息組成（`GetSaveErrorMessage`）放在 Action 的實例方法；Action 現在必須以 `EditorContext` 建構（需要 `Viewer` 等畫面物件），測試工具無法建立，驗證不到準備資料失敗與訊息內容。**人決定照 AI 建議：移到存檔流程的類別，Action 只負責對話框、進度條與顯示結果，行為不變（規格審查時決定，同時審查通過 `Spec.md`）。**

規劃時 AI 調整細節（規劃審查時由人再確認）：

1. **訊息組成留在 Action 類別，改為 `internal static` 方法**：通用規範的多語系規定以自己的類別名稱建立 `LanguageManager`；訊息若搬到 helper，語系檔要改名為 `SaveProjectFileHelper_*.xml`，既有的客製語系檔（`SaveFileError` 等 ID）會失效。改為 static 方法同樣不需建立 Action 即可測試，語系檔不變。
2. **回呼例外改以結果回報**：原實作讓進度回報的回呼例外向外拋出，由 Action 的 `catch` 顯示「儲存檔案時發生錯誤」；改由存檔流程清理暫存檔後回報 `UnexpectedError`，使用者看到的訊息相同，測試工具不必複製 Action 的 `try` / `catch`。
