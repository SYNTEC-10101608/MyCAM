# AUTO-24118 重構 Editor/Action/Dialog 互動框架

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 分支起點 | `3af58216`（RLS_0.50.0） |
| 類型 | feature（重構，可接受規格與架構異動） |
| 狀態 | 階段 11 final review 進行中：TEST-21 發現的兩個問題已回溯並施工（DEC-58、DEC-59，STEP-15），待人確認後續 TEST-20、TEST-21 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動 |
| [Plan.md](Plan.md) | 測試（TEST）、實作（STEP）、SPEC 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |
| [Review.md](Review.md) | Review 回合與發現（REV） |

## 交接

1. 目前階段：階段 11 final review 進行中，尚未通過；2026-12-07 人執行 TEST-21 時發現兩個問題，人已決定處置（DEC-58、DEC-59），已依議題流程第 4 節回溯規格並施工（STEP-15，實作細節見注意第 4.10 項，待人確認）。規劃審查於 2026-12-05 通過；階段 10 自我 review 為 Review 第 1、2 回合。final review 委託 GitHub Copilot CLI 進行三回合，委託 review 已結束：第 3 回合審整個分支，第 4、5 回合各增量複審前一回合的修正；三回合的發現都已依人於 2026-12-06 決定的方向處置，修正記在 STEP-14（見 [Review.md](Review.md)）。人於 2026-12-06 決定範圍外檔案 Action 一併遷移（DEC-53，STEP-13 已完成），並確認 Review 第 1 回合各項與下方注意第 4 項的實作細節。測試結果見 `Plan.md` 第 1.4 節（2026-12-07 STEP-15 後：Debug、Release 建置成功，`EditorActionCheck` 157 個案例全過，GuidelineCheck 通過；UICheck 沿用 2026-12-06 的結果，STEP-15 沒有改畫面）。
2. 下一步（人工接手，AI 協助）：
   1. 人確認注意第 4.10 項 STEP-15 的實作細節。
   2. 執行 TEST-20（既有專案的 NC 輸出不變，專案檔由人自備，TODO-5）與 TEST-21（真實滑鼠與目視操作，`Plan.md` 第 1.3 節的表，含 2026-12-06 新增的模型縫補「完成」、只有 1 條路徑時「套用」停用、三點校正「完成」、轉出 NC 進度條四列，以及 2026-12-07 新增的路徑點點歪、Action 結束後的選取顯示兩列），結果填入 TEST-21 表與 `Plan.md` 第 1.4 節；發現問題時依議題流程第 4 節回溯。
   3. 由人依 TEST-20、TEST-21 的結果與委託 review 第 3～5 回合的處置判定 final review 是否通過；通過後依 release-note skill 定稿 Release Note（草稿在本檔 Release Note 一節）、組 merge log。
   4. DoD 尚未勾選：第 1 段第 1 項、第 3 段第 1 項（待 TEST-20、TEST-21），final review 組 3 項。
   5. 已 push 到 `origin`（GitHub）的同名分支並設定追蹤；之後的 commit 照常 push 到同一分支。
