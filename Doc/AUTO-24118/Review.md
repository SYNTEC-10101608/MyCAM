# Review

## 索引

| 回合 | 發現數 | 處置摘要 |
| --- | --- | --- |
| 第 1 回合 | 8 | 自我 review：6 項已修正，2 項不修正（附理由），人於 2026-12-06 確認；門檻待 TEST-20、TEST-21 |
| 第 2 回合 | 2 | 依人的決定：1 項已修正（回溯至 SPEC-3、SPEC-4、SPEC-8、SPEC-44，DEC-53），1 項列後續（TODO-8）；Release 版 `EditorActionCheck` 為人接受的環境限制 |
| 第 3 回合 | 18 | 委託 GitHub Copilot CLI（gpt-6.2-astra、high）final review：18 項已修正（待人確認），STEP-14 |
| 第 4 回合 | 14 | 委託 GitHub Copilot CLI（gpt-6.2-astra、high）增量複審：處置方向人已於 2026-12-06 決定，2 項不修正（REV-29、REV-30），12 項已修正（待人確認），STEP-14 |
| 第 5 回合 | 8 | 委託 GitHub Copilot CLI（gpt-6.2-astra、high）增量複審：只涉及測試嚴謹度、XML 註解與決策紀錄，修正中 |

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

## 第 3 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-24118 |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 比對基準 | `3af58216`；受審 HEAD `5e100c64` |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-06 |
| 範圍 | 第一次委託 review；比對整個議題分支（265 檔），不是只看第 2 回合後的修改。以下位置均指受審 HEAD。 |

