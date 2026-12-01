# UICheck

UI 風格的檢查工具；規則名稱與內容寫在各檢查腳本開頭。

## 1. 指令

從專案根目錄執行（PowerShell）：

| 指令 | 用途 |
| --- | --- |
| `.\Tools\UICheck\UICheck.bat` | 靜態檢查，只讀原始碼，不需建置。 |
| `.\Tools\UICheck\UICheck.bat runtime [截圖資料夾]` | 先跑靜態，再以 Debug 建置結果開啟所有畫面，在 zh-TW、zh-CN 下檢查執行時版面、數值框操作與主視窗。先依[建置](../../.github/setup/build.md)與[工作目錄](../../.github/setup/workspace.md)備妥 Debug 建置與執行期檔案，並需要截圖環境（第 2 節）。 |
| `.\Tools\UICheck\DesignerDiff.ps1 -Base HEAD` | 列出工作樹相對於 HEAD 的 Designer 語意差異，不改檔；加 `-Head <版本>` 可比對兩個版本；review 時使用。 |
| `.\Tools\UICheck\FixTabOrder.ps1 -Only PatternSettingDlg` | 按版面重排指定畫面的 `TabIndex`，**會寫回 Designer 檔**；省略 `-Only` 會處理所有受支援的畫面。執行後以 `git diff` 檢查異動。 |

## 2. 截圖環境

### 2.1 規格螢幕

UI 的執行時檢查（`Tools\UICheck\UICheck.bat runtime`）在**規格螢幕**上執行：1920×1080、縮放 100%（96 DPI）、有工作列。產品依螢幕的工作區域最大化主視窗、置中與限制對話框，所以要在與目標機台相同的螢幕上檢查。直式不需要另外的螢幕：`MainLayout` 只看主視窗的長寬比，檢查在同一個螢幕上把主視窗設成高大於寬。

### 2.2 電腦分類

| | 終端機 | 一般工作電腦 |
| --- | --- | --- |
| 定義 | 螢幕無人操作的測試機，以遠端工具操作；視為闔蓋、持續插電 | 同仁平常在用的電腦 |
| 標記 | 使用者環境變數 `MYCAM_UICHECK_UNATTENDED=1` | 使用者環境變數 `MYCAM_UICHECK_UNATTENDED=0` |
| 主視窗截圖 | 可見桌面，3D 畫面也會呈現 | 隱藏桌面，不佔用螢幕；3D 畫面空白 |
| 沒有規格螢幕時 | 檢查中止（exit 2）；由人安裝常駐的 VirtualDrivers VDD 當規格螢幕（2.5） | 檢查期間以 Parsec VDD 加入虛擬副螢幕，結束即移除 |
| 其他設定 | 筆電的「蓋上螢幕時」（插電）設為「不做任何事」 | — |

終端機不用 Parsec：加入螢幕時 Windows 可能套用記住的配置改動既有螢幕，無人能即時處理。一般工作電腦不用常駐 VDD：它會永久改變同仁的螢幕配置。

標記沒有設定（或不是 0、1）時，`runtime` 不執行任何檢查，印出兩類的說明與設定指令後結束（exit 2）。以 `setx MYCAM_UICHECK_UNATTENDED 1`（或 `0`）設定一次，開新的終端機後生效。AI 執行時遇到這個結束，回到對話向人說明原因，問這台屬於哪一類，經人確認後代為設定再重跑。

### 2.3 兩種虛擬螢幕驅動

| | VirtualDrivers VDD | Parsec VDD |
| --- | --- | --- |
| 螢幕存在的時間 | 驅動啟用就一直在，重開機後也在 | 只在檢查期間（工具持續通知驅動時）存在，中斷約一秒即移除 |
| 用途 | 沒有規格螢幕的終端機：常駐的規格主螢幕 | 沒有規格螢幕的一般工作電腦：檢查期間的副螢幕 |
| 安裝 | 系統管理員權限，一次（2.5） | 系統管理員權限，一次：`winget install Parsec.ParsecVDD` |

已有規格螢幕的電腦兩者都不需要。

### 2.4 選螢幕的順序與狀況

