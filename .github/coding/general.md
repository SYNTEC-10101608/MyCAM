# 開發規範：通用

適用於本 repo 所有原始碼與設定檔。格式類規則已寫入 `.editorconfig`，衝突時以 `.editorconfig` 為準。

## 檔案與編碼

1. `.cs`、`.c`、`.cpp`、`.h`、`.hpp`：UTF-8 **with BOM**，CRLF，檔尾保留一個換行。
2. `.bat`、`.cmd`：UTF-8 **without BOM**，CRLF。
3. XML 類（`.xml`、`.resx`、`.config`、`.csproj`、`.sln` …）：UTF-8 with BOM，CRLF。
4. 縮排使用 **tab**（寬度 4）；一行不超過 120 字元；行尾不留空白；不連續空兩行以上。
5. 資料夾與檔案名稱：英文 PascalCase，只允許 `A-Z a-z 0-9 _ - .`，不得有空白或中文。
6. 程式碼中引用的路徑與檔名，大小寫必須與實際檔案完全一致。

## 註解

1. 註解使用**英文**，以 `//` 撰寫，`//` 後空一格；不使用 `/* */`。
2. 註解放在被說明程式碼的**正上方**；若上方緊接其他陳述式，先空一行。
3. 註解說明「為什麼」與意圖，不重述程式碼字面意思。
4. 方法超過數個步驟時，以註解標示各段落（先寫段落註解再寫實作）。
5. 判斷條件的理由不明顯時，在 `if` / `else if` / `else` 上方註解原因；錯誤檢查的 `if` 註解錯誤情境（如 `// index out of range`）。
6. 註解中不放被註解掉的程式碼；不用的程式碼直接刪除。
7. Production Code 不引用文件、測試或規範條目（如 `REQ-1`、`TEST-3`、文件路徑），因為文件日後可能與程式失去同步；難以從程式碼解釋的特例，最多留 `// <議題編號>: <原因>`。

## 修改既有程式碼

1. 新增與修改的程式碼採新規範。
2. 同一方法新舊混用到難以閱讀時，可將整個方法改為新規範；格式調整獨立 commit。
3. 不修改本次沒有動到的方法。

## 專案：MyCAM

本章為 MyCAM 限定的規則；規範搬到其他專案時只替換本章。

### 技術約束

1. C# 專案為 .NET Framework 4.8 / 4.8.1，語言版本 C# 7.3，不使用更新版本的語法。
2. C++ 專案（`PostTool`、`FCLTool`）以 P/Invoke 供 C# 呼叫，屬底層、很少修改。
3. `reference/` 是第三方依賴：異動屬相容性異動，須在 SPEC 寫明，且屬於常駐重點對象清單的項目。

### 新增使用者操作

1. 新功能通常是「Action + Dialog」：在 `Editor/Action/CAD` 或 `CAM` 新增 Action 類別，必要時在 `Editor/Dialog` 新增對應的 `*Dlg`。
2. 參考同目錄既有 Action 的寫法（啟動 / 結束流程、選取處理、與 Dialog 的互動），保持一致。

### 多語系

1. 字串檔位於 `Language/<類別名稱>_<語系>.xml`，每個語系一個檔案（目前有 `zh-TW`、`zh-CN`、`en-US`、`ru-RU`）；zh-TW、zh-CN 為主要維護的語系。
2. 程式中取字串時，以自己的類別名稱建立 `new LanguageManager.LanguageManager( "AddPathDlg" )`，再以 `TryGetString( "Id", DEFAULT_TEXT )` 取得，`DEFAULT_TEXT` 為類別內的 `const string`。
3. 新增或修改使用者可見的文字時，`Language/` 中所有語系的 XML 都要同步新增 / 修改。

### 日誌與訊息

1. 顯示給使用者的訊息使用 `MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Warning )`（`Hint` / `Warning` / `Error`）。