**門檻未通過。** `Plan.md` 第 1.4 節有 Debug／Release 建置成功、Debug `EditorActionCheck` 140 案例、`ContourCompensationCheck` 24 案例、UICheck 靜態 33 個 Designer、runtime 繁簡中文各 44 個畫面，以及 GuidelineCheck PASS 的紀錄。runtime 沿用階段 9 的結果；Release 版工具對 Debug 版 MyCAM 的舊結果不等於驗過 Release 版 MyCAM，後者缺 `FCLTool.dll`、`PostTool.dll`，人已接受此限制。TEST-20（既有專案 NC 比對）、TEST-21（真實輸入、目視及實機）仍未執行；TEST-17 的語系檔清單結論與 diff 不符（REV-15）。本回合只核對紀錄及靜態證據，未重跑建置、工具或人工操作。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-11 | 3 功能 | 必修 | `MyCAM\StartupForm.cs:665`、`MyCAM\StartupForm.cs:834`、`MyCAM\StartupForm.cs:877`、`MyCAM\Editor\CAMEditor.cs:635` | 轉出 NC 用按鈕的 `Enabled` 防止重入，但該按鈕現在也由入口使能表寫入；結束原 Action 或等待非同步作業時變更選取，都能把它重新啟用。第一次轉出尚未完成就能啟動第二次，建議把「轉出中」獨立於選取規則，點擊與刷新都套用同一判斷，並測等待期間刷新入口後仍不能再轉出。 | 已修正（待人確認）：人決定改用進度條（DEC-55），轉出期間主視窗停用；結果訊息在進度條關閉後顯示 |
| REV-12 | 3 功能 | 必修 | `MyCAM\Editor\Action\CAM\PathOrderAction.cs:46`、`MyCAM\Editor\CAMEditor.cs:737`、`MyCAM\Editor\CAMEditor.cs:758` | 選兩條路徑進排序時原選取保留、手動區停用；直接套用會改變順序的自動排序，純重排也會走 `FollowSelection`，末尾的 `Take(1)` 丟掉第二條。這違反 DEC-18「重排不改選取」，接著套用工藝圖層等操作會少做一條；應只在接續取代者時限制數量，補「多選進入 → 純重排 → 選取集合不變」案例。 | 已修正（待人確認）：只在有取代關係時依選取模式限制數量，補多選進入後純重排的案例 |
| REV-13 | 3 功能 | 必修 | `MyCAM\Editor\Action\CAM\PathOrderAction.cs:191`、`MyCAM\Editor\Action\CAM\PathOrderAction.cs:215`、`MyCAM\Editor\CAMEditor.cs:995` | 對已排好的清單再按「套用」，`IsOrderChanged` 仍設為真；手動移動再移回原位也不會清掉。關閉時因而執行全清單 IK 優化並提示完成，不符合排序規格「結束時若順序有改變」；建議比較進入與結束的 ID 順序，以相同排列及移回原位兩例驗證。 | 已修正（待人確認）：結束時比較進入與目前的路徑 ID 順序 |
| REV-14 | 3 功能 | 必修 | `MyCAM\Editor\Action\CAM\LockABAction.cs:137`、`MyCAM\Editor\CAMActionRule.cs:104`、`MyCAM\Editor\CAMEditor.cs:769` | 在同一條路徑的孔姿態對話框切換一般／特殊模式，會改寫飛邊姿態入口判斷所用的資料，卻只更新對話框與模擬，沒有發出 `PathDataChanged`。改回一般模式後原本灰色的入口仍無法直接點選，反向則可能亮著卻進不去；建議在影響互斥條件的資料寫完後通知一次，測兩個方向而不改選取。 | 已修正（待人確認）：寫入後通知 Editor 刷新入口；屬飛邊姿態與孔姿態互斥的特例，在 `editor-action.md` 第 13 節與 Spec 註明 |
| REV-15 | 1 門檻／6 文件 | 必修 | `Doc\AUTO-24118\Spec.md:292`、`Doc\AUTO-24118\Plan.md:253`、`Doc\AUTO-24118\README.md:149` | 四語系實際各刪五個舊排序／校正檔（基準無 `CalibrationREFAction` 語系檔），各新增兩個排序檔及 `PathTargetActionBase`；此外選面、選線、選路徑三組語系檔由 `Action` 改名 `Component`，舊客製檔不再以原名讀取。另有提示鍵刪除／搬移與對齊按鈕新增，故 TEST-17 的「符合 Spec」不成立；建議按下表補遷移對照、說明缺鍵的實際顯示，並以可辨識的舊客製字串驗證，不只確認程式能啟動。 | 已修正（待人確認）：接受三組選取語系檔改名，補 Spec 第 3 節、Release Note 與 TEST-17 結論 |
| REV-16 | 3 功能 | 提問 | `MyCAM\Editor\Action\CAD\ReadProjectFileAction.cs:46`、`MyCAM\Editor\Action\CAD\SaveProjectFileAction.cs:40`、`MyCAM\Editor\Action\CAD\GlassDXFImportAction.cs:84`、`MyCAM\Editor\Action\CAD\PlaceRingShapeAction.cs:166` | 讀／存檔覆寫 `Start` 未發開始通知；四個檔案 Action 的 `End` 都在基底防重入之前發 `ActionCompleted`（讀／存檔見各檔第 109／83 行），第二次 `End` 可再次通知。DEC-53 保留檔案處理，但 SPEC-3 與 TEST-10 又要求共用一次性生命週期；建議保留檔案事件與取消語意，讓通知走受保護的開始／結束路徑，或由人明訂哪些狀態事件例外並調整測項，這不是前回合已修的建構子問題。 | 已修正（待人確認）：讀檔、存檔的 `Start` 呼叫基底，`ActionCompleted` 移到 `OnEnd`；檔案處理流程不變 |
| REV-17 | 5 設計 | 必修 | `MyCAM\Editor\Action\EditActionBase.cs:51`、`MyCAM\Editor\Action\CAD\AxisTransformAction.cs:65`、`MyCAM\Editor\Action\CAD\AxisTransformAction.cs:79` | `End` 先標記已結束再依序執行 `OnEnd`、關窗、通知；例如軸向轉換提交或取用已不存在的顯示物件時拋例外，後兩步和子類後續解掛都被跳過。此後再關窗會被「已結束」擋住；建議以保留原例外的清理流程保證解除輸入、關窗及通知 Editor，並測一次 `OnEnd` 失敗後仍可使用下一個功能。 | 已修正（待人確認）：關閉 dialog 與結束通知放在 `finally`，保留原例外 |
| REV-18 | 2 追溯 | 提問 | `Doc\AUTO-24118\Discussion.md:61`、`MyCAM\Editor\Action\CAM\SplitPathAction.cs:88`、`MyCAM\Editor\Action\CAM\SplitPathAction.cs:167`、`Doc\AUTO-24118\README.md:46` | DEC-1 寫「選中路徑點即生效」，實作點選只增減切點，須再按「分割」才取代原路徑；關窗前沒按就不分割，且封閉路徑要至少兩個切點。交接已確認保留「分割」按鈕，與早先決策的提交時機不同；建議明訂採按鈕提交並同步規格及測試，若仍採即時分割，須先定義封閉路徑及取消切點的操作。 | 已修正（待人確認）：修訂 DEC-1 與 Spec 為按「分割」提交（沿用現況） |
| REV-19 | 3 功能 | 必修 | `MyCAM\Editor\Action\PathTargetActionBase.cs:71`、`MyCAM\Editor\Action\PathTargetActionBase.cs:178`、`MyCAM\Editor\Action\CAM\PathCompensationAction.cs:37`、`MyCAM\Editor\Action\CAM\PathEditAction.cs:62` | 以有非預設值的路徑進入引線或過切，再取消全部選取，基底只停用控制項而沒有回填空態，仍顯示上一條路徑的值；尺寸／位置補償還持有原對象的資料清單。這不符 DEC-22「不保留原對象」與 SPEC-40 的空選取回填；建議在清空掛點釋放資料並靜默顯示空態，驗證舊值消失、沒有新增寫入、重選另一條時基準正確。 | 已修正（待人確認）：選取變空時以預設值回填並釋放原對象的資料 |
| REV-20 | 6 文件 | 建議 | `Doc\AUTO-24118\Spec.md:25`、`Doc\AUTO-24118\Spec.md:37`、`MyCAM\Editor\Action\CAD\ThreePtTransformAction.cs:47`、`MyCAM\Editor\Action\CAM\CNCThreePointAction.cs:546` | tree 禁用表漏了夾具設計；三點轉換在第三點之前無對話框，Esc 可結束，出現對話框後才不可；夾具在「生成」已寫入工件，後面的 DXF 儲存是另一階段。三點校正的「關閉不寫入」也只指不儲存本次草稿，「計算」可能已送控制器並標記已傳送（DEC-52 已明訂）；建議按各階段標出資料及外部效果，不更改已接受的流程。 | 已修正（待人確認） |
| REV-21 | 2 追溯 | 必修 | `MyCAM\Editor\Dialog\AxisTransformDlg.cs:8`、`MyCAM\Editor\Dialog\SortMethod.cs:3`、`MyCAM\Editor\Dialog\CylinderAxisType.cs:3`、`MyCAM\Editor\Dialog\SortParams.cs:6`、`Doc\AUTO-24118\Spec.md:239` | `AxisTransformDlg` 與三個排序型別由 `public` 收為 `internal`，舊公開 `OrderMode` 隨對話框刪除；原本可引用這些名稱的組件將無法重新編譯。排序合併與對話框換基底已有規格，但不是這些公開型別的遷移契約；建議逐項補可見性、替代方式與決策，沒有要中斷的介面則保留。 | 已修正（待人確認）：人決定 `MyCAM.Editor` 命名空間的型別一律 internal（DEC-54、SPEC-46），盤點確認不影響產品，TEST-1 檢查 |
| REV-22 | 2 追溯 | 建議 | `Doc\AUTO-24118\Spec.md:127`、`Doc\AUTO-24118\Spec.md:155`、`Doc\AUTO-24118\Spec.md:194`、`Doc\AUTO-24118\Spec.md:272` | 總圖把直接繼承寫成「不依選取」，但縫補凍結進入時的零件、手動排序讀當下選取；點編輯不只覆寫點選回呼，輸入 hook 也不是自己提供虛擬方法。SPEC-42 還把 `Replacement` 寫成清單順序，與同檔第 275 行及 DEC-43 的「含原起點者優先、加工順序不變」互斥；建議依下方架構表把已確認的介面與例外回填 Spec，不重開原決策。 | 已修正（待人確認） |
| REV-23 | 4 規範 | 建議 | `MyCAM\Editor\EditorContext.cs:13`、`MyCAM\Editor\EditorContext.cs:68`、`MyCAM\Editor\Action\EditActionBase.cs:79`、`MyCAM\Editor\Action\PathTargetActionBase.cs:15` | XML 註解沒有完整交代 Context 建構參數不可為 null、選取須在建立路徑 Action 前且只可註冊一次、`Start` 須有入口規則、`OpenDialog` 不能傳 null 或在已有對話框時再開。建議把初始化順序、由誰呼叫及對應例外寫在對外成員上，使用者才不必閱讀方法本體猜生命週期。 | 已修正（待人確認） |
| REV-24 | 4 規範 | 建議 | `MyCAM\Editor\Action\IViewerInputReceiver.cs:10`、`MyCAM\Editor\Action\ViewerInputHook.cs:13`、`MyCAM\Editor\Selection\SelectionComponentBase.cs:14`、`MyCAM\Editor\Selection\SelectPathComponent.cs:39`、`MyCAM\Editor\Selection\SelectWireComponent.cs:212` | receiver 的各輸入事件、選取元件與 hook 的建構／啟停、限制的可選與不可點集合、點索引的意義，以及選面凍結保留高亮、選線完成會建路徑並結束選取，未完整寫成成員 XML 契約。建議在 `SelectionConstraint`、`IndexSelectComponentBase`、面／線元件等各自入口說明擁有者、有效時段、索引／單位、失敗或重入行為；保留已有的 `Attach`／`Detach` 及限制釋放說明。 | 已修正（待人確認） |
| REV-25 | 4 規範 | 建議 | `MyCAM\Data\PathListChange.cs:10`、`MyCAM\Editor\CAMActionRule.cs:27`、`MyCAM\Editor\Dialog\PathOrderDlg.cs:12`、`CommonUI\Controls\CommonButtonText.cs:6` | 清單事件的建構參數、規則的選取模式、排序移動事件缺少異動集合分工或觸發時機的 XML 說明；`Complete` 的說明則只描述持續型編輯，卻也用於明確提交的校正與縫補。建議在 API 說明資料及時機，並把共用按鈕定義為文字用途，而不是由字串決定提交行為。 | 已修正（待人確認） |
| REV-26 | 6 文件 | 建議 | `.github\coding\editor-action.md:7`、`.github\coding\editor-action.md:46`、`Tools\EditorActionCheck\README.md:36` | 架構規範重列可直接查到的類別、成員簽章與呼叫步驟；工具 README 又逐檔列案例、helper 和執行順序，兩份索引都容易落後程式。建議保留選取所有權、例外原因、回填雙層防護，以及工具的組態、隔離、共用狀態和限制，刪去純實作索引；不刪 SPEC-36 要求的設計原則。 | 已修正（待人確認）：只精簡 `Tools/EditorActionCheck/README.md`（刪共用部件表、精簡案例檔案表）；`editor-action.md` 寫的都是原則，不刪 |
| REV-27 | 6 文件 | 建議 | `Doc\AUTO-24118\README.md:140`、`Doc\AUTO-24118\README.md:144`、`Doc\AUTO-24118\README.md:146`、`MyCAM\Editor\Dialog\PathOrderDlg.cs:236` | 草稿容易讀成無效 Action 也插斷、非封閉路徑「可進入」原應封鎖的功能、刪除後一律有新路徑接續、圓筒排序也以旗標起算。另有已接受但未寫明的使用者差異（包括飛切 IK 提示取消、標準圖元辨識後可續編、G 碼尚未選點時能換位置、排序輸入框的 Enter 例外）；建議依下表修正操作條件，在 Spec 與草稿各保留足以使用該功能的說明。 | 已修正（待人確認） |
| REV-28 | 1 門檻／2 追溯 | 提問 | `Doc\AUTO-24118\Plan.md:215`、`Doc\AUTO-24118\Spec.md:185`、`MyCAM\Editor\Action\CAM\MicroJointAction.cs:50`、`MyCAM\Editor\Selection\IndexSelectComponentBase.cs:107` | TEST-21 要「拖曳微連」並檢查回填，但微連由點擊選點／新增，再由長度欄修改；路徑點元件回報 click，沒有相應的拖曳編輯路徑。建議以點已存在的微連、核對長度並修改作為真實輸入驗證；如果拖曳本身才是已審需求，須先定義操作與通過條件，而不是把此項留給人工猜測。 | 已修正（待人確認）：TEST-21 改為點已存在的微連並修改長度，SPEC-40 的例子一併修正 |

