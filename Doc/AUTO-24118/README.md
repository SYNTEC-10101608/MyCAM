# AUTO-24118 重構 Editor/Action/Dialog 互動框架

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 分支起點 | `3af58216`（RLS_0.50.0） |
| 類型 | feature（重構，可接受規格與架構異動） |
| 狀態 | 階段 8 程式實作（STEP-1～STEP-6 完成） |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動 |
| [Plan.md](Plan.md) | 測試（TEST）、實作（STEP）、SPEC 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：階段 8 施工中，STEP-1～STEP-6 已完成（2026-12-05 規劃審查通過）。施工中新增 DEC-47（測試工具以 `InternalsVisibleTo` 存取 MyCAM 內部型別）、DEC-48（路徑選取沿用現況不支援空白鍵切換顯示），已反映到 `Spec.md`、`Plan.md`。`EditorActionCheck` 51 個案例、`ContourCompensationCheck`（25 個案例）、Debug/Release 建置全數通過（UICheck 靜態檢查於 STEP-4 通過，STEP-5、STEP-6 未改畫面）。
2. 下一步：以 issue skill 從 STEP-7（以選中路徑為對象的 Action）接續，依 STEP 順序施工到自我 review；已審查的項目照做，重點對象清單的項目文件沒有共識時煞車。
3. 注意：
   1. 本議題整體屬於重點對象清單第 3 類（實作架構異動），`Spec.md` 第 2 節開頭統一聲明需人工確認。
   2. **盤點異動必停（DEC-37）**：任何階段發現 `Goal.md` 的現況盤點或 `Spec.md` 依據的現況有誤或有新補充，停下受影響的工作，在對話提出並寫入待討論，決定後記錄到主文件與 `Discussion.md`。
   3. 過渡期（STEP-11 刪除舊機制時一併移除）：
      1. 以舊建構子建立的 Action（`EditActionBase.IsLegacy`）由 Editor 沿用舊流程：進入前停止共用選取、不設定 tree，由 Action 自己啟停選取；`CAMEditor.OnEditActionStart/End` 的 tree 禁用只作用於舊 Action。
      2. 舊 Action 入口以 `ValidateEntry( type, false, … )` 要求選取（R 角、分割路徑、孔姿態沿用現況允許空選取）；遷移到 `PathTargetActionBase` 時改為 `true`。尺寸補償入口的「只支援封閉路徑」檢查保留到 STEP-7。
      3. TEST-2、TEST-7 的「選取不變」只檢查已遷移的 Action（舊起點、分割路徑進入時會清空選取）；TEST-1 只檢查已遷移的 Action，`ArchitectureCases` 的 `TRANSITIONAL_SET` 於 STEP-11 清空。
      4. 舊 `SplitPathAction` 以舊排除 API 把正在編輯的路徑移出選取集合，分割後 Editor 沒有可接續的選取；`PathListCases` 的分割案例對舊 Action 只檢查事件內容與第一順位分段，選取接續與繼續分割於 STEP-8 遷移後檢查。
   4. 實作已定、可由人否決的細節：`ActionDialogBase.SetEditEnabled` 與入口的提示都顯示在 log 面板；入口驗證失敗時不再結束目前 Action（Spec「提示並不進入」）；`EditorActionCheck` 以 `MyCAM\bin\<組態>` 為應用程式目錄的 AppDomain 執行、UI 執行緒切到隱藏桌面，案例結束直接結束程序（關閉主視窗會跳存檔詢問）。
      1. STEP-5：`PathListChange` 的 `Added`、`Removed` 不含取代關係的兩端（取代另列於 `Replacement`），另提供 `HasMembershipChange`；`ReplacePath` 多一個參數指定第一順位分段的索引；`SelectObjectComponent` 新增 `SetSelectedIDs` 供 Editor 依清單異動重設選取（tree 重建後也靠它重新同步）；飛切建立後的 IK 優化改由事件觸發，不再顯示「已完成起點旋轉軸自動優化」；自動排序後不再改選第一條路徑（第 1.3 節第 5 項「重排」，原屬 STEP-10 的規格提前生效）；`EditStart` 剔除不存在的選取由既有的清空選取達成。
      2. STEP-6：非封閉輪廓的角點解算在端點側以端點切線作為線段；修剪會吃掉端點時視為尺寸補償失效，沿用現有失效處理退回原輪廓（`TestFailedSizeCompensationFallsBack` 的行為），不回傳 null。`TestInvalidOffsetInputs` 刪除「非封閉輸入應被拒絕」一行（SPEC-35 改變此行為），其餘 22 個原案例不變。
   5. `EditorActionCheck` 的執行方式（`README.md` 於 STEP-12 補）：先 `Build.bat <組態>`，再以 MSBuild 建置 `Tools\EditorActionCheck\EditorActionCheck.csproj`，執行 `bin\<組態>\EditorActionCheck.exe`（`-Visible` 改在可見桌面）。工具自行把 `reference` 下的 OCCT 與 `libccd\bin`（`FCLTool.dll` 的相依）加入 PATH；輸出中的 `wglMakeCurrent() has failed` 不影響結果；stderr 的 `RUN` 行可找出卡住的案例。
   6. 自動換行只處理本次新增或改寫的方法，不要對整個檔案套用（STEP-3 曾誤改，STEP-4 已還原）。
   7. worktree 的 `FCLTool.dll`、`PostTool.dll`、`Custom/` 已就緒。這台電腦的 `python` 是 Windows Store 空殼；Git Bash 的 `sed -i`、heredoc、perl 改檔可能改成 LF，改完執行 `unix2dos`（`.cs` 加 `-m` 保留 BOM）；perl 處理中文時不要加 `-CSD`。
   8. 本議題先行，AUTO-22189 之後再 rebase 到本議題的成果上（DEC-14 修訂）；TEST-20 為人工測試，專案檔由人自備（TODO-5）。
   9. 尚未 push；push 前先問人 remote 與分支。

