# Copilot CLI

以 GitHub Copilot CLI 當委託 review 的 reviewer 時讀本文件；不使用的成員不需要讀。委託的步驟在 `review` skill。

## 1. 安裝與登入

1. 從 GitHub `github/copilot-cli` 的 release 下載 `copilot-win32-x64.zip`，核對 release 公布的 SHA256 後解壓；不需要 Node.js。
2. 解壓到 `%LOCALAPPDATA%\Programs\CopilotCli\`；放在其他位置時，以環境變數 `COPILOT_CLI_PATH` 指向 `copilot.exe`，或加入 `PATH`。
3. 執行 `copilot login --device-code`，以有 Copilot 授權的帳號登入一次；組織須開啟 Copilot CLI 政策。
4. 在 repo 根目錄執行 `copilot instruction list`，應列出 `copilot-instructions.md`。

## 2. 執行 review

1. 以 `review` skill 資料夾的 `Invoke-CopilotReview.ps1` 在工作目錄（主 checkout 或 worktree）執行：
   1. `-ListModels`：列出可用的模型、費用等級與各模型支援的推理強度，供人決定。
   2. `-Model <模型> -Effort <推理強度>`：依 `REVIEW-REQUEST.md` 執行 review，結束後列出工作樹的異動與請求檔狀態；HEAD 或分支變動、或狀態不是 `狀態：完成` 時回傳失敗。
2. 腳本以全部允許的權限（`--allow-all`）執行，避免中途一再詢問；限制只靠請求檔的 reviewer 規則，所以結束後必須確認異動只有報告檔與請求檔。
3. VS Copilot 的 Agent 本身是內建的 Copilot CLI，會把 `COPILOT_HOME` 等環境變數傳給子程序，直接執行另裝的 CLI 會找不到登入資訊；腳本會先清除這些變數，所以 VS Copilot 也能當施工方委託。

## 3. 與 VS Copilot 的差異

1. CLI 除了 `copilot-instructions.md`，另讀 `CLAUDE.md` 與其 `@` 引用；兩者載入的指引不同，CLI 的行為不能代替 VS 的驗證。