3. 注意：
   1. 本議題整體屬於重點對象清單第 3 類（實作架構異動），`Spec.md` 第 2 節開頭統一聲明需人工確認。
   2. **盤點異動必停（DEC-37）**：任何階段發現 `Goal.md` 的現況盤點或 `Spec.md` 依據的現況有誤或有新補充，停下受影響的工作，在對話提出並寫入待討論，決定後記錄到主文件與 `Discussion.md`。
   3. 讀檔、存檔、DXF 匯入、環形件的檔案 Action 已改以 `EditorContext` 建構（DEC-53），舊建構子與 `IsLegacy` 已刪除，Editor 對它們走一般流程（共用選取持續運作）；存檔在檔案對話框按取消時 Action 不結束是既有行為，未改，人已接受取消後選取仍可用。
   4. 實作已定的細節（人已於 2026-12-06 確認）：`ActionDialogBase.SetEditEnabled` 與入口的提示都顯示在 log 面板；入口驗證失敗時不再結束目前 Action（Spec「提示並不進入」）；`EditorActionCheck` 以 `MyCAM\bin\<組態>` 為應用程式目錄的 AppDomain 執行、UI 執行緒切到隱藏桌面，案例結束直接結束程序（關閉主視窗會跳存檔詢問）。
      1. STEP-5：`PathListChange` 的 `Added`、`Removed` 不含取代關係的兩端（取代另列於 `Replacement`），另提供 `HasMembershipChange`；`ReplacePath` 多一個參數指定第一順位分段的索引；`SelectObjectComponent` 新增 `SetSelectedIDs` 供 Editor 依清單異動重設選取（tree 重建後也靠它重新同步）；路徑清單異動（新增、刪除、分割、飛切建立與解除）後的 IK 優化一律由 Editor 依事件靜默執行，飛切建立與解除因此不再顯示「已完成起點旋轉軸自動優化」（人工按「優化軸向」、排序、鎖定 AB、刀向編輯仍顯示）；自動排序後不再改選第一條路徑（第 1.3 節第 5 項「重排」，原屬 STEP-10 的規格提前生效）；`EditStart` 剔除不存在的選取由既有的清空選取達成。
      2. STEP-6：非封閉輪廓的角點解算在端點側以端點切線作為線段；修剪會吃掉端點時視為尺寸補償失效，沿用現有失效處理退回原輪廓（`TestFailedSizeCompensationFallsBack` 的行為），不回傳 null。`TestInvalidOffsetInputs` 刪除「非封閉輸入應被拒絕」一行（SPEC-35 改變此行為），其餘 22 個原案例不變。
      3. STEP-7：
         1. `PathTargetActionBase` 的對象依路徑清單順序排列；選取為空的提示「請選擇路徑」與不可選取的提示「選取的路徑不支援此功能」放在新的 `PathTargetActionBase` 語系檔，取代孔姿態專屬的「選取到的路徑不支援孔姿態」（語系鍵已刪）；代表值以 `GetRepresentative`（一致取該值，否則取預設值）逐欄位計算，標準圖元在類型不一致時顯示輪廓。
         2. dialog 對 Action 的查詢回呼（`OverCutDlg.CheckValueGeomRestriction`、`PathCompensateDlg.IsGeomConstraintExceedsLimit`）改為 Action 收到參數事件後驗證，拒絕時呼叫 dialog 的方法退回上一次被接受的值。
         3. 標準圖元：數值欄位離開焦點但值未改不再發事件（否則多選時會把代表值整組寫入）；換類型時座標反向歸零屬同一次變更，在回填範圍內處理；「自動識別」不再結束 Action，結果回填為代表值。
         4. 空移：換選取時以代表值畫安全邊界預覽（不寫資料）；`TraverseDlg` 建構時以預設值回填一次，單獨開啟時只顯示所選模式的面板。位置補償的「重設」即「歸零」（基準改為 0）；`PathEditDlg` 移除 `Shown` 時的預覽。
         5. 孔姿態：換對象時的 IK 優化沿用現況，進入時的第一次取得對象不執行。`FlyCutDlg` 原本沒有結束按鈕，依 SPEC-15 加「完成」，「移除」「新增」左移。`FlyCutAction.TryChangePath` 保留（略過群組並載入 `ContourCache`，與基底行為不同，程式已註明）。
         6. TEST-11 的「收縮崩潰」改以法向補償讓法向朝外的圓形路徑崩潰：尺寸補償的崩潰沿用舊行為保留原輪廓，不會被拒絕（`TestLegacyFullyCollapsedSizeContour`）。
      4. STEP-8：
         1. `PointEditActionBase`：子類實作 `OnPointSelected( int nIndex, TopoDS_Shape selectedVertex )`（多帶點到的頂點供高亮，SPEC-6 已於 REV-4 改為與實作一致）；以 `CreatePointSelection` 選擇 CAD 點或 CAM 點的選取元件（輪廓編輯、分割路徑用 CAM 點）；以 `SetPointMode` 開關路徑點模式。`PathTargetActionBase` 為此新增 `SetUnpickablePaths`（重套選取限制）與給中間基底用的 `OnTargetsTaken` 掛點。
         2. 點選只命中路徑點時不改變共用選取，該次點選交給路徑點選取元件；否則點路徑點會清空選取而結束編輯。是否為路徑點由路徑點選取元件以自己的頂點表判斷（與它點選路徑點用的判斷相同），經 `SelectionConstraint` 交給共用選取；點到零件或空白處照常清空。TEST-6 以真實畫布點擊驗證，並以拿掉此規則確認案例會失敗。
         3. R 角不再停用 Delete 鍵，依 one shot 規則先結束 Action 再刪除（SPEC-21）；規則待調整，見 TODO-7。分割路徑與輪廓編輯、起點、飛邊姿態的 dialog 原本沒有結束按鈕，依 SPEC-15 加「完成」；分割路徑的「分割」改為一般按鈕並左移。
         4. G 碼：已選路徑、在「控制點」位置但尚未點選點位時，位置選項可用（屬於路徑），點位的參數欄位停用（現況整個 dialog 停用到點選為止，與 Spec 第 1.5 節第 1 項不符）；選取變空再選回時維持原位置（Spec 第 1.3 節第 3 項）。
         5. 起點：進入時選一條為手動、其餘為自動（沿用現況，空選取進入為自動）；容差改以 `ToleranceChanged` 事件交給 Action，不再由 dialog 直接改參數物件。
         6. 輪廓編輯：「清除資料」以靜默設定歸零輸入框，只發一次事件；「重置資料」由 Action 回填歸零。現況 `ResetParam` 以非靜默方式歸零，防抖延遲後會在旗標解除後補發事件，已改為靜默設定。
         7. 飛邊姿態：角度編輯、保持、Z 向、還原、翻轉後的回填改由 Action 呼叫（現況由 dialog 自己重讀共用的參數物件）；`m_IsUpdatingUI` 由回填範圍取代。已設孔姿態的路徑不可選取（CAMActionRule），因此「恢復孔姿態」實際只會還原插值模式的姿態資料，TEST-3 以此驗證。
         8. `CoordIconRenderer.Remove` 在尚未顯示時不再拋例外（輪廓編輯在第一次取得對象前會清除座標圖示）。
         9. `PathTargetActionBase` 的選取限制內容（單選、畫布不可點的路徑、路徑點判斷）不變時不重套，因為重套會逐條啟停畫布上全部路徑的點選。Action 執行中新增的路徑（分割、飛切建立與解除）在畫布上的可點性不另依限制重套；目前新增的路徑都是該 Action 可選的類型，沒有實際問題（REV-7）。
      5. STEP-9：
         1. `FeaturePickActionBase` 本身實作 `IViewerInputReceiver` 並持有 `ViewerInputHook`；有 dialog 時（含三點轉換點完三點才出現的 dialog）畫布 Esc 不結束。
         2. 軸向轉換：`AxisTransformDlg` 改為 `internal`，事件為 `Displace`、`Rotate`、`ResetRequested`；操縱器結果與重設以靜默設定加回填範圍回填。
         3. 工件對齊：「套用」為一般按鈕（`m_btnApply`，四種語系新增），「完成」為主要按鈕；換對齊方式只發 `ConstraintMethodChanged` 一個事件，由 Action 自己套用第一個參考軸面（原本 dialog 連發兩個事件）。
         4. 三點轉換：dialog 的「確定」改為「完成」並發出 `CompleteRequested`；dialog 出現後畫布點選不再作用（原本再點會重複開 dialog）。
         5. 量測：`MeasureDlg` 加「完成」；初始量測方式由 Action 以回填範圍設定後自己切換。
         6. 新增路徑：`AddPathDlg` 回傳錯誤字串的回呼改為事件，錯誤由 Action 呼叫 `ShowError`，進入選線步驟由 Action 呼叫 `ShowSelectWireStep`；`SelectFaceComponent`、`SelectWireComponent` 不再設定 tree（SPEC-24，tree 由 Editor 在整個 Action 期間停用）。
         7. 夾具設計：dialog 的回填（`ApplyParams`、`ResetPositionListsFromBBox`）不再發 `ParameterChanged`，由 Action 回填後自己更新預覽（原本 Action 要求 dialog 發事件再回到 Action）；建構時把 Designer 設定的初值靜默重設一次（現況這些初值會在開啟後經防抖延遲發出 4 次 `ParameterChanged`，TEST-8 抓到）；Action 的 dialog 欄位改名 `m_BracketDlg`，以免與基底的 dialog 混淆。
         8. 三點校正：`StartThreePointCalibration` 不再收 owner，dialog owner 取自 `EditorContext`；`CNCThreePointDlg` 新增「完成」（`m_btnComplete`，按鈕列最右，隨 `SectionStack.PlaceButtonBar` 移動）與 `CompleteRequested`，原本關閉時的儲存判斷與詢問（答「否」維持開啟）改由「完成」執行，標題列關閉回到基底行為直接結束、不寫入；`EditorActionCheck` 以新專案預設的「僅輸出圖紙點」驗證「完成」寫入圖紙點、關閉不寫入；`CNCThreePointDlg` 的 `m_Loading` 改用回填範圍，`SetDrawingPoint`、`SetWorkpiecePoint` 不再自己發 `InputChanged`（由 Action 呼叫後自行處理），格式化回填工作點與容差不再清除計算結果。
         9. 測試：`ModalDialog`（自 `HandshakeCases` 抽出）回答模態訊息。夾具設計在測試零件上選面後按「下一步」會卡在縫合（`ShapeTool.SewShape`，本議題未改動，原因未查），自動案例只測到選面為止，生成流程列入 TEST-21 人工測試。
      6. STEP-10：
         1. 模型縫補：`SewPartDlg` 的「確定」改為「完成」並發出 `CompleteRequested( 精度 )`，Action 縫補後結束；對象改在 `Start` 取自目前選取，建構子不再帶零件清單（TEST-1 的「不以路徑清單建構」）。自動案例只測關閉不寫入，縫補測試零件會卡在 `ShapeTool.SewShape`（同夾具設計），「完成」列入 TEST-21 人工測試。
         2. 進入/退出：刪除備份還原與「確定」，數值變更以 `ParamChanged` 立即寫入，加「完成」；重繪仍由 Editor 訂閱 Action 的 `DataChanged`（原 `PropertyChanged`）呼叫 `ShowAllCAMData( false )`。
         3. 路徑排序：`PathOrderAction` 自己掛 `ViewerInputHook` 收畫布雙擊與 Enter，另訂閱 tree 的 `NodeDoubleClicked`；以 `SelectionConstraint( null, 單選 )` 限制共用選取。旗標以路徑 ID 記錄，排序後 Editor 重建 tree 會清掉旗標圖示，Action 每次排序後重標。顯示暫停與結束時的軸向優化由 `CAMEditor.OnEditActionStart`/`OnEditActionEnd` 依 `PathOrderAction` 與 `IsOrderChanged` 處理（沿用 `ManualStartIO`）。dialog 上 Enter 在下拉選單與數值框以外才觸發插入。手動區的說明、「以旗標路徑為起點」與「上移」「下移」為新字串，四種語系同步；主視窗按鈕沿用手動排序的圖示。`SortMethod`、`CylinderAxisType`、`SortParams` 由 `AutoSortPathDlg.cs` 拆成獨立檔案。
         4. TEST-9 未自動化「路徑少於 2 條時『套用』停用」（測試資料無法只留 1 條路徑），列入 TEST-21 人工測試。
      7. STEP-11：
         1. `SimuEditor` 是 `AddLockedPaths` 唯一呼叫端，改為 `EditStart` 以 `ApplyConstraint` 套用不加工路徑的限制（進入時取一次清單），`EditEnd` 的 `base.EditEnd()` 之後釋放，行為不變；`CreatLockList` 改名 `GetNonProcessPathIDList`。
         2. `DataManager.ResetWithNewPart` 的私有參數 `shouldTriggerEvent`（控制 `PartChanged`，與路徑清單無關）改名 `isPartChangedRaised`，以通過 TEST-14 的靜態搜尋。
         3. TEST-1 新增「選取元件不是 Action」案例（Plan TEST-1 通過條件第 3 項），`TRANSITIONAL_SET` 刪除。
      8. STEP-12（指引異動與理由見 SPEC-36、SPEC-37、SPEC-41；GuidelineCheck PASS）：
         1. `editor-action.md` 整份檔案限定 MyCAM，比照 `ui-style.md` 不另包「專案：MyCAM」章節；飛邊姿態特例以「AUTO-24118 TODO-2」指向後續處理。
         2. 第 5 節第 3 項另寫入「dialog 不向 Action 查詢（不持有回呼）」，依據 STEP-7 的實作，SPEC-36 未明列。
         3. `Tools/EditorActionCheck/README.md` 的新增案例一節加「案例結束時恢復共用狀態，或註明後續案例依賴它留下的狀態」。
      9. STEP-13（DEC-53）：
         1. `LoadingBarManager` 的建構子只收 `Form`，檔案 Action 以 `EditorContext.DialogOwner as Form` 傳入（主視窗即 `Form`）；檔案對話框與 DXF 參數 dialog 直接以 `DialogOwner` 為 owner。
         2. 檔案 Action 的結束邏輯未改；Editor 對它們依 `UsesPathSelection`（為真）啟停共用選取並啟用 tree，取代原本進入前停止選取、不設定 tree 的舊流程。
         3. `ArchitectureCases` 刪除 `OUT_OF_SCOPE_SET`，4 個檔案 Action 列入 `EXPECTED_BASE_MAP`（歸屬 `EditActionBase`），TEST-1 的基底、建構子、IL 引用檢查都涵蓋它們。
      10. STEP-15（DEC-58、DEC-59，2026-12-07，**待人確認**）：
         1. 點歪不清空只在路徑點展開時生效（限制帶有宿主圖形判斷，`SelectionConstraint.HasHostShape`）：起點自動、G 碼不在「控制點」位置、選了多條時路徑點沒有展開，點空白處照常清空（DEC-58 寫「路徑點 Action 執行中」，此處收窄為展開路徑點時，理由是點歪的情境只在點路徑點時發生）。
         2. 「沒有命中路徑」以點選結果中沒有任何路徑 ID 判斷；CAM 模式下零件本來就不可點選，點零件與點空白處相同。點空白處時不重新映射畫布選取，與點路徑點時相同（被編輯的路徑在畫布上的高亮會被畫布點選清掉，tree 仍選中）；TEST-21 新增列目視確認。
         3. Action 結束時 `EditorBase` 一律重新映射一次共用選取（CAD、CAM、模擬都適用）。實作中發現 DEC-59 的盤點之外還有一處：路徑點選取元件（`IndexSelectComponentBase`）開始與結束時清除畫布選取，所以起點、輪廓編輯、微連、R 角、分割路徑結束後畫布也不顯示選取（自動案例拿掉修正時抓到）；同一個重新映射一併修正，已補進 `Goal.md` 第 1.9 節與 SPEC-23。
         4. DEC-59 的案例放在 TEST-7（tree 與共用選取），不是交接原寫的 TEST-6；DEC-58 的案例改寫 TEST-6 既有的畫布點選案例（原本斷言點空白處清空）。
         5. `editor-action.md` 第 10 節第 1.2 項原寫「不設例外」，改為指向新增的第 3 項；另新增第 4 項（重建只在清單改變時、Action 結束時重新映射）。
   5. `EditorActionCheck` 的執行方式（`README.md` 於 STEP-12 補）：先 `Build.bat <組態>`，再以 MSBuild 建置 `Tools\EditorActionCheck\EditorActionCheck.csproj`，執行 `bin\<組態>\EditorActionCheck.exe`（`-Visible` 改在可見桌面）。工具自行把 `reference` 下的 OCCT 與 `libccd\bin`（`FCLTool.dll` 的相依）加入 PATH；輸出中的 `wglMakeCurrent() has failed` 不影響結果；stderr 的 `RUN` 行可找出卡住的案例。UICheck `runtime` 的主視窗與部分 dialog 需要 OCCT，執行前把 `reference`、`reference\OCC7.6.0-vc14-64CompilationResults`、`reference\OCCT_3rdparty`、`reference\libccd\bin` 加入 PATH。
   6. 自動換行只處理本次新增或改寫的方法，不要對整個檔案套用（STEP-3 曾誤改，STEP-4 已還原）。
   7. worktree 的 `FCLTool.dll`、`PostTool.dll`、`Custom/` 已就緒。這台電腦的 `python` 是 Windows Store 空殼；Git Bash 的 `sed -i`、heredoc、perl 改檔可能改成 LF，改完執行 `unix2dos`（`.cs` 加 `-m` 保留 BOM）；perl 處理中文時不要加 `-CSD`。
   8. 本議題先行，AUTO-22189 之後再 rebase 到本議題的成果上（DEC-14 修訂）；TEST-20 為人工測試，專案檔由人自備（TODO-5）。
   9. Release 版 `EditorActionCheck`：`MyCAM\bin\Release` 缺 `FCLTool.dll`、`PostTool.dll`，無法對 Release 版 MyCAM 執行；人於 2026-12-06 接受為環境限制（Release 建置成功，Release 版工具對 Debug 版 MyCAM 在階段 9 的 133 個案例全部通過）。AI 不建置 `FCLTool`。
   10. 常駐指引第 1.3.3 項的措辭（「每完成一段處理，簡述做了什麼」被誤讀為停點），以及 `CLAUDE.local.md`「長時間施工（試行）」是否提升為 repo 規範，都屬協作規範調整，已移出本議題，由人另行處理。STEP-11 起依該試行做法施工：每個 STEP 交給子 agent，主 session 驗證後 commit。

