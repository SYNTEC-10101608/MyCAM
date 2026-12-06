# Review

## 索引

| 回合 | 發現數 | 處置摘要 |
| --- | --- | --- |
| 第 1 回合 | 8 | 自我 review：6 項已修正，2 項不修正（附理由），人於 2026-12-06 確認；門檻待 TEST-20、TEST-21 |
| 第 2 回合 | 2 | 依人的決定：1 項已修正（回溯至 SPEC-3、SPEC-4、SPEC-8、SPEC-44，DEC-53），1 項列後續（TODO-8）；Release 版 `EditorActionCheck` 為人接受的環境限制 |

## 第 1 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-24118 |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 比對基準 | `3af58216`；受審 HEAD `40773a08` |
| 工具與模型 | Claude Code、Claude Opus 5.5 |
| 日期 | 2026-12-06 |

階段 10 自我 review，依 Review 規範第 1 節逐段檢查。已列在 `README.md` 待討論第 1、2 項（常駐指引措辭、範圍外檔案 Action 的建構子）的事項不重提。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-1 | 2 | 建議 | `MyCAM/Editor/Action/PathTargetActionBase.cs:57` | `IsTargetEdited` 除了 `PathTargetActionBase` 本身沒有使用者（`git grep IsTargetEdited`），依 DEC-51 的結論刪除；SPEC-5 第 4 項、DEC-51、`Plan.md` STEP-7 一併改為不提供「尚未修改」狀態 | 已修正 |
| REV-2 | 4 | 建議 | `MyCAM/Editor/Dialog/PathOrderDlg.cs:58` 等 | 本議題新增或改寫的程式有 30 行超過 120 字元（通用規範檔案與編碼第 4 項）：`DesignSupportBracketAction`、`AddPathAction`、`FlyCutAction`（三處相同的提示抽成 `ShowCannotBuildHint`）、`ToolVectorAction`、`CNCThreePointDlg`、`PathOrderDlg`、路徑點選取元件的建構子、`SelectWireComponent`、`SimuEditor` 的註解，以及 `ContourCompensationCheck`、`EditorActionCheck` 的案例；已換行，行為不變。`CNCThreePointAction` 的長行是既有程式只改欄位名稱（`m_Dialog` → `m_ThreePointDlg`），同一方法其他既有長行未動，不重排，避免擴大既有方法的修改 | 已修正 |
| REV-3 | 4 | 建議 | `MyCAM/Editor/CAMActionRule.cs:93` | 註解以「Spec 1.5」引用議題文件，違反通用規範註解第 7 項（production code 不引用文件）；刪除引用，保留說明 | 已修正 |
| REV-4 | 2 | 建議 | `Doc/AUTO-24118/Spec.md` SPEC-6 | SPEC-6 寫子類實作 `OnPointSelected( int index )`，實作多帶點到的頂點供高亮（`README.md` 交接已列為可否決的細節）；規格改為與實作一致，範圍不變 | 已修正 |
| REV-5 | 6 | 建議 | `Doc/AUTO-24118/Plan.md` 第 1.4 節；`README.md` | 第 1.4 節開頭為 140 個案例，檢查表的 `EditorActionCheck` 列仍寫 133 個；`README.md` 狀態與交接停在階段 8。檢查表依本回合重跑的結果更新，狀態與交接改為階段 10 完成 | 已修正 |
| REV-6 | 5 | 建議 | `MyCAM/Editor/CAMActionRule.cs:35` | `CAMActionRule.IsOneShot` 沒有使用者 | 已修正（人決定刪除，2026-12-06）：規則表只設定、沒有程式讀取，`OneShot`、`Action` 兩個建構方法合併為 `Rule` |
| REV-7 | 3 | 提問 | `MyCAM/Editor/Selection/SelectPathComponent.cs:208` | 交接要求自我 review 確認：Action 執行中新增的路徑在畫布上的可點性是否跟著選取限制。限制只在套用、啟動與內容改變時逐條設定可點性，新路徑以 `ViewManager.AddPath` 顯示時預設可點。逐一檢查：分割的分段、建立飛切的群組、解除飛切的成員都是該 Action 規則可選的類型；分割後選取移到分段，路徑點 Action 會重套限制，舊路徑的不可點設定隨路徑移除。回覆：目前沒有實際問題 | 不修正：沒有會在 Action 中加入不可選路徑的功能；日後新增時，在 Editor 的路徑清單事件處理中重套限制即可 |
| REV-8 | 5 | 建議 | `MyCAM/Editor/IEditor.cs:118` | `StartEditAction( actionType, createAction )` 先 `EndCurrentAction()` 再建立新 Action，`m_IsNextAction` 只在另一個多載生效；從工廠進入時，兩個 `UsesPathSelection` 為假的 Action 之間會先恢復共用選取與 tree 再停止，與註解「not restored in between」不一致。只多一次啟停，沒有功能錯誤（`EditorActionCheck` 的 tree 與選取案例通過） | 不修正：改為工廠多載也跳過恢復時，建立失敗（工廠回傳 null）會讓選取停在停止狀態，要另加還原；核心流程的修改不值得在本議題擴大 |

門檻（第 1 段）：

