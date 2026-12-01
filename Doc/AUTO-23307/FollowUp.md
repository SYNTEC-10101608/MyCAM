# 後續處理

## 建置環境

### TODO-1 C++ 專案升級到 v145 工具組

1. 目標：`PostTool`、`FCLTool` 改用 VS 2026 預設的 v145 工具組，新成員不必另裝 v143。
2. 完成條件：兩個 `vcxproj` 的 `PlatformToolset` 改為 v145，Debug / Release 建置通過，五軸逆解與碰撞檢查行為不變；`project/env-build.md` 刪除另裝 v143 的要求。
3. 延後原因：屬程式與建置異動，不在本議題的協作流程範圍（DEC-3）。
4. 建議做法：先升級 `PostTool`（較小）驗證編譯與計算結果，再升級 `FCLTool`；注意 `FCLTool` 的 `FakeDebug` 組態與第三方函式庫是否需要以 v145 重新編譯。

### TODO-5 部署流程規範

1. 目標：定出 MyCAM 的部署流程，寫入 `setup/deploy.md`。
2. 完成條件：`setup/deploy.md` 取代「尚未建立」，寫明部署的步驟與通過條件；需要時在檢查表（`coding/testing.md`）加入部署前的必跑檢查。
3. 延後原因：部署目前與建置包在一起，沒有獨立流程（DEC-5.9）；本議題已完成三回合委託 review，補入新規範要重跑 review（DEC-50）。
4. 建議做法：先盤點現行出版本的實際做法（如 `RLS_` commit 前後的建置與打包）再定規範，依 `docs/guideline.md` 新增規範。

## 文件維護

### TODO-2 使用手冊維護

1. 目標：客戶操作手冊（`Documents/`）恢復維護，並決定是否納入專案指引。
2. 完成條件：手冊與現行功能同步；需要時在指引加入「手冊是否受影響」的判斷與更新方式。
3. 延後原因：手冊目前沒有維護，本議題的指引暫不引用它（DEC-5.8）。
4. 建議做法：與 AUTO-23290 的 TODO-1（使用手冊維護機制）一併處理。

## 流程

### TODO-3 MR 規範與 AI 發 MR

1. 目標：定出 MR 規範，讓 AI 能依規範發 MR。
2. 完成條件：`workflow/git.md` 寫明 MR 的標題、說明、目標版本與發送方式；以一個實際議題驗證 AI 發 MR。
3. 延後原因：MR 規範尚未定案，不在本議題範圍（DEC-19）。
4. 建議做法：與 AUTO-23290 的 TODO-3（GitLab MR 建立自動化）一併處理。

## AI 工具

### TODO-4 VS Copilot 在實際議題中的評估

1. 目標：確認 VS 2026 Copilot（Agent 模式）在實際議題中只載入常駐檔、列出全部 skill，寫程式前會查規範表，各種說法能觸發正確的 skill（原 Plan TEST-12，以及 TEST-13、TEST-14 的 VS 部分）。
2. 完成條件：在後續一個實際議題中以 VS Copilot 執行至少一次開議題、修改 `*.cs` 與 `*.Designer.cs`、自我 review、委託 review、交接，記錄實際讀到的規範與觸發的 skill；不符時依規範維護修正規範或 `tools/vs-copilot.md`。
3. 延後原因：本議題不做純演示性質的測試，改在實際議題執行時評估（DEC-48）。
4. 建議做法：在下一個以 VS Copilot 施工的議題 Plan 中列一個長期性以外的議題限定測試，結果回寫 `tools/vs-copilot.md` 的確認方式。