## 待討論

無。DEC-58、DEC-59 已決定，處理見交接第 2.1 項。

## DoD

照抄 `workflow/review.md` 第 1 節的檢查清單。

### 1 門檻

1. [ ] 符合怎樣算測過：以 diff 查出的必跑檢查（含建置）與 `Plan.md` 的每個 TEST 都通過。

### 2 追溯

1. [x] 每個 REQ、SPEC 都有對應的實作（STEP）與測試（TEST）。
2. [x] 所有 production code 都記錄在 `Plan.md` 的 STEP，且內容相符。
3. [x] 所有測試程式都記錄在 `Plan.md` 的 TEST，且內容相符。
4. [x] 以上可追溯到 `Spec.md`，`Spec.md` 可追溯到 `Goal.md`；沒有範圍外的修改。
5. [x] 指引、工具、第三方依賴的異動同樣可追溯。
6. [x] 常駐重點對象清單的項目都能追溯到 DEC 與文件。
7. [x] 修改都已 commit，STEP、REV 可對應到 commit。

### 3 功能正確性

1. [ ] 依測試條件的六類檢查。

### 4 規範

1. [x] 以 diff 查規範表，修改的檔案符合查出的規範。

### 5 設計品質

1. [x] 沒有不必要的重複；架構、效率、可維護性合理。

