# 議題目標

本文件供規格審查時追溯：讀完即可掌握本議題要解決什麼、做到哪裡為止。

## 1. 現況盤點

### 1.1 痛點

1. **存檔不耐斷電與寫入錯誤**：存檔直接以 `FileMode.Create` 清空並覆寫正式檔，資料可能還在作業系統緩衝區；寫入中斷電、磁碟空間不足或發生例外時，舊檔已被清空、新檔不完整，也沒有通知使用者存檔是否完成。
2. **原實作落後 master**：原分支 `origin/AUTO-23236_f_SavingFileVerfication` 已依[原研發報告](Appendix/OriginalReport.md)完成並審核（需求、規格、測試規劃、實作規劃皆由王棕賢審核），但起點為 `ca76390a`；之後 master 合併了 AUTO-24118（Editor/Action/Dialog 互動框架重構）與 AUTO-23084（轉出 NC 進度條），原分支無法直接合併。

### 1.2 原實作與 master 的差異

1. **Action 框架（AUTO-24118）**：Action 改以 `EditorContext` 建構；清理寫在 `OnEnd()`，不覆寫 `End()`；dialog 與進度條的 owner 取自 `EditorContext`，不引用 `MyApp.MainForm`，由 `EditorActionCheck` 的架構案例檢查。原實作的進度條 owner 用 `MyApp.MainForm`、清理寫在覆寫的 `End()`。
2. **存檔對話框按取消**：master 依 AUTO-24118 DEC-53 保留既有行為（取消後 Action 不結束，等下一個功能插斷），並由 `EditorActionCheck` 的案例檢查；原實作改為取消即結束。原研發報告的規格沒有提到這項修改。
3. **進度條（AUTO-23084）**：master 在 `LoadingWorkflow`、`LoadingStep`、`LoadingText`、`LoadingProgress_*.xml` 同樣位置新增了轉出 NC 的項目；`CreateWorkflow` 改為特殊流程提早回傳（`CreateNCExportDefinitions`）。
4. **規範**：原實作有不符現行 C# 規範的地方（區域變數與參數缺型別前綴、陣列缺 `Array` 後綴、未使用的例外變數造成編譯警告）。
5. **自動測試**：原報告的測試程式 `ProjectFileSave.cs.txt` 不在 repo；它以替身（stub）取代 `EditActionBase`、`MyApp`、`LoadingBarManager` 等，與 AUTO-24118 後的 `EditorContext` 建構方式不相容，無法直接沿用。

## 2. 目標

1. **功能與原報告一致**：存檔流程、進度條、錯誤處理維持原研發報告已審核的規格與範圍，不新增功能。
2. **符合現行架構與規範**：移植到 master 後符合 AUTO-24118 的 Action 架構、現行 C# 與通用規範，且與轉出 NC 進度條並存。
3. **程式與文件一致**：程式行為與 `Spec.md` 逐項相符，原報告與原實作之間的出入在規格中明確定案。
4. **存檔流程有長期測試**：原報告的 14 個測試情境納入 repo 的自動測試，日後修改存檔流程可重跑。

## 3. 範圍

### 3.1 範圍內

1. 原實作的存檔流程（`SaveProjectFileHelper`）、`SaveProjectFileAction` 的修改、存檔進度條與 4 個語系的文字。
2. 依 master 的框架與規範調整上述程式。
3. 存檔流程的自動測試，以及檢查表對應的規範更新。

### 3.2 範圍外

1. 原研發報告以外的存檔行為修改（例如讀檔、自動存檔、其他檔案的寫入）。
2. `.sfa` 檔案格式異動：序列化方式與內容不變。

## 4. 需求

### 存檔完整性 `REQ-1`

1. 依原報告「存檔流程」：先寫入暫存檔並同步到磁碟，驗證 XML 與 SHA-256 後才取代正式檔，取代後再驗證一次；覆蓋舊檔時保留備份，成功後清除。

### 存檔進度條 `REQ-2`

1. 依原報告「進度條顯示」的主階段、子步驟與進度區間顯示存檔進度。

### 錯誤處理與通知 `REQ-3`

1. 依原報告「錯誤處理」：各失敗情境的檔案處置與訊息；存檔成功與否都告訴使用者。

### 符合現行架構與規範 `REQ-4`

1. 存檔 Action 符合 AUTO-24118 的 Action 架構（建構、清理、owner）。
2. 程式符合現行 C# 與通用規範；使用者可見文字 4 個語系同步。
3. 與轉出 NC 等既有進度條流程並存，互不影響。

### 存檔流程的長期測試 `REQ-5`

1. 原報告的 14 個測試情境成為 repo 內可重跑的自動測試，並列入檢查表：修改存檔流程時必跑。
