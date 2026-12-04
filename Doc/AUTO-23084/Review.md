## 索引

| 回合 | 發現數 | 處置摘要 |
| --- | --- | --- |
| 第 1 回合 | 1 | 文件狀態已修正 |
| 第 2 回合 | 2 | 幾何與索引問題已修正 |
| 第 3 回合 | 0 | 修正後回歸檢查 |
| 第 4 回合 | 0 | Rebase 後檢查 |
| 第 5 回合 | 1 | 測試工具及使用說明保留 |
| 第 6 回合 | 1 | 操作錯誤改由 LogPanel 提示，已確認 |
| 第 7 回合 | 1 | 舊尺寸補償行為依 DEC-23 恢復 |
| 第 8 回合 | 0 | 共用舊角點與刪點機制，回溯後回歸檢查 |
| 第 9 回合 | 0 | 未發現新程式問題；final review 因驗證與 commit 門檻未通過 |
| 第 10 回合 | 0 | UI runtime 未完成；final review 仍未通過 |
| 第 11 回合 | 0 | 複查測試工具與 LogPanel；runtime 受螢幕及 OpenGL 問題阻擋 |
| 第 12 回合 | 0 | UI runtime 版面檢查完成；OpenGL 錯誤仍待釐清 |
| 第 13 回合 | 0 | 補測不支援標準圖元，確認 OpenGL 現象可在議題起點重現 |
| 第 14 回合 | 1 | 尺寸補償回退後角點資料遺失，已修正 |
| 第 15 回合 | 0 | 修正後檢查完成，final review 通過 |
| 第 16 回合 | 2 | 刀長失敗保留回退並採人工確認；接點去重方向已修正 |

## 第 1 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `e7e0601f`；受審 HEAD `e7e0601f`（含工作樹變更） |
| 工具與模型 | Copilot SDK in VS Code、gpt-6-luna |
| 日期 | 2026-12-01 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-1 | 6 | 建議 | `Doc/AUTO-23084/Goal.md:1`、`Spec.md:13`、`Implementation.md:1` | 規格確認後，議題文件仍標示為草案或保留待確認的相容性、正負方向描述，容易讓後續施工與 review 誤判確認狀態。已同步更新目標、規格、實作規劃及討論記錄，使其反映已確認決策。 | 已修正 |

### 檢查摘要

1. 門檻：Debug、Release 建置成功，各 3 個警告、0 個錯誤；UI 靜態檢查 34 個 Designer、0 個問題；`ContourCompensationCheck` 全部通過；`git diff --check` 通過。UI runtime 先前通過，並於本回合確認 Designer 畫面無明顯問題；runtime 曾輸出 `wglMakeCurrent()` 高嚴重度訊息，已記錄於 TestPlan，未確認其原因。
2. 需求與範圍：REQ-1～REQ-3 均有對應 SPEC、TEST 與 STEP；實作範圍符合議題目標。使用者已回報補償 UI、選取限制、失敗整批拒絕、標準圖元 NC 及實際工件 NC 手動驗證通過。
3. 功能正確性：檢查補償計算與索引映射、失敗拒絕、資料相容、快取重建、取消還原與 NC 輸出；未發現新的程式缺陷。
4. 規範與設計：程式符合專案既有分層與編碼風格；四語系資源及 Designer 檢查通過，未發現需處置的設計問題。
5. 文件：已依 REV-1 更新過時狀態；測試紀錄保留尚未回報的矩形、多邊形及跑道形人工補償結果，以及 UI runtime OpenGL 訊息。

## 第 2 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `e7e0601f`；受審 HEAD `0ba8184d` |
| 工具與模型 | Copilot SDK subagent；模型未提供 |
| 日期 | 2026-12-01 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-2 | 3 | 必修 | `MyCAM/Helper/CAM/ContourOffsetHelper.cs:330` | 直接連接的法向偏移點仍參與塌陷判斷，連接段方向與切線相反時可能誤刪後續原始點，產生錯誤加工路徑。Reviewer 以切線相差 2°、兩側法向為 `+Z`、`+Y`、補償 `-1 mm` 的案例重現；建議區分直接連接段並補正負補償測試。 | 已修正 |
| REV-3 | 3 | 必修 | `MyCAM/Helper/CAM/ContourOffsetHelper.cs:630` | 接點兩側偏移點距離小於去重容差時，去重保留生成點並移除帶原始索引的出點，可能影響起點與該點的編輯資料。Reviewer 以法向相差 5°、補償 `0.01 mm` 的案例重現；建議保留原始索引與資料並補回歸測試。 | 已修正 |