### 6 文件

1. [x] 工具有 `README.md` 說明使用方式，且內容正確。
2. [x] 相容性異動都有說明且完整。
3. [x] 後續處理分類明確，沒有本議題範圍內應處理的項目。
4. [x] 需要人工接手的待辦都有明確交代。
5. [x] 沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。
6. [x] 修改的指引在議題文件寫明異動與理由，並符合常駐文件通則；新增的常駐內容符合常駐門檻。
7. [x] Release note 草稿已寫好。

### final review

1. [ ] 委託或人工 review 把第 1～6 段再確認一次。
2. [ ] 第 6 段第 4 項交代的人工待辦都已完成。
3. [ ] Review 的每項發現都已處置完成。

## Release Note

1. 修改 功能的結束方式：有對話框的功能只以關閉視窗或「完成」結束，畫面上按 Esc 只結束沒有對話框的功能；功能執行中再按同一功能按鈕不再結束功能，改為把對話框帶到前景。
2. 修改 功能切換：功能執行中按其他功能按鈕時，選取符合該功能的條件才先結束目前功能再進入，不符合時（如單選功能選了多條路徑）只提示，目前功能繼續；按刪除路徑、方向、工藝圖層、加工/不加工等立即執行的按鈕（含 Delete 鍵）一律先結束目前功能再執行；主視窗在功能執行中不再停用功能列與模式選單。
3. 修改 引線、過切、空移、位置補償、尺寸補償、標準圖元、進入/退出等無明確結束點的功能：參數修改立即生效，關閉或切換到其他功能都保留最後的設定；對話框移除「確認」「取消」，改為「完成」。
4. 修改 軸向轉換以任何方式結束都套用轉換結果；工件對齊的「確認」改為「套用」，套用後可繼續對齊；三點校正新增「完成」按鈕寫入校正結果，直接關閉視窗不寫入。
5. 修改 路徑選取：功能執行中可在路徑樹與畫面上改選路徑，功能改以新選取為對象；沒有選取路徑也可進入路徑功能，選取後開始編輯；功能不支援的路徑在功能執行中無法選取。微連的長度欄是新增微連用的參數，改選路徑後沿用上次的值。
6. 修改 功能按鈕的使能：選中的路徑含功能不支援的類型時按鈕停用，例如非封閉路徑不能用起點、引線、過切、標準圖元、飛行切割、孔姿態，飛切不能用起點、引線、過切、標準圖元、方向；修正原本選中非封閉路徑時標準圖元、飛行切割、孔姿態按鈕仍可按，以及選中飛切時引線按鈕仍可按的問題；單選功能選了多條路徑時按鈕可按，按下時提示且不進入。
7. 修改 多選編輯：選中路徑的參數不一致時對話框顯示預設值，第一次修改後才套用到所有選中路徑；尺寸補償與位置補償以各路徑原本的值加上增量寫入。
8. 修改 路徑清單改變後的選取：刪除路徑只把被刪除的路徑移出選取，不另選其他路徑；建立飛切、解除飛切、分割路徑時，原本選中的路徑由取代它的新路徑接續選取（建立飛切選群組；解除飛切時多選功能選全部成員、單選功能選第一條；分割選含原起點的一段）；排序後選取不變。
9. 新增 路徑排序：手動排序與自動排序合併為一個功能，可上移、下移、置頂與以旗標連續插入（在對話框按 Enter 插入，下拉選單與數值框中的 Enter 除外）；自動排序的最短路徑以旗標路徑為起點，圓筒直排、橫排依軸向與分組頻寬排序，不使用旗標；套用後可繼續手動調整。
10. 新增 尺寸補償支援非封閉路徑，端點沿切線的法向偏移，不延伸、不補角。
11. 刪除 沒有入口的校正參考點功能；語系檔刪除校正參考點與舊手動排序、自動排序的檔案及不再使用的提示字串，選面、選線、選路徑的語系檔改名（檔名中的 Action 改為 Component），用舊檔名的客製語系檔不再生效，需改為新檔名；完整清單見 [Spec.md](Spec.md#3-相容性異動)。
12. 新增 功能操作的自動測試工具與開發規範。
13. 修改 存檔時在檔案對話框按取消後，零件與路徑仍可直接選取，不必先執行其他功能。
14. 修改 建立與解除飛切後仍自動優化旋轉軸，但不再顯示優化完成的提示。
15. 修改 標準圖元按「自動識別」後不結束功能，可繼續編輯識別結果。
16. 修改 G 碼選在「控制點」位置但尚未點選點位時，可改選其他位置（原本整個對話框停用到點選為止）。
17. 新增 轉出 NC 顯示進度條：確認存檔後顯示產生 NC 檔案、傳輸 NC 檔案與指定加工檔的階段，期間主視窗停用，避免重複轉出或在等待控制器時修改資料。
18. 修改 起點、分割路徑、R 角、微連、飛邊姿態、G 碼、輪廓編輯顯示路徑點時，在畫面上點到空白處或零件不再取消選取，路徑點維持顯示，避免點歪就得重選路徑；要取消選取改在路徑樹取消。
19. 修改 功能結束、優化軸向與設定加工/不加工後，路徑樹與畫面保留原本的選取。