檢查工具不更動既有的螢幕。同一台電腦上，用到規格螢幕的檢查一次只跑一項，後啟動的等前一項結束；同時執行的多個 `runtime` 會輪流使用螢幕，各項結果不受影響。`CheckRuntimeLayout.ps1 -CurrentScreen` 不經過規格螢幕，也不排隊。沒有指定截圖資料夾時，主視窗截圖存到各次執行自己的暫存資料夾（開始時印出位置）；同時執行又指定同一個資料夾會互相覆寫。

1. 主螢幕是規格螢幕就用主螢幕，否則用其他規格螢幕；這一步不看終端機標記（但 `runtime` 開始前要求標記已設定，見 2.2）。
2. 都不是時（例如 1920×1080 但縮放 125%、筆電 1366×768），依 2.2 的「沒有規格螢幕時」處理。

| 情況 | 處理 |
| --- | --- |
| 一般工作電腦沒裝 Parsec VDD、也沒有規格螢幕 | 中止（exit 2）並提示安裝指令 |
| 加入虛擬螢幕前讀不到既有螢幕的縮放 | 中止（exit 2），不加入：事後無法確認既有螢幕是否被改動 |
| 使用的螢幕沒有工作列 | 中止；開啟「設定 > 個人化 > 工作列 > 工作列行為 > 在所有顯示器上顯示我的工作列」 |
| 加入虛擬螢幕時 Windows 改動了既有螢幕（套用記住的配置，例如把虛擬螢幕設為主螢幕） | 中止並移除虛擬螢幕，Windows 隨即還原；以 Windows 顯示設定把該組合排成虛擬螢幕在右、原主螢幕不變一次即可 |
| 檢查期間其他 Parsec 用戶端（如 Parsec 遠端桌面）也加入虛擬螢幕 | 工具無法分辨哪個是自己加的，可能設定到對方的螢幕；檢查期間不要讓其他 Parsec 用戶端加螢幕 |
| 以遠端桌面（RDP）連線執行 | 遠端桌面工作階段看不到虛擬螢幕，改在本機或以 AnyDesk 等操作本機畫面的工具執行 |
| 闔蓋的筆電 | 不要以顯示設定卸離面板：闔蓋時無法再掛回 |

### 2.5 常駐虛擬螢幕的安裝

只用於沒有規格螢幕的終端機（2.2）：安裝 VirtualDrivers VDD 並設定只輸出 1920×1080，再與原本的螢幕設為「同步顯示」，讓程式只看到一個規格螢幕。需要系統管理員權限，每台安裝一次。


1. 取得：`winget install VirtualDrivers.Virtual-Display-Driver`。只把驅動檔與 `devcon.exe` 解壓到
   `%LOCALAPPDATA%\Microsoft\WinGet\Packages\VirtualDrivers.Virtual-Display-Driver_*`，不會安裝驅動；以下路徑相對於這個資料夾。
2. 設定檔（安裝驅動之前）：把 `SignedDrivers\x86\VDD\vdd_settings.xml` 複製到 `C:\VirtualDisplayDriver\`，改成 1 台螢幕
   （`<monitors><count>1</count></monitors>`）、`<resolutions>` 只留 1920×1080、更新率 60。
3. 安裝驅動：以系統管理員身分在上述資料夾執行下列指令，Windows 詢問是否安裝裝置軟體時選「安裝」。

   ```
   Dependencies\devcon.exe install SignedDrivers\x86\VDD\MttVDD.inf Root\MttVDD
   ```

4. 顯示設定：新螢幕掛上後，在「設定 > 系統 > 顯示器」把它與原本的螢幕（如筆電面板）設為「在這些顯示器上同步顯示」，
   解析度 1920×1080、比例 100%。程式只看到一個 1920×1080 的螢幕，實機與遠端工具看到同一個畫面；實體螢幕解析度較低時畫面會縮小，截圖不受影響。
5. 確認：`Tools\UICheck\UICheck.bat runtime` 開始時印出的 `[display]` 一行為 1920×1080、96 DPI，且有工作列。
6. 不要選「僅在 2 上顯示」：實體螢幕會變黑。已變黑時按 Win+P，以方向鍵「上」移到最上方的「僅電腦螢幕」再按 Enter，畫面恢復後重做第 4 步。
7. 移除：以系統管理員身分在上述資料夾執行 `Dependencies\devcon.exe remove Root\MttVDD`。