### 檢查摘要

1. 依使用者決定以唯讀 subagent 審查整個分支，未採用專案建議的 CLI 委託流程；CLI 腳本受系統執行原則限制。
2. Reviewer 的兩個重現使用既有 Debug 組件，當時未獨立確認該組件與受審 HEAD 一致。UI 靜態檢查通過，其餘門檻沿用第 1 回合結果。

## 第 3 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `0ba8184d`；受審 HEAD `0ba8184d`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code、gpt-6.1-terra |
| 日期 | 2026-12-01 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 本回合未發現新問題。獨立 code-review subagent 曾審查 `0ba8184d` 原始版本，未提出發現；本回合另以回歸測試確認並修正先前報告的兩項問題。
2. 重新建置並以回歸測試獨立重現 REV-2（切線相差 2°、法向 `+Z` / `+Y`、補償 `-1 mm`）及 REV-3（法向相差 5°、補償 `0.01 mm`）；未修正時測試失敗，修正後均通過。
3. REV-2 將直接連接段排除於塌陷方向判斷，且全塌陷拒絕只計入實際輪廓段；REV-3 去重時優先保留來源點及其索引。
4. Debug 建置 3 個警告、Release 建置 7 個警告、均為 0 個錯誤；UI 靜態檢查 34 個 Designer、0 個問題；Debug 與 Release 自動補償及 NC 測試通過；`git diff --check` 通過。Release 測試執行時使用 Debug 輸出的 `PostTool.dll`，因 Release 輸出目錄未提供該依賴。
5. 未發現需要另列 FollowUp 的範圍外項目，也沒有需提升至專案指引的通用規則。

## 第 4 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `0a926e30` |
| 工具與模型 | Copilot SDK in VS Code、gpt-6.1-terra |
| 日期 | 2026-12-01 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 已成功 rebase 至 `origin/master` `ca76390a`，無衝突。
2. Rebase 後 Debug、Release 建置各 6 個警告、0 個錯誤；UI 靜態檢查 34 個 Designer、0 個問題；Debug、Release 補償及 NC 自動測試通過；`git diff --check` 通過。Release 測試使用 Debug 輸出的 `PostTool.dll`。
3. 未發現 rebase 引入的新問題。

## 第 5 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c` |
| 工具與模型 | Copilot SDK in VS Code；模型未提供 |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-4 | 6 | 建議 | `Tools/ContourCompensationCheck/ContourCompensationCheck.csproj` | 新增的自動測試工具沒有自己的 `README.md`；使用方式僅記在議題測試規劃，與 Review 文件段及工具文件規範不符，後續維護者不易找到執行方式。人已確認保留工具及 README。 | 已修正 |

### 檢查摘要

1. 門檻：本回合 Debug、Release 主程式建置各 3 個警告、0 個錯誤；UI 靜態檢查 34 個 Designer、0 個問題；Debug、Release 補償及 NC 自動測試通過；議題文件連結及 `git diff --check` 通過。Release 測試仍使用 Debug 的 `PostTool.dll`。
2. UI runtime 與人工操作沿用 [TestPlan.md](TestPlan.md) 的既有結果，本回合未重跑；先前的 `wglMakeCurrent()` 高嚴重度訊息原因仍未釐清。
3. 已比對需求、規格、測試、實作與主要程式差異；未發現新的必修程式問題。工具 README、議題文件與本回合報告尚未提交，final review 尚待人確認。
4. 補充工具 README 後，依其 PATH 設定重跑 Debug、Release 測試並通過；沿用既有 Debug `PostTool.dll`，未重新建置該 DLL。

## 第 6 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code、gpt-6.1-terra |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-5 | 3 | 必修 | `MyCAM/Editor/Action/CAM/PathCompensationAction.cs` | 人工 review 指出補償驗證中的幾何資料不存在或不支援時直接擲出例外；呼叫鏈沒有專案層的 catch，可能中斷互動。人已同意以 LogPanel 提示並拒絕調整，並交由 AI 靜態檢查及自動測試確認。 | 已修正 |

### 檢查摘要

