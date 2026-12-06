# EditorActionCheck

檢查 Editor 與 Action 行為的自動測試程式：在隱藏桌面建立主視窗，以程式放入測試路徑，驅動入口、選取與 dialog，檢查目前 Action、dialog、tree、選取、入口使能與資料。

## 1. 範圍

1. dialog 的使用者操作以發出 dialog 事件或設定控制項模擬；畫布的點選以程式送出滑鼠與鍵盤事件。
2. 需要真實滑鼠（拖曳、雙擊的手感）或目視（顯示、前景、樣式）的操作不在工具內，以人工測試補足。
3. 隱藏桌面中 3D 畫面是空白的，但畫布仍能投影與點選，足夠檢查需要的狀態。

## 2. 建置與執行

在 repo 根目錄的 Visual Studio Developer PowerShell 執行；`MyCAM\bin\<組態>` 需備妥執行期檔案（`FCLTool.dll`、`PostTool.dll`、`Custom/` 與 `CopyRef.bat` 複製的檔案，見[工作目錄](../../.github/setup/workspace.md)）。

```powershell
.\Build.bat Debug
msbuild .\Tools\EditorActionCheck\EditorActionCheck.csproj /t:Build /p:Configuration=Debug
.\Tools\EditorActionCheck\bin\Debug\EditorActionCheck.exe
```

1. 參數：`-Configuration Debug|Release` 指定受測的 `MyCAM\bin\<組態>`（預設與工具本身的組態相同）；`-Visible` 改在可見桌面執行，用於觀察卡住的案例。Release 把上述指令的 `Debug` 都換成 `Release`。
2. 不需要自行設定 PATH：工具把 `reference` 下的 OCCT 與 `reference\libccd\bin`（`FCLTool.dll` 的相依）加入 PATH。
3. 輸出：每個案例一行 `PASS` 或 `FAIL` 加案例名稱，`FAIL` 之後列出不符的預期或例外；最後一行為 `<案例數> cases, <失敗數> failed`。
4. 結束碼：0 全部通過、1 有案例失敗、2 無法執行（找不到 `MyCAM.exe`、無法建立隱藏桌面、參數錯誤）。
5. 輸出中的 `wglMakeCurrent() has failed` 等 OpenGL（TKOpenGl）訊息來自隱藏桌面沒有繪圖環境，不影響結果。
6. 卡住時：每個案例開始前在 stderr 印出 `RUN <案例名稱>`，最後一行 `RUN` 即卡住的案例。

## 3. 運作方式

1. 檢查在以 `MyCAM\bin\<組態>` 為應用程式目錄的 AppDomain 中執行，讓 MyCAM 如同從該目錄啟動般讀到 `Custom/`、設定與組件；工具本身不複製參考的組件。
2. UI 執行緒在建立任何視窗前切到隱藏桌面，主視窗與 dialog 不出現在螢幕上、不搶焦點；多個執行各用自己的桌面。
3. 主視窗顯示後依序執行所有案例；失敗的案例不中斷後續案例。
4. 結束時直接結束程序，不關閉主視窗：關閉會詢問是否儲存變更的專案，隱藏桌面上無人回答。
5. MyCAM 以 `InternalsVisibleTo` 開放 `internal` 成員，工具以型別直接存取；只有 `private`、`protected` 成員以反射存取（`Reflect.cs`）。

## 4. 案例檔案

案例依 `CheckRunner.RunCases` 的順序執行，後面的案例沿用前面留下的狀態（主視窗、測試路徑）。TEST 編號為 AUTO-24118 `Plan.md` 的編號，各檔開頭的註解寫明檢查的規則。

| 檔案 | 檢查內容 | TEST |
| --- | --- | --- |
| `ArchitectureCases.cs` | Action 的基底歸屬、選取元件不是 Action、建構子、不引用主視窗與 tree 的 `Enabled`、不改選取（反射與 IL） | TEST-1 |
| `FeasibilityCases.cs` | 建立測試路徑，確認能以 tree 與畫布選取、從入口取得 Action 與 dialog；其他案例的前提 | — |
| `ActionFlowCases.cs` | 結束方式與插斷、`End` 只執行一次 | TEST-2 |
| `SelectionStateCases.cs` | 共用選取與 tree 的啟停、選取的鍵盤操作 | TEST-7 |
| `EntryEnableCases.cs` | 入口使能、入口驗證、CAD 入口 | TEST-5 |
| `HandshakeCases.cs` | Editor 與主視窗的狀態事件 | TEST-10 |
| `PathListCases.cs` | 路徑清單異動的事件與 Editor 的反應 | TEST-6 |
| `PathTargetCases.cs` | 以選中路徑為對象的 Action：資料生效、多選寫入、選取跟隨、dialog 回填、補償整批拒絕 | TEST-2、TEST-3、TEST-4、TEST-6、TEST-8、TEST-11 |
| `PointEditCases.cs` | 編輯路徑點的 Action：路徑點跟隨對象、正在編輯的路徑點不到、回填、資料生效 | TEST-3、TEST-6、TEST-8 |
| `FeaturePickCases.cs` | 在零件上選特徵或操作操縱器的 Action：tree 與選取、Esc、明確結束點、回填 | TEST-2、TEST-3、TEST-7、TEST-8 |
| `DirectActionCases.cs` | 直接繼承 `EditActionBase` 的 Action：進入/退出、模型縫補、路徑排序 | TEST-3、TEST-9 |

共用部件：

| 檔案 | 用途 |
| --- | --- |
| `Program.cs`、`CheckRunner.cs`、`HiddenDesktop.cs` | 建立 AppDomain、PATH 與隱藏桌面，啟動主視窗並執行案例 |
| `CaseList.cs` | 依序執行具名案例、輸出結果；`CaseList.Check` 判定預期 |
| `MainWindowDriver.cs` | 以使用者的方式操作主視窗（選單、工具列、tree、畫布）並讀取 Editor 狀態 |
| `TestSession.cs`、`TestPathFactory.cs` | 各案例共用的主視窗與測試路徑（不依賴零件，每類路徑兩條） |
| `ActionEntry.cs` | CAM 入口與它接受的選取 |
| `DialogEventCounter.cs` | 計數 dialog 往 Action 發出的事件 |
| `ModalDialog.cs` | 回答 UI 執行緒上的訊息方塊與檔案對話框 |
| `ILReferenceScanner.cs`、`Reflect.cs` | 讀取 IL 的引用、以反射存取非公開成員 |

## 5. 新增案例

1. 在對應主題的 `*Cases.cs` 以 `caseList.Add( "<案例名稱>", () => ... )` 加入，名稱寫清楚檢查的行為；以 `CaseList.Check( 條件, 訊息 )` 判定，訊息寫出預期與實際的差異。
2. 新主題另開 `*Cases.cs`：檔案開頭註解寫明檢查的規則，在 `CheckRunner.RunCases` 加入呼叫，並加入 `EditorActionCheck.csproj` 的 `Compile` 清單；同步本文件第 4 節。
3. 案例結束時恢復共用狀態（結束 Action、還原選取），或註明後續案例依賴它留下的狀態。
4. 新增案例時故意做出違規（如拿掉被檢查的規則），確認案例會失敗再還原。
