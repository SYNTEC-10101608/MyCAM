# ContourCompensationCheck

檢查輪廓補償（封閉與非封閉輪廓的尺寸補償、法向補償）、專案資料相容性及 NC 輸出的自動測試程式。

## 建置與執行

在 repo 根目錄的 Visual Studio Developer PowerShell 執行；需備妥專案既有的 OCCT 執行期，並先建置 `PostTool` 的 Debug x64 組態。

```powershell
msbuild .\PostTool\PostTool.vcxproj /t:Build /p:Configuration=Debug /p:Platform=x64
msbuild .\Tools\ContourCompensationCheck\ContourCompensationCheck.csproj /t:Build /p:Configuration=Debug /p:Platform=AnyCPU
$env:PATH = (Resolve-Path .\MyCAM\bin\Debug).Path + ";" +
    (Resolve-Path .\reference).Path + ";" +
    (Resolve-Path .\reference\OCC7.6.0-vc14-64CompilationResults).Path + ";" +
    (Resolve-Path .\reference\OCCT_3rdparty).Path + ";" + $env:PATH
.\Tools\ContourCompensationCheck\bin\Debug\ContourCompensationCheck.exe
```

成功時印出 `Contour compensation checks passed.` 並以結束碼 0 結束；失敗時印出例外並以結束碼 1 結束。

Release 測試可將測試專案的 `Configuration` 與執行檔路徑改為 `Release`。測試輸出目錄沒有 `PostTool.dll` 時，上述 PATH 會優先使用 Debug 版，即使 `MyCAM\bin\Release` 已有 DLL 也不等於驗證 Release 版。若需測試 Release 版，先建置該 DLL，並將 PATH 中的 `MyCAM\bin\Debug` 改為 `MyCAM\bin\Release`。