### 規格異動總表

「草稿」指議題 `README.md` 的 Release Note 項次；「部分」表示已有概述，但不足以判斷表中操作的結果；「沿用」不當作新功能要求發版說明。

| 使用者可見的異動／條件 | 對應 SPEC／DEC | Spec 是否已編列 | 草稿是否已編列 |
| --- | --- | --- | --- |
| 同一入口改喚回對話框，無框不動作；X／持續型「完成」結束；Esc 以當下有無對話框判斷。三點轉換先選三點後才有框，校正 Esc 只取消取點。 | SPEC-3、7、9、15、26；DEC-16、32、52 | 主規則有；階段界線見 REV-20 | 第 1、4 項部分，見 REV-20、27 |
| 合法的新 Action 先結束舊 Action，入口驗證失敗保留舊 Action；方向、姿態反向、刪除（含 Delete）、工藝圖層、加工／不加工、優化、轉出等立即入口先結束再做，不留下新 Action。 | SPEC-9～11、19、21、25；DEC-14 修訂、21、31 | 部分：插斷表未區分被拒的 Action 入口，見 REV-27 | 第 2 項「一律」需限縮，見 REV-27 |
| 不再鎖主視窗功能列／模式選單；不再以 Action 切換工具列，校正不再單獨鎖工具列。工件特徵或操縱器占用畫布時整段停共用選取及 tree，含新增路徑、夾具、三點校正；其餘可用。 | SPEC-7、11、20、24～27；DEC-5、32、42 | 部分：tree 清單漏夾具，見 REV-20 | 第 2、5 項部分，見 REV-20、27 |
| 切換選取只讀新對象、靜默回填；選空不結束，收起路徑點、停用參數並在 log 提示「請選擇路徑」，重選才恢復。只點宿主的路徑點不清空選取，正在編輯的路徑本體在畫布不可點、tree 仍選中。 | SPEC-5、6、19、21～23、40；DEC-18、22、40 | 主規則有，宿主命中補 REV-22；空態實作見 REV-19 | 第 5、7 項部分，見 REV-27 |
| 多選的刪除、工藝圖層、加工狀態不限類型；方向排除標準圖元與飛切，姿態反向排除標準圖元。單選多條時可按、提示後不進；混入不支援者則禁按；空選可進持續編輯，需對象的 one shot 提示不執行。 | SPEC-10、18、19、21；DEC-21、31、48 | 有（操作規格的對象表）；NC 另有忙碌限制，見 REV-11 | 第 2、5、6 項部分，見 REV-27 |
| 起點、引線、過切排除非封閉與飛切（引出線另對標準圖元停用）；標準圖元同樣排除非封閉與飛切，飛切及孔姿態排除非封閉與標準圖元。 | SPEC-18、19、31、34；DEC-21、31 | 有 | 第 6 項可讀反，見 REV-27 |
| 飛邊姿態限單條，排除標準圖元、飛切及已設孔姿態；沒有控制點時換路徑／結束還原進入前姿態，不是取消編輯。孔姿態當場改模式應連動入口。 | SPEC-18、19、34；DEC-10 | 有；使能實作見 REV-14 | 第 5、6 項概述；互斥還原沿用 |
| 微連、R 角、輪廓編輯、分割限單條非標準圖元、非飛切；R 角中 Delete 也先結束再刪。起點手動／G 碼控制點為單選，自動／其他位置為多選，多選時不可切單；G 碼待選點可改位置、清空後保留位置，文字切換前先送出。 | SPEC-5、6、18、21；DEC-22、31 | 主規則有；G 碼待選點的狀態、微連測法見 REV-27、28 | 第 2、5、6 項部分，見 REV-27 |
| 引線、過切、空移、手動標準圖元：混值顯示代表值，輸入未改不寫，第一次修改整組套用；空移換選取只畫安全邊界預覽。 | SPEC-31、40；DEC-30、36、40 | 有；預覽與代表值細節僅見交接，見 REV-27 | 第 3、7 項概述，見 REV-27 |
| 尺寸／位置補償：不限制路徑類型，增量從 0 起，逐條依進入／換選取時的基準寫入；歸零重設基準。非封閉輪廓納入尺寸補償、端點不延伸；無效尺寸偏移沿用退回原輪廓，不等於整批驗證缺幾何。 | SPEC-31、35、39、40；DEC-13、20、36 | 有；交接記載失效處理 | 第 3、7、10 項；退回屬沿用 |
| 孔姿態多選按欄位改；飛切、起點自動、非控制點 G 碼、標準圖元自動辨識為按操作逐條計算，不是整組覆寫。標準圖元自動辨識後仍可續編；飛切建立要求全為可組合輪廓，解除群組是另一操作。 | SPEC-18、28、31；DEC-36、49 | 分類有；辨識後續編及飛切載入例外見 REV-22、27 | 第 3、7、8 項部分，見 REV-27 |
| 連續編輯移除取消回滾：引線、過切、空移、位置／尺寸補償、標準圖元、全程式進入／退出等保留最後寫入；飛切、分割、輪廓編輯、起點、飛邊、量測等原無結束鍵的畫面補「完成」，不取代計算／套用按鈕。 | SPEC-12～15、31～34；DEC-9、35、41 | 有；分割何時生效另見 REV-18 | 第 1、3 項概述；分割見 REV-18 |
| 軸向轉換預覽，任何結束方式提交累積轉換，「重設」歸零；工件對齊按「套用」寫入並可續做；建特徵點每點即加入，量測持續顯示結果。 | SPEC-7、15、32、33；DEC-35、52 | 有 | 第 1、4 項；逐點建立與量測結果沿用 |
| 縫補以進入時的零件為對象，按「完成」才縫補；特徵點、兩點連線、三點轉換依各自完成點提交；新增路徑按生成，夾具選面可快取、生成即寫工件，DXF 儲存／略過分開；校正「完成」儲存草稿，關窗不詢問，不撤回已傳送資料。 | SPEC-15、20、26、33；DEC-42、52 | 部分：提交對象、階段及外部效果見 REV-20、22 | 第 1、4 項部分，見 REV-20、27 |
| 建飛切由群組接續、解除由成員接續、分割由含原起點的段優先；刪除只移出，新增不自動選，整份讀檔清空，純重排保持原集合。建立／解除飛切不再顯示 IK 完成提示。 | SPEC-23、42～45；DEC-18、43、45、49 | 選取有，一處順序矛盾及提示差異見 REV-22、27；純重排見 REV-12 | 第 8 項混寫刪除與取代、未列提示，見 REV-27 |
| 排序兩入口併一框；進入不需選取、保留既有多選，手動僅單條；上移／下移／置頂立即生效，雙擊移旗標、Enter 連續插入，輸入框／下拉保留自己的 Enter。排序時只顯示路徑與順序號。 | SPEC-22、30；DEC-33、34 | 部分：Enter 例外在交接，見 REV-27 | 第 9 項部分，見 REV-27 |
| 自動排序套用全部且不結束，少於兩條禁用；只有最短路徑從旗標起算，圓筒兩種方法用軸向與頻寬；結束若順序確有變動才做一次 IK。 | SPEC-30、44；DEC-33、34、45 | 有；淨變化判斷見 REV-13 | 第 9 項未限最短路徑，見 REV-27 |
| 移除無入口的校正參考點；檔案對話框由 Context 提供 owner，存檔取消後仍可選取，讀檔／DXF／環形件原有流程保留。 | SPEC-4、8、29、44；DEC-4、53 | 有；生命週期例外見 REV-16 | 第 11、13 項 |
| 四語系（繁中、簡中、英、俄）：移除 `AutoSortPathAction`、`AutoSortPathDlg`、`ManualOrderAction`、`OrderDialog`、`CalibrationREFDlg`；新增 `PathOrderAction`、`PathOrderDlg`、`PathTargetActionBase`；`SelectFace/SelectWire/SelectPath` 各由 `Action` 檔名改為 `Component`。 | SPEC-16、29、30；DEC-4、26、41 | 部分／清單不符，見 REV-15 | 第 11 項部分，見 REV-15 |
| 語系鍵：主視窗兩個排序入口與提示合一、`CommonUI` 加共用「完成」、`ManualTransformDlg` 加 `m_btnApply`；`CAMEditor` 的兩個類型警告整合為 `UnsupportedPath`，孔／飛邊的 `PathCannotSelect` 改用共用提示。輪廓編輯、G 碼、微連、R 角、分割移除 `NotContourPath`；R 角另移除 `StatusSelectPath`，起點移除 `CannotGetPathGeomInfo`、`PathNotClosed`；不能概括成每個 dialog 都刪確認／取消鍵。 | SPEC-15、18、28、30；DEC-41 | 部分，見 REV-15 | 第 11 項部分，見 REV-15 |
| `.sfa`、機構檔、`AppSetting.xml` 未見 schema、讀寫欄位或格式變動；後處理、NC 寫出格式及 `CncManager` 介面未見直接修改。非封閉尺寸補償有意變更幾何計算；格式沒改，不代表既有專案產生的 NC 內容已證實等價。 | SPEC-35、44；DEC-13、20、53；TEST-20 | 輸入格式有；輸出等價待既有專案比對 | 第 10 項說明補償；不宣稱既有 NC 已驗證 |
| 新增交握檢查工具及架構規範（開發者可見，不是新加工功能）。 | SPEC-36～39、41；DEC-7、38、39、47 | 有 | 第 12 項 |