1. 幾何資料遺失或不支援時，顯示路徑編號並拒絕整批候選調整；新增遺失資料的自動回歸案例。
2. Helper 沿用既有核心流程；法向角點、兩階段索引與失敗拒絕仍有專屬處理，不能僅替換偏移方向。未依行數刪除幾何處理。
3. 修正後 Debug、Release 建置分別有 3、6 個警告且均為 0 個錯誤；兩組補償與 NC 自動測試、UI 靜態檢查、四語系訊息及文件檢查通過。Release 測試仍使用 Debug 的 `PostTool.dll`；未重跑 UI runtime 或人工測試。

## 第 7 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c` |
| 工具與模型 | Copilot SDK in VS Code、gpt-6.1-terra |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-6 | 3 | 必修 | `MyCAM/Helper/CAM/ContourOffsetHelper.cs` | 去重優先保留來源點的改動也套用在舊尺寸補償。以尺寸補償 `+1 mm`、角點後相距 `0.0005 mm` 的來源點比較起點與目前版本：舊結果保留生成點 `(0,-1)`、索引 `-2`；新結果保留來源點 `(0.0005,-1)`、索引 `1`。法向補償為零時也會改變位置與索引，與既有結果不變的測試條件不符；不能將此視為已確認的舊程式修正。 | 已修正（回溯至 SPEC-7） |

### 檢查摘要

1. 已逐段比對 Helper，尺寸與法向補償共用角點、塌陷與求交流程；兩階段索引映射仍需保留。
2. `ApplyOffsets` 對無效輸入回傳 null；Action 於預覽前驗證候選並處理失敗，不以 Helper 例外作為一般幾何錯誤流程。
3. 已依人指示將封閉路徑提示的 ID 與四語系文字改為通用表述；Debug、Release 建置各 6 個警告、0 個錯誤，UI 靜態檢查及四語系 ID 檢查通過。

## 第 8 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 依 DEC-23 移除法向突變接點的特別展開；尺寸及刀長補償共用切線角點判斷、求交、塌陷區域與刪點流程。保留相同法向角點的必要去重，避免重合偏移點被求交處理刪除。
2. 依 DEC-24 尺寸補償沿用舊 Helper 的全圈內縮及失敗回退結果；法向補償單獨計算或第二階段失敗仍回報 null，由 Action 提示並拒絕整批。移除 `sourcePointMap` 與公開的 `ApplyNormalOffset` 包裝，兩階段以索引映射銜接。
3. 新增或調整回歸案例：近距離去重維持舊尺寸補償點與索引；尺寸計算失敗回退原始輪廓；半徑 5 mm 輪廓尺寸補償 -6 mm 維持 16 點舊結果；連續切線、法向差異 4° / 5° / 90° 不新增接點；順時針角點及刀長全圈塌陷拒絕。
4. Debug、Release 主程式建置成功，各 6 個警告、0 個錯誤；Debug、Release 補償及 NC 自動測試通過（測試建置有 OCCCSharp AMD64/MSIL 架構警告；Release 執行使用 Debug `PostTool.dll`）；UI 靜態檢查 34 個 Designer、0 個問題；GuidelineCheck 與 `git diff --check` 通過。
5. 本回合未重跑 UI runtime 或人工操作；先前 UI runtime 的 `wglMakeCurrent()` 訊息仍未釐清。人已確認回溯後的規格及測試、實作規劃審查通過；final review 待人進行。

## 第 9 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. Debug、Release 主程式建置各 6 個警告、0 個錯誤；Debug、Release 補償及 NC 自動測試通過；UI 靜態檢查 34 個 Designer、0 個問題；GuidelineCheck 與 `git diff --check` 通過。測試建置有 OCCCSharp AMD64/MSIL 架構警告；Release 自動測試使用 Debug `PostTool.dll`。
2. 逐段檢查補償 Helper、Action、快取、資料序列化、標準圖元、畫面、語系與新增回歸案例；未發現新的程式缺陷。REV-6 已依 DEC-23 恢復舊尺寸補償去重結果。
3. final review 未通過：畫面版面有異動，TEST-9 要求的 UI runtime 尚未重跑；先前 runtime 的 `wglMakeCurrent()` 訊息尚未釐清。是否重跑待人確認。
4. 工作樹仍有未提交修改，DoD 第 4 項及 Review 檢查清單 1.2.7 未通過；REV-4、REV-5 的「待人確認」處置尚未移除。未 push 或建立 MR。