1. 本回合修正後重跑：`Build.bat Debug`、`Build.bat Release` 建置成功；`EditorActionCheck`（Debug）結果見 `Plan.md` 第 1.4 節；`ContourCompensationCheck`（Debug）通過；`UICheck.bat` 靜態 33 個 Designer 0 問題（本回合只改畫面程式的換行，沒有改版面，不重跑 `runtime`）；`GuidelineCheck -Issue Doc\AUTO-24118` 結果見 `Plan.md` 第 1.4 節。
2. 未通過門檻、交給人：TEST-20、TEST-21 待人工；Release 版 `EditorActionCheck` 因 `MyCAM\bin\Release` 缺 `FCLTool.dll`、`PostTool.dll` 未執行。依 Review 規範第 1 節第 1 項，人工驗證等門檻補齊後進行；其餘各段為 AI 靜態檢查。

各段結論：

1. 追溯：REQ-1～REQ-14 在 `Spec.md` 第 4 節都有 SPEC，SPEC-1～SPEC-45 在 `Plan.md` 第 3 節都有 TEST 與 STEP；production code 與測試程式的檔案都落在 STEP-1～STEP-12 的範圍（`CoordIconRenderer`、`DialogBase` 註解、`SimuEditor`、`AssemblyInfo` 見交接各 STEP 的細節）。重點對象清單的項目中，範圍外檔案 Action 保留舊建構子尚無 DEC（待討論第 2 項）。
2. 功能正確性：靜態檢查 Editor 單一流程、`EditActionBase` 防重入、`ActionDialogBase` 的關閉與回填範圍、`PathTargetActionBase`/`PointEditActionBase` 的對象與限制、`DataManager` 的異動範圍與淨變化、`CAMActionRule` 與 `Spec.md` 第 1.5 節的表、路徑排序，除 REV-7、REV-8 外未發現問題。
3. 規範：新增與修改的 `.cs` 皆為 UTF-8 BOM、CRLF、tab；四種語系的鍵一致；除 REV-2、REV-3 外未發現違反。`.Designer.cs` 的行尾空白為 Designer 產生，不處理。
4. 文件：`EditorActionCheck`、`ContourCompensationCheck` 的 `README.md` 與實際執行方式相符；相容性異動（語系檔）已寫在 `Spec.md` 第 3 節；TODO-1～TODO-7 都是範圍外的項目；Release Note 草稿已寫入 `README.md`；待討論第 1、2 項未決。

## 第 2 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-24118 |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 比對基準 | `3af58216`；受審 HEAD `72d12655` 加上本回合的修改 |
| 工具與模型 | Claude Code、Claude Opus 5.5 |
| 日期 | 2026-12-06 |

人於 2026-12-06 決定 `README.md` 原待討論第 1、2 項與第 1 回合未決的門檻：常駐指引措辭移出本議題，由人另行處理；範圍外檔案 Action 一併遷移；Release 版 `EditorActionCheck` 無法對 Release 版 MyCAM 執行記為環境限制；第 1 回合各項與交接所列可否決的實作細節都已確認。本回合記錄因這些決定所做的修改。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-9 | 2 | 必修 | `MyCAM/Editor/Action/EditActionBase.cs`、`MyCAM/Editor/Action/CAD/*FileAction.cs` 等 | 讀檔、存檔、DXF 匯入、環形件的檔案 Action 以舊建構子 `EditActionBase( DataManager )` 建立並引用 `MyApp.MainForm`，Editor 依 `IsLegacy` 走舊流程，與 SPEC-3、SPEC-4 不符，TEST-1 以 `OUT_OF_SCOPE_SET` 排除，重點對象清單第 3 類的項目沒有 DEC。人決定一併遷移（DEC-53）：建構子改為 `( EditorContext, … )`，owner 取自 `EditorContext`，刪除舊建構子、`IsLegacy` 與舊流程，TEST-1 不再排除；檔案處理流程不變（STEP-13） | 已修正（回溯至 SPEC-3、SPEC-4、SPEC-8、SPEC-44） |
| REV-10 | 6 | 建議 | `Documents/5_CAM功能/5_2_路径排序.md` | 使用手冊仍寫「自動排序」「手動排序」兩個按鈕，與合併後的路徑排序不符；使用手冊不在本議題範圍 | 列後續（TODO-8） |

門檻（第 1 段）：本回合修改後重跑 `Build.bat Debug`、`Build.bat Release`、`EditorActionCheck`（Debug）、`UICheck.bat`、`GuidelineCheck -Issue Doc\AUTO-24118`，結果見 `Plan.md` 第 1.4 節；另暫時讓一個檔案 Action 引用 `MyApp.MainForm`，確認 TEST-1 檢出後還原。TEST-20、TEST-21 仍待人工。

各段結論：

1. 追溯：STEP-13 涵蓋本回合的 production code 與測試程式；重點對象清單的項目都能追溯到 DEC 與文件（第 1 回合唯一缺 DEC 的項目由 DEC-53 補上）。
2. 功能正確性：檔案 Action 的結束邏輯未改；與舊流程的差異只有執行期間共用選取持續運作、tree 啟用，存檔在檔案對話框按取消時 Action 不結束（既有行為），之後選取仍可用，人已接受。
3. 文件：待討論已清空；DEC-53 已反映到 `Goal.md` 第 3.2 節、`Spec.md` SPEC-3、SPEC-4、SPEC-8、SPEC-44、`Plan.md` TEST-1 與 STEP-13、`editor-action.md`。