### 架構異動總表

| 介面、所有權、繼承或資料流異動 | 對應 SPEC／DEC | Spec 是否已編列／缺項 |
| --- | --- | --- |
| `IEditorAction` 加 `Activate`、`UsesPathSelection`；刪除舊 `EditCAMActionBase`、`KeyMouseActionBase` 路徑。`EditActionBase` 接 Context、持有至多一個 dialog，統一啟動、結束、解訂閱及關窗，子類於 `OnEnd` 清理。 | SPEC-1～4、9、28、38；DEC-16、25、53 | 有；覆寫與異常收尾見 REV-16、17，契約見 REV-23。 |
| `EditorContext` 提供 DataManager、Viewer、TreeView、ViewManager、owner、共用選取；由 Editor 建好共用選取後設一次，Action 不從主窗找 owner。讀／存／DXF／環形件的檔案與進度對話框也用此 owner。 | SPEC-3、4、8、44；DEC-25、53 | 主規格有；初始化先後及例外見 REV-23。 |
| **路徑對象 8 個**：`LeadAction`、`OverCutAction`、`TraverseAction`、`PathCompensationAction`、`PathEditAction`、`PatternAction`、`FlyCutAction`、`LockABAction` → `PathTargetActionBase`；建構不帶路徑，執行中以清單順序取目前選取，限制／代表值／資料通知共用。 | SPEC-5、8、18、28、31、34、40；DEC-22、30、36、51 | 歸屬有；空態／通知見 REV-14、19。SPEC-28 泛稱整合載入，飛切仍自行略過群組取得 `ContourCache`（不是允許混選建群）；交接與 TEST-15 已記理由，Spec 補此邊界見 REV-22。 |
| **路徑點 7 個**：`MicroJointAction`、`RCornerAction`、`ContourEditAction`、`ToolVectorAction`、`SplitPathAction`、`StartPointAction`、`ExtendedGCodeAction` → `PointEditActionBase`；從路徑基底衍生、重建點選取、開關點模式，輪廓編輯／分割指定 CAM 點，其他可用 CAD 點。 | SPEC-5、6、8、22、28、34；DEC-10、22 | 歸屬有；`CreatePointSelection`、`OnTargetsTaken`、`SetUnpickablePaths` 的分工未完整編列，見 REV-22；不是重提 REV-4 的回呼參數。 |
| **零件特徵／操縱器 10 個**：`AddPointAction`、`AddLineAction`、`WireDiscreteVertexAction`、`ThreePtTransformAction`、`AxisTransformAction`、`ManualTransformAction`、`MeasureAction`、`AddPathAction`、`DesignSupportBracketAction`、`CNCThreePointAction` → `FeaturePickActionBase`；Editor 停共用選取，宿主擁有各步驟的特徵輸入。校正不再實作 `IDisposable`，交由 Action 結束流程。 | SPEC-7、8、14、24、26、32、33；DEC-32、42、52 | 歸屬有；校正清理責任、三點轉換分階段與夾具 tree 名單見 REV-20、22。 |
| **直接繼承 7 個**：`SewPartAction`、`EntryAndExitAction`、`PathOrderAction`、`ReadProjectFileAction`、`SaveProjectFileAction`、`GlassDXFImportAction`、`PlaceRingShapeAction` → `EditActionBase`；不由基底自動追蹤路徑不等於不讀選取。縫補在 `Start` 取快照，排序手動區讀即時選取，進入／退出以 `DataChanged` 通知全圖重繪。 | SPEC-3、4、8、28、30、31、44；DEC-33、53 | 歸屬有；總圖及全圖事件的分工見 REV-22，檔案狀態見 REV-16。以上共 32 個，沒有將 one shot 或選取元件算入。 |
| Editor 移除預設選取 Action、舊式同類結束與 legacy 分支，改管 `m_CurrentAction`、共用選取、實例／工廠兩種 `StartEditAction`、同入口 Activate、`RunOneShot`；CAD 的零件數／縫補選取與 CAM 的類型／數量驗證分開。 | SPEC-2、9～11、18～21、24；DEC-16、21、28、31、53 | 主流程有；工廠與實例的責任、驗證拒絕不插斷見 REV-22、27。先結束再建構的取捨沿用 REV-8，不重提。 |
| `CAMActionRule` 以類型、選取模式 `EPathSelectionMode`、支援判斷共用於限制、使能及驗證；`EEntryHint` 區分提示。`EditActionType` 移除 SelectObject／CalibrationREF，兩種排序併一種，補 one shot 對照值；CAD／CAM 始末、使能 map 向 `StartupForm` 發事件，保留檔案匯入事件，移除舊狀態與第二層功能鈕處理。 | SPEC-2、10、18～21、25～30；DEC-16、21、31 | 主規格有；列舉／入口獨立忙碌條件見 REV-11、22；檔案通知見 REV-16。 |
| 刪 `EditDialogBase<T>` 的確認、取消、預覽、回呼；`ActionDialogBase : FormBase` 提供 `CloseRequested`、`CloseByAction`、`SetEditEnabled`、可巢狀 `BeginFill`，數值另用 `SilentSetValue`。各 dialog 以具名事件往 Action，反向只呼叫方法；過切／補償的詢問回呼改為送值給 Action 驗證、拒絕才回填，新增路徑的字串回呼改 `ShowError`。 | SPEC-12～15、28、40；DEC-23～25、40、50 | 主規格有；查詢回呼的替代及錯誤回傳方向只在交接、規範，補 Spec 見 REV-22；成員說明見 REV-23、25。 |
| `CommonButtonText.Complete` 新增到共用文字及四語系；軸向轉換、排序、校正、新增路徑對話框改基底，套用／重設／完成各自送事件，不再由 dialog 自行關閉、寫工藝值或觸發額外回填。 | SPEC-12～15、26、30、32、37、40；DEC-23、35、41、52 | 有；見 REV-21（公開型別）、REV-25（共用文字語意）。 |
| 選取不再是 Action：`SelectionComponentBase` → `SelectObjectComponent` → `SelectPartComponent`／`SelectPathComponent`；`IndexSelectComponentBase` → CAD／CAM 點元件；面、線選取由宿主建置與釋放。CAD 擁有零件選取，CAM／模擬擁有路徑選取，從物件、tree、畫布鏡射集合。 | SPEC-16、17、21、24、28、38；DEC-15、26、28、48 | 有；各元件 XML 見 REV-24；模擬使用新限制不改加工行為。 |
| `ViewerInputHook` 掛／解滑鼠、鍵盤，轉送 `IViewerInputReceiver`，不是 hook 自身的虛擬方法；元件、特徵基底及排序都可接收，專用 tree `SelectionChanged`、`NodeDoubleClicked` 仍由需要者訂閱。 | SPEC-7、17、28、30；DEC-26、27；TEST-15 | 部分：介面、使用者及專用事件例外見 REV-22、24。 |
| `ApplyConstraint`／`IDisposable` 取代各 Action 鎖定清單與排除／還原 API；單選、支援類型、畫布不可點與宿主點辨識分開。只命中路徑點不清共用選取，`SetSelectedIDs` 供 Editor 在重建 tree 後鏡射，不是 Action 自行選路徑。 | SPEC-5、6、21～23、28；DEC-18、22、28 | 部分：宿主判斷與 Editor 設選取的 API 見 REV-22、24。新加入合法路徑是否重套限制已於 REV-7 處置。 |
| `DataManager` 是唯一清單通知者；`PathListChanged(PathListChange)` 取代零散新增／刪除與靜默 API。異動範圍可巢狀，一次操作僅報淨變化；取代兩端不再列入 `Added`／`Removed`，`HasMembershipChange` 讓 Editor 區分成員變化與純重排／reset。 | SPEC-23、42～45；DEC-18、43～45、49 | 部分：事件集合互斥與屬性只在交接、取代者順序規格相反，見 REV-22、25。 |
| 原子操作由 `AddFlyCutGroup`、`RemovePath`、`ReplacePath`（另指定首選分段）、`MovePath`、`SetSortedPathIDList` 記錄；呼叫端不代發、移除安靜版與外部插入／移除。CAM 在活動期間訂閱，整份讀入／CAD 匯入在適當時全量同步，重建顯示、接續選取、成員變更才靜默做 IK，移除 `SplitCompleted` 與資料層要求 IK。 | SPEC-23、42～45；DEC-43～45、49、53 | 有；純重排選取見 REV-12，靜默提示差異見 REV-27。 |
| `PathOrderAction`／`PathOrderDlg` 取代手動與自動兩套 Action／dialog；共用選取、hook、tree 旗標按 ID，`CAMEditor` 負責排序顯示與結束時優化，演算法仍由 `PathSortHelper` 負責。刪未使用的校正參考點 Action、dialog、入口。 | SPEC-24、29、30、44；DEC-4、33、34 | 有；可見性／`OrderMode` 移除見 REV-21，順序判斷見 REV-13。 |
| `ContourOffsetHelper.ApplyOffset` 接受開放輪廓，補償 Action 先驗整批、再寫入；`ContourCache` 延用同一演算法，沒有新增持久化欄位或改 NC writer。`CoordIconRenderer.Remove` 在尚未顯示時改為可安全呼叫，供第一次換對象時清理。 | SPEC-5、6、35、39；DEC-13、20、39 | 補償已編列；renderer 的清理前置條件僅見交接，見 REV-22。 |
| 新 `EditorActionCheck` 以隱藏桌面／主窗驅動；MyCAM 以 friend assembly 開放給它與 `ContourCompensationCheck`；移動 Action 驗證案例、保留演算法工具，UICheck 更新基底辨識與略過清單；三個 `.csproj` 配合產品檔案列舉、測試編譯及引用。未見生產用第三方庫、方案或 `Build.bat` 改版。 | SPEC-35～39、41；DEC-7、38、39、47 | 有（Spec 工具與 Plan STEP-1、6、12、13）；接受的 Release 測試環境限制不等於生產組態驗證。 |
| 開發規範新增 Editor 路由與交握原則，UI 規範更新基底、共用按鈕，測試規範加 Editor 對應工具；兩個檢查工具各有使用說明。 | SPEC-36、37、39、41；DEC-7、38、39、41 | 有；規範精簡見 REV-26。 |

