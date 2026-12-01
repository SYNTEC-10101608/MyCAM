# 安裝

每台開發電腦一次的安裝。

1. Visual Studio 2026 18.12 以上。
2. 工作負載「.NET 桌面開發」，並在個別元件確認已勾選 .NET Framework 4.8 與 4.8.1 的目標套件（targeting pack）：方案中的 C# 專案兩種目標版本都有。
3. MSVC v143 建置工具：`PostTool`、`FCLTool` 的 `PlatformToolset` 為 v143，VS 2026 預設的 v145 無法建置。
