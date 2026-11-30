# 建置與執行環境

建置、執行期檔案與新工作目錄的準備。以 Visual Studio 開啟 `MyCAM.sln`，組態使用 `Debug | Any CPU` 或 `Release | Any CPU`。

## 安裝元件

1. Visual Studio 2026 18.12 以上，另外安裝 MSVC v143 建置工具：`PostTool`、`FCLTool` 的 `PlatformToolset` 為 v143，VS 2026 預設的 v145 無法建置。

## FCLTool

1. `FCLTool` 編譯非常耗時，且很少修改。
2. 方案的 `Debug` 組態下，`FCLTool` 對應自訂組態 `FakeDebug`：設定與 `Release` 相同（最佳化、`NDEBUG`、非 Debug 執行階段），只是輸出到 `MyCAM/bin/Debug/`。因此 **Debug 建置方案時 `FCLTool` 仍會以 Release 設定完整編譯**，同樣耗時。
3. 建議做法：
   1. 在 Visual Studio 中將 `FCLTool` **卸載（Unload Project）**。卸載狀態只存在個人的 `.vs/`，不影響其他人。
   2. 各開發機保留一份已建置的 `FCLTool.dll` 於 `MyCAM/bin/Debug/` 與 `MyCAM/bin/Release/`；修改 `FCLTool` 時才重新載入並建置。

## 命令列建置

在 repo 根目錄執行 `Build.bat`，腳本以 `vswhere` 自動找出已安裝的 MSBuild：

| 指令 | 內容 |
| --- | --- |
| `Build.bat` | Debug，只建置 C# 專案（預設，不含 `PostTool` / `FCLTool`） |
| `Build.bat Release` | Release，只建置 C# 專案 |
| `Build.bat Debug all` | Debug，建置整個方案（含 C++，`FCLTool` 很耗時） |

從 PowerShell 或 Git Bash 執行時需加上目前目錄：`.\Build.bat`（PowerShell）、`./Build.bat`（Git Bash）。
`cmd /c Build.bat` 在設有 `NoDefaultCurrentDirectoryInExePath` 的環境（如 Claude Code）會找不到檔案，需寫成 `cmd /c .\Build.bat`。
`CopyRef.bat` 同理。

## 執行期檔案

固定不變的依賴由 `CopyRef.bat` 複製到 `MyCAM/bin/Debug` 與 `MyCAM/bin/Release`（首次建置後執行一次，`reference/` 或 `Language/` 有更新時再執行）：

1. `reference/` 下所有 `*.dll`、`*.exe` → `bin/<組態>/`
2. `Language/` → `bin/<組態>/Resource/Language/`
3. 建立空的 `bin/<組態>/Custom/Language/`（客製語系用）

可客製的設定檔不由 `CopyRef.bat` 處理，依當下需求手動放到 `bin/<組態>/Custom/`：

| 檔案 | 範本來源 | 放置位置 |
| --- | --- | --- |
| 機構參數 | `Machine/MachineData_<機型>Type.mac`（`Spindle` / `Table` / `Mix`） | `Custom/MachineData.mac` |
| 機構模型 | `Machine/<機型>/*.stl` | `Custom/<機型>/`（程式依 `MachineData.mac` 的機型讀取對應資料夾） |
| 客製後處理 | `PostConfig/CustPost.cpf` | `Custom/CustPost.cpf` |

## 新工作目錄

新的 clone 或 worktree 第一次建置前的準備；何時使用 worktree 見 Git 流程。

1. 未追蹤的檔案不會出現在新工作目錄，需要由既有的工作目錄複製：`MyCAM/bin/<組態>/` 下的 `FCLTool.dll`、`PostTool.dll` 與 `Custom/`。這些檔案列在 repo 根目錄的 `.worktreeinclude`，Claude Code 建立 worktree 時會自動複製；其他情況手動複製。
2. 第一次建置後執行 `CopyRef.bat`（見執行期檔案一節）。
3. 新工作目錄沒有 `.vs/`，`FCLTool` 會回到載入狀態；以 Visual Studio 開啟方案後需再卸載一次，或只用 `Build.bat` 建置（原因見 FCLTool 一節）。

## 部署

尚未建立。
