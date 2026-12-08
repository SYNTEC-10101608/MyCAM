# 檢查與測試

## 1. 檢查表

以修改範圍查出必跑的檢查：自我 review 與 review 的門檻以實際的 diff 查，修改過程中可隨時執行。符合多列時各列都要通過。新增檢查時在本表加一列。

| 修改範圍 | 必跑檢查 | 通過條件 |
| --- | --- | --- |
| C# 程式 | `Build.bat Debug`、`Build.bat Release`（見[建置](../setup/build.md)） | 建置成功 |
| C++ 專案 | 該專案單獨建置 Debug、Release（`/p:Platform=x64`） | 建置成功 |
| 畫面：`*.Designer.cs`、畫面的 `*.cs`、`*.resx` | `Tools\UICheck\UICheck.bat`；新增畫面或改版面時另跑 `runtime`（見 [UICheck](../../Tools/UICheck/README.md)） | 全部通過 |
| Editor 與 Action：`MyCAM/Editor/**` | `Tools\EditorActionCheck`（建置與執行見 [EditorActionCheck](../../Tools/EditorActionCheck/README.md)） | 全部通過 |
| 存檔流程：`MyCAM/Helper/FileIO/SaveProjectFile*.cs`、`MyCAM/Editor/Action/CAD/SaveProjectFileAction.cs` | `Tools\SaveProjectFileCheck`（建置與執行見 [SaveProjectFileCheck](../../Tools/SaveProjectFileCheck/README.md)） | 全部通過 |
| 使用者可見文字 | 比對 `Language/` 中所有語系的 XML | 每個語系都已同步 |
| 指引與議題文件 | `Tools\GuidelineCheck\GuidelineCheck.bat -Issue <議題資料夾>`（見 [GuidelineCheck](../../Tools/GuidelineCheck/README.md)）；抽查同一規則是否只寫一處（常駐文件通則） | 工具輸出 PASS；抽查沒有重複的條文 |

## 2. 怎樣算測過

1. 檢查表中對應的必跑檢查全部通過，且議題 `Plan.md` 的每個 TEST 都有最終一次的執行結果。
2. 未通過時修正後重跑，結果只記最終一次。

## 3. 怎麼寫測試

1. 每條 SPEC 至少有一個 TEST。
2. 測試條件涵蓋下列六類，不適用的寫明理由：
   1. 合理輸入：正常的使用方式與資料。
   2. 不合理輸入：格式錯誤、超出範圍、不該出現的組合。
   3. 邊界：範圍的上下限、數量為 0 或 1、最大值。
   4. 空值：沒有資料、未設定、空字串或 `null`。
   5. 例外與錯誤處理：外部失敗（檔案、連線、權限）時的行為與訊息；多執行緒時的競爭與跨執行緒存取 UI。
   6. 資源釋放：檔案、連線、暫存資料與畫面資源在結束或失敗後都已釋放。
3. 沒有自動測試時以人工測試表示，寫步驟、預期結果、實際結果。
4. BUG 須有重現測試：修正前失敗、修正後通過；無法自動化時寫明人工重現步驟與預期結果。