## 第 10 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. UI runtime 重跑結果：zh-TW、zh-CN 各 45 個畫面及 56 個 controls 案例均為 0 個問題；兩語系 CAD、CAM、CNC 的橫向與直向主視窗共 12 個版面檢查均為 0 個問題。但過程反覆輸出 `TKOpenGl.WinSystem` 的 `wglMakeCurrent()` 高嚴重度錯誤；最後 Designer layout 因 `UICHECK_SCREEN` 指定的螢幕不存在而失敗，工具以 exit 2 結束，TEST-9 未通過。
2. final review 未通過：Review 檢查清單 1.1 的 TEST-9 未完成；工作樹未 commit，DoD 第 4 項及檢查清單 1.2.7 未通過；REV-4、REV-5 仍待人確認。未 push 或建立 MR。
3. 本回合未發現新的程式問題；需處理 runtime 的螢幕選取失敗，並完成上述人工確認與 commit 門檻後再進行 final review。

## 第 11 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code、gpt-6.1-terra |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 人已確認 Designer 可開啟。再次單獨執行規格螢幕的 Designer layout 檢查時，未找到規格螢幕且 Parsec 虛擬顯示器不可用，以 exit 2 結束；前次螢幕消失的原因未確認。
2. 不指定規格螢幕，以隱藏桌面與現有螢幕進行非規格尺寸診斷，版面檢查為 0 個問題，但視窗關閉後仍輸出相同的 `wglMakeCurrent()` 高嚴重度訊息。診斷使用的隱藏桌面、主視窗 runner 及 Viewer 程式與分支起點相同；尚不能確認錯誤原因或影響。
3. REV-4 的測試工具說明已核對；依其 PATH 使用現有 Debug 組件執行自動測試通過，但依說明重新建置 `PostTool` 時發生 LNK1104，當時執行中的 MyCAM 載入該 DLL。未停止使用中的程序；完整建置步驟尚待重新驗證。
4. REV-5 的 Action 與對話框驗證流程已核對：幾何資料不存在或不支援時記錄 LogPanel 警告並拒絕候選；現有 Debug 自動測試確認缺失資料時路徑編號寫入 LogPanel、整批補償值不變。不支援幾何類型的分支僅以程式檢查，未另做自動測試。REV-4、REV-5 仍待人確認。
5. 人關閉 MyCAM 後，依測試工具說明重新建置 Debug `PostTool` 與測試專案並執行，成功；測試建置仍有 OCCCSharp AMD64/MSIL 架構警告。重新執行完整 UI runtime，靜態檢查 34 個 Designer、0 個問題，但第一項畫面檢查仍因找不到規格螢幕且 Parsec 虛擬顯示器不可用而以 exit 2 結束。

## 第 12 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code、gpt-6.1-terra |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 人調整螢幕縮放後，UI runtime 在 1920×1080、96 DPI 規格螢幕完整執行，工具回傳 exit 0：靜態檢查 34 個 Designer、zh-TW 與 zh-CN 各 45 個畫面、56 個 controls 案例、12 個主視窗版面及 Designer layout 的 10 個區域皆為 0 個問題。
2. 13 次主視窗檢查後均輸出 `TKOpenGl.WinSystem` 的 `wglMakeCurrent()` 高嚴重度錯誤；工具的 exit 0 不代表此錯誤已排除。原因與影響尚待釐清。
3. final review 尚未通過：OpenGL 錯誤未釐清、REV-4 的測試工具說明與 REV-5 的 LogPanel 修正待人確認，且工作樹仍有未提交修改。未 push 或建立 MR。
4. 經人同意，以可見桌面在同一規格螢幕重跑 CAD 主視窗診斷，版面為 0 個問題，截圖中可見 3D 座標軸；關閉視窗後仍出現相同 OpenGL 錯誤。錯誤不僅發生在隱藏桌面；原因及對其他 3D 顯示的影響仍未確認。