### 各段結論與人工接手

1. **門檻**：已核對施工方紀錄，不能判為全通過。TEST-17 應分別核對四語系鍵集合、檔名／鍵遷移、客製翻譯的實際顯示；這是三種不同證據（REV-15）。
2. **追溯**：`Goal.md` 的 REQ-1～14、`Spec.md` 的 SPEC-1～45、`Plan.md` 的 TEST／STEP 與分支上的 STEP、REV 提交可對應，產品重構、測試與規範屬議題範圍。有編號不等於行為相符；分割提交時機、分類表、底層契約及公開型別差異見 REV-16、18、20～25、28。
3. **功能正確性**：優先處理 NC 等待期間重入、純重排丟失選取及孔姿態使能過期；另須涵蓋排序無淨變化、清空選取、檔案與例外收尾。既有單一情境的通過紀錄不能代替這些交叉情境。
4. **規範**：四語系同步與 UI／格式工具各有紀錄；XML 介面時機／前置條件、規範是否重複程式、語系遷移說明不是這些工具可以證明的事項（REV-15、23～26）。
5. **設計品質**：保留由資料層報事實、Editor 接續選取與執行 IK 的單一責任。需要修正的是同一按鈕由兩處無條件賦值、純重排與取代共用最後截斷、以及一次性結束未保障例外收尾，不必重寫整個交握架構。
6. **文件／驗收**：TEST-20 由人提供既有專案，使用相同設定與後處理比對基準及受審版輸出；TEST-21 依計畫補真實滑鼠、對話框前景、縫補完成、夾具生成、排序不足兩條及控制器等場景，先釐清微連測項。Release 環境限制沿用人已接受的結論；使用手冊也沿用前回合 TODO-8，不另開發現。
7. **Final review**：本回合完成指定範圍的靜態檢查，並非核准合併。人工項目及上表發現尚未處置完成。