## 待討論

1. **常駐指引第 1.3.3 項的措辭（規範異動，非本議題範圍）**
   1. 問題：「每完成一段處理，簡述做了什麼」被 AI 誤讀為停點，規劃審查通過後仍在 STEP 之間停下詢問。
   2. 建議：在 `.github/copilot-instructions.md` 第 1.3.3 項補「簡述後直接繼續，不等回覆」；屬重點對象清單第 1 類，另開議題或由人直接修改。
   3. 另一可行選項：不改，依 `workflow/issue.md` 第 2 節第 3 項已足夠。
2. **盤點補充：現況沒有「重建飛切」操作（DEC-37）**
   1. 問題：`Spec.md` 第 1.3 節第 5.6 項與 TEST-6 方法第 4 項寫「重建飛切」；施工 STEP-5 查證，`FlyCutAction` 選中群組時「建立飛切」會因非輪廓路徑拒絕，`AddFlyCutGroup` 只有建立一處呼叫，沒有重建這個操作。
   2. 建議：規則保留（舊群組 → 新群組由 `DataManager` 的取代串接自然得出），TEST-6 的重建改寫為「以異動範圍直接驗證舊群組 → 新群組」，已在 `PathListCases` 以此方式驗證；不新增重建操作。
   3. 另一可行選項：在 `FlyCutAction` 新增「選中群組時重建」的操作，屬操作規格擴大，需另議。

## DoD

照抄 `workflow/review.md` 第 1 節的檢查清單。

### 1 門檻

1. [ ] 符合怎樣算測過：以 diff 查出的必跑檢查（含建置）與 `Plan.md` 的每個 TEST 都通過。

### 2 追溯

1. [ ] 每個 REQ、SPEC 都有對應的實作（STEP）與測試（TEST）。
2. [ ] 所有 production code 都記錄在 `Plan.md` 的 STEP，且內容相符。
3. [ ] 所有測試程式都記錄在 `Plan.md` 的 TEST，且內容相符。
4. [ ] 以上可追溯到 `Spec.md`，`Spec.md` 可追溯到 `Goal.md`；沒有範圍外的修改。
5. [ ] 指引、工具、第三方依賴的異動同樣可追溯。
6. [ ] 常駐重點對象清單的項目都能追溯到 DEC 與文件。
7. [ ] 修改都已 commit，STEP、REV 可對應到 commit。

### 3 功能正確性

1. [ ] 依測試條件的六類檢查。

### 4 規範

1. [ ] 以 diff 查規範表，修改的檔案符合查出的規範。

### 5 設計品質

1. [ ] 沒有不必要的重複；架構、效率、可維護性合理。

### 6 文件

1. [ ] 工具有 `README.md` 說明使用方式，且內容正確。
2. [ ] 相容性異動都有說明且完整。
3. [ ] 後續處理分類明確，沒有本議題範圍內應處理的項目。
4. [ ] 需要人工接手的待辦都有明確交代。
5. [ ] 沒有未決的待討論；DEC 的結論都已反映到主文件；`README.md` 的狀態與交接已更新。
6. [ ] 修改的指引在議題文件寫明異動與理由，並符合常駐文件通則；新增的常駐內容符合常駐門檻。
7. [ ] Release note 草稿已寫好。

### final review

1. [ ] 委託或人工 review 把第 1～6 段再確認一次。
2. [ ] 第 6 段第 4 項交代的人工待辦都已完成。
3. [ ] Review 的每項發現都已處置完成。

## Release Note