## 第 13 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code（模型未提供） |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 同機以議題起點 `ca76390a` 隔離建置，無客製機構設定，在 1920×1080、96 DPI 的隱藏桌面開啟空白 CAD 主視窗；版面為 0 個問題，關閉後仍輸出相同的 `wglMakeCurrent()` 高嚴重度訊息。此現象不是本議題版本才出現；根因、對 3D 顯示的影響及其他軟體是否發生仍未知。
2. REV-5 的操作錯誤提示已補自動測試：以替身模擬未知標準圖元，先成功預覽，再分別嘗試預覽與確認，檢查 LogPanel 問題路徑、對話框輸入與整批補償值。Debug、Release 測試均通過；此異常不能由目前標準圖元工廠直接建立。
3. 非輪廓且非標準圖元的保底分支無法經目前 `GetGeomDataByID` 資料路徑產生，沒有可供人工操作的案例；本次自動測試不涵蓋該分支。
4. `CommonUI/CommonUI.csproj` 與 `MyCAM/MyCAM.csproj` 相對議題起點及 HEAD 只有未提交的縮排與檔尾格式差異，XML 設定相同，沒有本議題規格對應；修改來源未確認，經人同意已還原。
5. Debug、Release 主程式建置各有 6 個警告且均成功；Release 自動測試仍使用 Debug 的 `PostTool.dll`。人決定 OpenGL 既有訊息交由 TODO-1 後續追查，不在本議題處理；final review 尚未通過，未 commit、push 或建立 MR。

## 第 14 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `e842d34c`（含工作樹修正） |
| 工具與模型 | Copilot SDK in VS Code（模型未提供） |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-7 | 3 | 必修 | `MyCAM/Helper/CAM/ContourOffsetHelper.cs:52` | 尺寸補償失敗後複製原始點，但沿用以原始點物件為鍵的角點表，致刀長補償找不到角點；可能漏算角點或錯誤接受應拒絕的路徑。人同意以原始點及角點表繼續計算並補測。 | 已修正 |

### 檢查摘要

1. 以半徑 5 mm 的四點封閉輪廓與變化法向角點測試：尺寸補償 `-5 mm` 失敗，刀長補償 `-2 mm` 單獨計算有 6 點，尺寸回退後卻只有 4 點；刀長補償 `+0.2 mm` 單獨計算失敗，尺寸回退後卻錯誤輸出 4 點。
2. 人已確認保留自動測試工具及 README，並同意由 AI 以靜態檢查與自動測試確認 LogPanel 錯誤處理；未知標準圖元的兩組態測試與保底分支的靜態檢查見第 13 回合。
3. 修正前自動測試確認角點遺失；修正後 Debug、Release 補償及 NC 自動測試通過，確認原始角點及索引保留、無效刀長補償仍回報失敗。
4. Debug、Release 主程式建置成功，分別有 3、6 個警告且均為 0 個錯誤；UI 靜態檢查 34 個 Designer、0 個問題。Release 測試使用 Debug 的 `PostTool.dll`；未重跑 UI runtime 或人工操作。
5. 工作樹尚未提交，final review 未通過。

## 第 15 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `b24fb8ae`（含本回合文件） |
| 工具與模型 | Copilot SDK in VS Code（模型未提供） |
| 日期 | 2026-12-02 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |

### 檢查摘要

1. 門檻：Debug、Release 主程式建置成功，分別有 3、6 個警告且均為 0 個錯誤；兩組態補償及 NC 自動測試、UI 靜態檢查、四語系訊息檢查、GuidelineCheck 與 `git diff --check` 通過。UI runtime 沿用規格螢幕的版面檢查及 exit 0 結果，OpenGL 訊息交後續追查；Release 測試使用 Debug 的 `PostTool.dll`。
2. 追溯：需求、規格、測試及實作步驟均有對應；程式與測試修正已提交，議題文件及測試工具說明隨本回合提交。
3. 功能：尺寸補償回退後的角點及失敗處理（REV-7）已依人同意修正，回歸測試先失敗後通過；LogPanel 幾何錯誤處理（REV-5）已完成靜態檢查及自動測試。
4. 文件與設計：人已確認保留自動測試工具及使用說明；既有 OpenGL 訊息交 TODO-1 後續追查，其原因與影響仍未知。沒有未處置的必修或待討論事項。
5. 人已指定測試工具及錯誤處理確認後可自動通過；新增的角點回退問題亦已經人同意修正並驗證，final review 通過。尚未 push 或建立 MR。