## 第 4 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-24118 |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 比對基準 | 分支起點 `3af58216`；本回合只審 `5e100c64` → 受審 HEAD `97ec8609` |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-06 |

**門檻未通過。** 依 `Plan.md` 第 1.4 節的施工紀錄，Debug、Release 建置成功，Debug `EditorActionCheck` 149 案例通過，UICheck 靜態 33 個 Designer、runtime 繁簡中文各 44 個畫面通過，GuidelineCheck PASS。本回合依委託未重跑；Release 工具無法驗證 Release 版 MyCAM 是已接受的環境限制，不計為通過。TEST-20（既有專案 NC 比對）、TEST-21（真實輸入、目視與控制器）仍待人工，TEST-17 的遷移紀錄另見下表。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-29 | 3 功能 | 建議 | `MyCAM\Editor\CAMEditor.cs:648`、`MyCAM\LoadingManager\LoadingBarManager.cs:95`、`MyCAM\LoadingManager\LoadingBarManager.cs:99` | `ShowNCExport` 沒有回報是否成功；若建立或顯示進度窗失敗，`Show` 只記 trace 並釋放，呼叫端仍會產生 NC、傳檔並等待控制器，此時主視窗沒有被停用。應讓未取得主視窗停用保護的轉出在寫檔前中止並回報錯誤；保留 DEC-55 選定的進度條，不需要另設忙碌旗標。 | 不修正（人決定，2026-12-06；嚴重度調降為建議）：與既有匯入類功能相同，進度窗建立失敗只在 UI 環境異常時發生，後果是可能重複轉出而非資料損壞；中止轉出反而使進度條故障時無法轉出 |
| REV-30 | 3 功能／5 設計 | 提問 | `MyCAM\Editor\Action\EditActionBase.cs:61`、`MyCAM\Editor\Action\CAD\AxisTransformAction.cs:74`、`MyCAM\Editor\Action\FeaturePickActionBase.cs:30` | REV-17 的修正能在 `OnEnd` 失敗後關窗並通知 Editor，但軸向轉換若在提交或恢復顯示時拋錯，就到不了第 92 行的 `base.OnEnd()`；舊操縱器與輸入 hook 可能和下一個 Action 同時接收滑鼠事件。新增的失敗案例直接繼承 `EditActionBase`，沒有掛輸入；建議讓解除輸入與移除操縱器不依賴提交成功，並驗證換下一功能後舊接收者不再被呼叫。 | 不修正（人決定，2026-12-06）：REV-17 已保證 Editor 狀態；讓每個子類的清理都能防例外屬擴大範圍，清理拋例外本身是缺陷，於發生處修正 |
| REV-31 | 3 功能 | 提問 | `MyCAM\Editor\Action\EditActionBase.cs:64`、`MyCAM\Editor\Action\EditActionBase.cs:127` | REV-17 的「保留原例外」只在後續清理成功時成立：`CloseByAction()` 若在關窗或 `Dispose` 時拋錯，同一個 `finally` 的 `EndAction` 就不會執行；原本的 `OnEnd` 例外也會被蓋掉，再次 `End()` 則直接返回。建議將關窗與通知分開保護，保留第一個例外並記錄後續失敗，補「提交與關窗都失敗」的案例。 | 已修正（待人確認）：關閉 dialog 與結束通知各自以 finally 保護 |
| REV-32 | 3 功能／5 設計 | 建議 | `MyCAM\Editor\Action\CAM\LockABAction.cs:141`、`MyCAM\Editor\CAMEditor.cs:859`、`MyCAM\Editor\CAMEditor.cs:909` | 孔姿態的入口現在會刷新，但每次修改角度也會先走一般重繪：開啟順序號且工件姿態非原位時，`ShowCAMData` 先按未轉換座標重建順序號並 `UpdateView`，隨後 `RefreshSimuResult` 才按姿態重畫；若模擬提早返回，第二次重畫甚至不會發生。建議讓使能刷新不強迫一般重繪，或在同一畫面更新中完成；TEST-21 可打開順序號核對這個情境。 | 已修正（待人確認）：只在路徑是否為孔姿態改變時通知 Editor，改角度不觸發一般重繪 |
| REV-33 | 3 功能 | 提問 | `MyCAM\Editor\Action\PathTargetActionBase.cs:82`、`MyCAM\Editor\Action\CAM\MicroJointAction.cs:44`、`MyCAM\Editor\Action\CAM\MicroJointAction.cs:63` | REV-19 的空選取預設回填不會經過微連自己的覆寫：點選 A 的既有微連後清空，停用的長度欄仍顯示 A 的值；改選 B 並點尚無微連的點，會直接把該值寫入 B。建議用這個跨路徑案例確認：若依 DEC-22 的空態規則，就靜默重設長度；若長度要當作連續新增用的工具參數，應區分它與「所選微連的長度」，並寫明預期。 | 已修正（待人確認）：維持現況，長度欄定位為新增微連用的工具參數（分支起點同一路徑內即如此），在 Spec 寫明 |
| REV-34 | 1 門檻／3 功能 | 必修 | `Doc\AUTO-24118\Plan.md:230`、`MyCAM\StartupForm.cs:811`、`MyCAM\StartupForm.cs:835` | 新增的人工測項要求讀檔、存檔開始時按鈕亮起，但兩者都不在 `m_CADEntryButtonMap`，`LightEntry` 查不到即返回；新增 `base.Start()` 能送出狀態事件，不能達成這個畫面預期。請對齊測項與產品：若要求亮鈕就補映射；若只要求生命週期，就直接計數開始、結束與 `ActionCompleted`，並保留 DEC-53 已接受的存檔取消語意。 | 已修正（待人確認）：刪除 TEST-21 讀檔與存檔列，改以自動案例計數開始、結束與完成事件 |
| REV-35 | 1 門檻／6 文件 | 提問 | `Doc\AUTO-24118\Plan.md:257`、`Doc\AUTO-24118\Spec.md:315` | REV-15 處置後本增量又刪了 `EditDialogBase`，所以相對分支起點每語系實際刪 **6** 檔，不是 TEST-17 寫的 5 檔；其餘為新增 3、改名 3。舊版 133 案例能啟動也不能辨別翻譯來源，建議更正計數，並以例如 `SelectWireComponent.NoPathSelected` 的可辨識客製字串記錄改名前回退、改名後讀回的結果，不更動已接受的檔名。 | 已修正（待人確認）：刪除檔數更正為 6，可行時補客製字串改名後讀取的實際驗證 |
| REV-36 | 1 門檻 | 建議 | `Tools\EditorActionCheck\HandshakeCases.cs:74`、`Tools\EditorActionCheck\HandshakeCases.cs:85`、`Tools\EditorActionCheck\HandshakeCases.cs:92` | 無控制器的正常轉出和「產生 NC 失敗」都會新增一筆 log；案例只檢查筆數與 `Task.IsCompleted`（失敗的 Task 也為真），且在斷言前已刪檔，所以即使轉出從未產生 NC 仍可能通過。建議取回 Task 結果，並在清理暫存檔前斷言已寫出非空 NC、訊息是「成功轉出、未連線」，顯示結果時主視窗已恢復且進度窗已關。 | 已修正（待人確認） |
| REV-37 | 5 設計／測試 | 建議 | `Tools\EditorActionCheck\HandshakeCases.cs:60`、`Tools\EditorActionCheck\HandshakeCases.cs:74` | 30 秒期限在呼叫 `ConvertNCAsync()` **返回後**才建立，但存檔對話框在第一個 `await` 前就阻塞；若自動填名沒有成功，計時器又已把該視窗標成回答過，隱藏桌面的整套檢查會無限等待。建議在開窗前設截止時間，讓處理模態訊息的計時器到期時取消對話框並將案例判為失敗。 | 已修正（待人確認） |
| REV-38 | 4 規範／6 文件 | 建議 | `.github\coding\editor-action.md:125`、`Doc\AUTO-24118\Spec.md:101`、`MyCAM\Editor\Action\CAM\PatternAction.cs:199` | 新增的「其他 Action 寫入的資料不影響入口條件，通知只為重繪」有反例：標準圖元能在同一 ID 上將輪廓換成標準圖元，方向、微連等入口的條件也跟著改變。保留 DEC-10 所要求的兩種姿態互斥理由即可，刪掉對其他 Action 的通則，避免日後把必要的使能刷新拿掉。 | 已修正（待人確認） |
| REV-39 | 4 規範 | 建議 | `MyCAM\Editor\Selection\IndexSelectComponentBase.cs:25`、`MyCAM\Editor\Selection\IndexSelectComponentBase.cs:172`、`MyCAM\Editor\Action\CAM\SplitPathAction.cs:94` | `IndexChanged` 新註解說索引是子類點清單的 0-based 位置，但有對照表時實際送出原始 CAD 索引，其中封閉輪廓的結尾可以是 `CLOSED_POINT_INDEX`（−1），不是可直接取用的陣列位置。建議分別寫明無對照表、有對照表及封閉端點的回傳值，保留生成點不回報的規則。 | 已修正（待人確認） |
| REV-40 | 4 規範 | 建議 | `MyCAM\Editor\Selection\SelectWireComponent.cs:221`、`MyCAM\Editor\Selection\SelectWireComponent.cs:244`、`MyCAM\Data\DataManager.cs:657` | `SelectDone` 的新 XML 把 `null` 寫成已新增路徑，但 `AddPath` 逐組驗證，無效邊組可全被略過；呼叫端仍結束元件並回傳 `null`。建議將契約寫成「有選邊即提交、結束；不保證新增筆數」，以免宿主拿 `null` 當作已產生路徑的證據。 | 已修正（待人確認） |
| REV-41 | 2 追溯 | 建議 | `Doc\AUTO-24118\Spec.md:317`、`Doc\AUTO-24118\Discussion.md:163` | 語系遷移清單已補齊，但 DEC-26 只決定「選取元件與 Action 分開」，沒有記錄已接受三組客製語系舊檔名不再生效的相容性決定；目前明確的接受紀錄在 REV-15 的處置。建議把這個既有決定補入 DEC 並由相容性表引用，不必重新決定或再改檔名。 | 已修正（待人確認） |
| REV-42 | 6 文件 | 建議 | `Doc\AUTO-24118\README.md:23`、`Doc\AUTO-24118\README.md:26` | 交接已更新成 149 個案例，卻仍寫「final review 尚未開始」，下一步也是首次委託；實際上第 3 回合已受審且 STEP-14 已提交，接手者可能重審整個分支。建議寫明目前是增量複審、人工門檻未過，並保留 TEST-20、TEST-21 的責任與記錄位置。 | 已修正（待人確認） |

