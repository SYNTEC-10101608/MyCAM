# 規範表

以修改的檔案查出要讀的規範：寫程式前以預計修改的檔案查，review 時以實際的 diff 查。一個檔案符合多列時，各列的規範都要讀。新增規範時在本表加一列，或在既有列加上規範檔章節。

| 修改的檔案 | 要讀的規範 |
| --- | --- |
| 所有原始碼、腳本與設定檔 | [通用規範](general.md) |
| `*.cs` | [C#](csharp.md) |
| `*.c`、`*.cpp`、`*.h`、`*.hpp` | [C / C++](cpp.md) |
| 畫面：`*.Designer.cs`、畫面的 `*.cs`、`*.resx`、`CommonUI/**` | [UI 風格](ui-style.md) |
| 工具列圖示：`MyCAM/Resource/IconSource/**` | [UI 風格第 11 節圖示設計](ui-style.md#11-圖示設計) |
| 語系：`Language/*.xml` | [通用規範的多語系](general.md#多語系) |
| `reference/**` | [通用規範的技術約束](general.md#技術約束) |
| 測試程式、議題 `Plan.md` 的測試 | [檢查與測試](testing.md) |
| 議題文件：`Doc/**` | [議題文件](../docs/issue.md) |
| 指引：`.github/**`、`.claude/skills/**`、`CLAUDE.md`、`Tools/*/README.md` | [規範維護](../docs/guideline.md) |