## 第 16 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23084 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 比對基準 | `ca76390a`；受審 HEAD `ad441324`（含工作樹變更） |
| 工具與模型 | Copilot SDK in VS Code（模型未提供） |
| 日期 | 2026-12-04 |

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-8 | 3 | 建議 | `MyCAM/PathCache/ContourCache.cs:418`、`Tools/ContourCompensationCheck/Program.cs:826` | 刀長補償計算失敗時，快取靜默使用未補償的原始輪廓，但刀長補償設定仍保留；本次接點對照修改的合成案例可觸發此回退。操作 Action 的候選檢查可提示一般操作的失敗，但讀檔與其他快取重建入口仍可能取得未補償路徑。人確認保留既有快取回退，接受輸出 NC 前人工逐條以零增量確認補償設定；此法不會自動阻止輸出。 | 不修正（DEC-27：人確認採人工確認，並接受不會自動阻止 NC 輸出的風險） |
| REV-9 | 3 | 必修 | `MyCAM/Helper/CAM/ContourOffsetHelper.cs:126`、`MyCAM/Helper/CAM/ContourOffsetHelper.cs:634` | 尺寸補償後，若接點前一點與接點相距小於去重容差，去重保留前一點並移除帶有 `JoinedSides` 的接點，收集結果時未將接入和接出方向轉移給保留點。接下來刀長補償缺少該接點資料，與 SPEC-7 要求的兩側方向不符，可能漏掉路徑點。 | 已修正 |

### 檢查摘要

1. Debug、Release 已建置的補償及 NC 自動測試重新執行通過；其中快取測試目前驗證回退，不能證明刀長補償錯誤已安全處理。Release 測試沿用 Debug `PostTool.dll`。
2. 舊的刀長補償快取測試要求失敗時拋出例外；`ad441324` 將其處理改成共用尺寸補償回退。人決定保留回退並在 NC 輸出前人工零增量確認；DEC-27 與交接文件記錄此人工風險緩解及限制。
3. REV-9 以合成資料重現：在方形角點前加一點，距角點 `0.0005 mm`；尺寸 `+1 mm` 使輪廓平移 `-Z 1 mm`，刀長 `+1 mm`。初次以未去重的輪廓比較得到 15 對 14 點，但兩者輸入點列不同，不能把 15 點當成正確答案。改以相同的去重後點列及人工保留的兩側方向建立參考：修正前為 16 對 14 點，修正後四個角（含閉合邊界）的點列與索引均一致。尺寸單獨計算維持原有去重點列與索引。以尺寸結果再傳 `null` map 模擬 `ad441324` 的刀長階段得到 8 點；此案例是本次補接點資料尚未涵蓋，而非舊版有傳 map 卻因本次修改才遺失。
4. REV-8 快取回退方式與分支起點的一般輪廓尺寸補償相同；操作 Action 仍依 SPEC-8 拒絕計算失敗。人確認以人工零增量確認作為 NC 輸出前的暫行處理，不能自動阻止輸出，且未實際操作 UI。
5. 人同意修正 REV-9；Debug、Release 建置各 6 個警告、0 個錯誤，兩組態補償及 NC 自動測試通過。Release 測試仍使用 Debug `PostTool.dll`。REV-8、REV-9 均已處置；本回合自我 review 檢查門檻通過。先前第 15 回合的 final review 不涵蓋後續提交及本次工作樹變更。
6. REV-8 接點修改影響的合成案例：封閉五邊形頂點為 `(2.6,0)`、`(0.6,1.7)`、`(-1.8,1.3)`、`(-3.5,-2.6)`、`(1.4,-4.2)`，每邊另有中點，切線沿邊；依序用未正規化第一法向 `(ty,-tx,z)`，各邊 `z` 為 `-1.6`、`0.7`、`0.5`、`-0.7`、`0.1`。尺寸 `+1.4 mm`、刀長 `-1.5 mm`；尺寸階段 13 點，再以 `null` map 模擬舊流程的刀長階段得到 7 點，新接點對照流程回傳失敗。直接建立快取後取得原始 10 點及閉合 CAM 點，兩個補償設定值仍保留。這證明本次修改可觸發回退，但未驗證舊流程的 7 點正確，也未實際執行讀檔或 NC 輸出；程式追蹤顯示讀檔會建立快取，NC 會使用快取路徑。
7. 不改程式的暫行方式：對每條受影響的封閉輪廓，以兩個補償增量均為零進入對話框並按確認；若出現警告，先調整至可確認並人工核對加工路徑，不輸出失敗時的路徑。以合成案例呼叫既有對話框的確認事件，確實顯示一則補償超限警告、對話框維持開啟且設定不變。此方式須人工執行，並非完整 UI 人工測試，也不會自動阻止 NC 輸出。
