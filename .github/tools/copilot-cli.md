# Copilot CLI

GitHub Copilot CLI 的安裝、登入與載入方式；不使用的成員不需要讀。

## 1. 安裝與登入

1. 從 GitHub `github/copilot-cli` 的 release 下載 `copilot-win32-x64.zip`，核對 release 公布的 SHA256 後解壓；不需要 Node.js。
2. 解壓到 `%LOCALAPPDATA%\Programs\CopilotCli\`；放在其他位置時，以環境變數 `COPILOT_CLI_PATH` 指向 `copilot.exe`，或加入 `PATH`。
3. 執行 `copilot login --device-code`，以有 Copilot 授權的帳號登入一次；組織須開啟 Copilot CLI 政策。
4. 在 repo 根目錄執行 `copilot instruction list`，應列出 `copilot-instructions.md`。

## 2. 與 VS Copilot 的差異

1. CLI 除了 `copilot-instructions.md`，另讀 `CLAUDE.md` 與其 `@` 引用；兩者載入的指引不同，CLI 的行為不能代替 VS 的驗證。
2. VS Copilot 的 Agent 本身是內建的 Copilot CLI，會把 `COPILOT_HOME` 等環境變數傳給子程序；從 VS Copilot 中直接執行另裝的 CLI 時，先清除這些變數，否則會找不到登入資訊。
