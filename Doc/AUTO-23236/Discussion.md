# 討論紀錄

| DEC | 結論 |
| --- | --- |
| DEC-1 | 規格與範圍沿用原研發報告，本議題只確認程式與文件一致，並符合現行規範與架構 |
| DEC-2 | 存檔對話框按取消即結束 Action；檔案對話框取消即結束寫入 Editor 與 Action 規範，修訂 AUTO-24118 DEC-53 的存檔取消行為 |
| DEC-3 | 長期測試新增獨立工具 `Tools/SaveProjectFileCheck`，並在檢查表加一列 |

## DEC-1 範圍

原實作已依[原研發報告](Appendix/OriginalReport.md)審核完成，本議題是移植到 master。**人決定：規格與範圍不變，只確認程式與文件說的一致，並且規格與架構符合目前最新的規範；測試依現行測試規範規劃長期性與議題限定測試。**

## DEC-2 存檔對話框按取消

原實作把存檔對話框按取消改為結束 Action；master 依 AUTO-24118 DEC-53 保留既有行為（取消後不結束，等下一個功能插斷），`EditorActionCheck` 有案例檢查。盤點其他檔案 Action：讀檔、環形件的開檔對話框與 DXF 匯入的參數對話框按取消都已結束 Action，只有存檔不結束。AI 建議沿用 master 的行為以維持範圍。

**人決定：採用原實作，按取消即結束。**理由：按取消就是明確告知要退出 Action；雖然與 Editor 與 Action 規範第 3 節第 2 項「有 dialog 時以關閉 dialog 結束」的一般形式不同，但檔案對話框本身是特例。**此特例寫入規範，讓規則先合理；日後另有議題調整。**本決策修訂 AUTO-24118 DEC-53 中「存檔在檔案對話框按取消時 Action 不結束」的行為，`EditorActionCheck` 的對應案例一併修改。

## DEC-3 長期測試的位置

原測試程式以替身取代 `EditActionBase`、`MyApp` 等，與 AUTO-24118 後以 `EditorContext` 建構的框架不相容。**照 AI 建議：新增獨立工具 `Tools/SaveProjectFileCheck`，比照 `ContourCompensationCheck` 經 `InternalsVisibleTo` 參考建置好的 `MyCAM.exe`，以真實的 `SaveProjectFileHelper` 執行情境，故障由進度回報的回呼注入；檢查表加一列，修改存檔流程時必跑。**另一選項「加進 `EditorActionCheck`」不採用：要在隱藏桌面啟動整個主視窗，執行較慢，故障注入也較難。
