# 工作目錄

讓一個工作目錄（主 checkout、clone 或 worktree）建置後能執行的準備。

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

新的 clone 或 worktree 第一次建置前的準備。

1. 未追蹤的檔案不會出現在新工作目錄，需要由既有的工作目錄複製：`MyCAM/bin/<組態>/` 下的 `FCLTool.dll`、`PostTool.dll` 與 `Custom/`。這些檔案列在 repo 根目錄的 `.worktreeinclude`，Claude Code 建立 worktree 時會自動複製；其他情況手動複製。
2. 第一次[建置](build.md)後執行 `CopyRef.bat`（見執行期檔案一節）。
3. 新工作目錄沒有 `.vs/`，`FCLTool` 會回到載入狀態；以 Visual Studio 開啟方案後需再卸載一次，或只用 `Build.bat` 建置（原因見[建置的 FCLTool](build.md#fcltool)）。