**其餘核對結果：** `FollowSelection` 對純重排不再截斷既有多選，`IsOrderChanged` 比對進入與目前的 ID 順序，重複套用相同排序、手動移回原位都有對應案例。四個檔案 Action 的完成通知已移入防重入的 `OnEnd`；引線、過切與尺寸補償的新增案例會查空態、無寫回及重選基準。DEC-1 修訂的按鈕提交與切點下限、DEC-54 的有效可見性、DEC-55 的正常進度窗與結果訊息順序，都有對應規格及實作；發版草稿已分開說明排序起點、飛切提示及 NC 進度條。工具 README 已刪除 helper 清單，保留執行組態與共享狀態的說明。此結論只涵蓋 STEP-14 增量，不是合併核准。

## 第 5 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-24118 |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 比對基準 | 分支起點 `3af58216`；本回合只審 `97ec8609` → 受審 HEAD `03115383` |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-06 |

**門檻未通過。** 依 `Plan.md` 第 1.4 節的施工紀錄，Debug、Release 建置成功，Debug `EditorActionCheck` 155 個案例通過；UICheck 靜態 33 個 Designer 無問題，未改畫面，runtime 沿用前次繁簡中文各 44 個畫面的結果；`GuidelineCheck -Issue Doc\AUTO-24118` 為 PASS。本回合依委託未重跑。TEST-20（既有專案 NC 比對）與 TEST-21（真實輸入、目視與控制器）仍待人工；Release 版工具無法對 Release 版 MyCAM 執行是已接受的環境限制，不列為通過。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-43 | 3 功能／5 測試隔離 | 必修 | `Tools\EditorActionCheck\LanguageCases.cs:28`、`Tools\EditorActionCheck\LanguageCases.cs:40`、`Tools\EditorActionCheck\LanguageCases.cs:65` | 兩次執行雖用不同桌面，卻檢查、寫入及刪除同一組客製檔；`File.Exists` 到 `WriteAllText` 之間若有另一方建立檔案，就會覆寫它，`finally` 甚至會刪掉本次尚未建立的新檔。建議讓案例使用獨立的暫存應用程式目錄；若必須共用，應以 `FileMode.CreateNew` 取得各檔的所有權，只清理本次成功建立的檔案，並驗證同時執行不會改動別人的檔案。 | 待修正（人同意，2026-12-06） |
| REV-44 | 1 門檻／3 功能 | 必修 | `Tools\EditorActionCheck\LanguageCases.cs:34`、`Doc\AUTO-24118\Plan.md:256` | TEST-17 的結果寫「仍讀產品字串」，實際只斷言「不等於舊客製字串」；產品 XML 漏掉 `NoPathSelected` 時，`GetString` 回傳空字串也會通過，下一步又可單靠新客製檔取得正確值。建議從目前語系的產品檔取得該鍵的非空預期值，舊檔名情境比對完整值，新檔名情境再比對客製值。 | 待修正（人同意，2026-12-06） |
| REV-45 | 3 功能／4 契約 | 提問 | `MyCAM\Editor\Action\EditActionBase.cs:49`、`MyCAM\Editor\Action\EditActionBase.cs:67`、`Tools\EditorActionCheck\ActionFlowCases.cs:228` | REV-31 採用巢狀 `finally` 後，即使關窗失敗也會呼叫 `EndAction`；但雙重失敗時，呼叫端只收到關窗例外，拿不到最初的 `OnEnd` 例外，新案例接受任一訊息，因此不能佐證 REV-17 所記的「保留原例外」。建議保留第一個例外的堆疊並記錄後續失敗，案例明確區分兩者；若決定只保證通知、由最後一個例外往外拋，則明訂這個契約，XML 也應區分「嘗試關窗」與「已關閉」。 | 待修正（人同意，2026-12-06） |
| REV-46 | 1 門檻／3 功能 | 建議 | `Tools\EditorActionCheck\HandshakeCases.cs:198`、`Tools\EditorActionCheck\HandshakeCases.cs:203`、`Tools\EditorActionCheck\HandshakeCases.cs:243` | 存檔取消後改按讀檔，案例只查存檔的 `End` 次數；即使插斷漏發或重發 `ActionCompleted` 仍會通過，且所有讀存檔案例都是對話框出現後才開始聽完成事件。建議在收到開始通知時即訂閱，分別斷言取消時尚無結束或完成、讀檔開始前存檔兩者各一次，再對保留的舊 Action 呼叫 `End()` 確認不重發；不改 DEC-53 的取消行為。 | 待修正（人同意，2026-12-06） |
| REV-47 | 1 門檻／3 功能 | 建議 | `Tools\EditorActionCheck\HandshakeCases.cs:94`、`Tools\EditorActionCheck\HandshakeCases.cs:99`、`Tools\EditorActionCheck\HandshakeCases.cs:134` | 無控制器轉出的案例已能辨認檔案、log 內容與寫入時機，卻把所有非檔案對話框一律關閉，不檢查結果訊息框是否出現。只移除成功分支的訊息框、保留同一筆 log，案例仍會通過，與 SPEC-47 所採的「沿用結果訊息與訊息框」不符；建議辨認並計數預期的結果框，其他框視為失敗。 | 待修正（人同意，2026-12-06） |
| REV-48 | 5 測試隔離 | 建議 | `Tools\EditorActionCheck\HandshakeCases.cs:146`、`Tools\EditorActionCheck\HandshakeCases.cs:157`、`Tools\EditorActionCheck\HandshakeCases.cs:161` | 存檔案例先刪暫存檔，才結束 CAD Action、還原標題並切回 CAM；若檔案因未釋放而刪除失敗，後續共用主視窗的案例會留在 CAD 模式，連帶失敗。建議把模式切換放進受保護的區段，並讓 UI 還原不依賴刪檔成功，同時保留刪檔失敗的診斷。 | 待修正（人同意，2026-12-06） |
| REV-49 | 4 XML 註解 | 建議 | `MyCAM\Editor\Selection\IndexSelectComponentBase.cs:28`、`MyCAM\Editor\Selection\IndexSelectComponentBase.cs:230` | 新的 `GetIndexMap` 註解把每一項都稱為會回報的原始 CAD 索引，但 CAD 補償對照表可以包含生成點標記 `-2`，點選時會略過；`-1` 則是 CAM 點清單另外加上的封閉終點，不是每份封閉輪廓的 CAD 對照表都有。建議分開描述對照表能存哪些值，以及 `IndexChanged` 實際會送出哪些值，避免宿主把生成點標記當索引。 | 待修正（人同意，2026-12-06） |
| REV-50 | 2 追溯／6 文件 | 建議 | `Doc\AUTO-24118\Spec.md:49`、`Doc\AUTO-24118\Plan.md:216` | REV-33 已決定微連長度是工具參數，Spec 也寫了換路徑不重設；但這項跨路徑行為只在處置欄有決策紀錄，既有微連案例與人工測項都只核對同一路徑。建議在 DEC 補記既有決定並由 Spec 引用，補「取 A 既有長度 → 清空 → 在 B 新增」的預期值；Release Note 的換路徑說明可一併提醒此欄會沿用，不需改產品行為。 | 待修正（人同意，2026-12-06） |

**其餘核對結果：** 兩個提交分別記錄第 4 回合處置與 STEP-14 修正，六個新案例都能對回計畫。`LockABAction` 在取得或清空對象時重設比較基準，寫入後用與飛邊姿態入口相同的判斷比較 ID 集合；新增案例同時確認角度確實寫入而未多發通知，兩個方向的模式切換各通知一次。是否有畫面閃動仍由 TEST-21 確認。選線 `SelectDone` 的 XML 已區分「已提交」與「確有新增」；架構規範保留兩種姿態互斥與避免重繪的理由，不再推論其他 Action。DEC-56、Spec 相容性清單及 Release Note 的舊檔名遷移方向一致；README 已交代增量範圍與人工接手項目。本回合完成靜態複審，不代表 final review 通過。
