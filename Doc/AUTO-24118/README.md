# AUTO-24118 重構 Editor/Action/Dialog 互動框架

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-24118_f_ActionHandshakeRefactor` |
| 分支起點 | `3af58216`（RLS_0.50.0） |
| 類型 | feature（重構，可接受規格與架構異動） |
| 狀態 | 階段 8 程式實作（規劃審查已通過） |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 操作規格、實作規格（SPEC）、相容性異動 |
| [Plan.md](Plan.md) | 測試（TEST）、實作（STEP）、SPEC 對照 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：階段 8 施工中。規劃審查已通過（2026-12-05），含審查中對已審查規格的修改：DEC-32 補正、DEC-42（三點校正、新增路徑整個 Action 期間禁用 tree）、DEC-43～DEC-46（路徑清單異動改由 `DataManager` 單一事件回報，`Goal.md` REQ-14 與第 1.9 節、`Spec.md` 第 2.14 節與 SPEC-45 認知異動、SPEC-23 改寫）。STEP-1 完成：`Tools/EditorActionCheck` 的三件事都可行，隱藏桌面與可見桌面都通過，TEST-1～TEST-11 維持自動測試。施工中新增 DEC-47（測試工具以 `InternalsVisibleTo` 存取 MyCAM 內部型別，`Spec.md` SPEC-39 第 4 項、`Plan.md` STEP-2 第 5 項）。
2. 下一步：STEP-1～STEP-4 已完成，`EditorActionCheck` 44 個案例全數通過；接續 STEP-5，依 STEP 順序施工。規劃審查通過後已審查的項目照做，重點對象清單的項目文件沒有共識時煞車。待討論第 1 項只影響 TEST-7 的空白鍵檢查與路徑選取的鍵盤處理，其餘 STEP 不受影響。
   1. 過渡期：尚未遷移的 Action（以舊建構子建立，`EditActionBase.IsLegacy`）由 Editor 沿用舊流程：進入前停止共用選取、不設定 tree，由 Action 自己啟停選取；TEST-2、TEST-7 的「選取不變」只檢查已遷移的 Action（舊起點、分割路徑進入時會清空選取）。STEP-11 刪除舊機制時一併移除。
   2. TEST-2 直接呼叫 Editor 的入口方法，不按按鈕。
   3. 尚未遷移的 Action 不能空選取進入，入口以 `ValidateEntry( type, false, … )` 要求選取（RCorner、分割路徑、孔姿態沿用現況允許空選取）；遷移到 `PathTargetActionBase` 時改為 `true`。尺寸補償入口的「只支援封閉路徑」檢查保留到 STEP-7。
   4. 自動換行時只處理本次新增或改寫的方法；不要對整個檔案套用換行（STEP-3 曾誤改，STEP-4 已還原）。
3. 注意：
   1. 本議題整體屬於重點對象清單第 3 類（實作架構異動），`Spec.md` 第 2 節開頭統一聲明需人工確認。
   2. **盤點異動必停（DEC-37）**：後續任何階段（規劃、施工、測試、review）發現 `Goal.md` 的現況盤點或 `Spec.md` 依據的現況有誤、有新的補充，都屬本議題重點：停下受影響的工作，在對話提出並寫入待討論，決定後把最終結果記錄到主文件與 `Discussion.md`。
   3. worktree 的 `FCLTool.dll`、`PostTool.dll`、`Custom/` 已就緒。
   4. 本議題先行，AUTO-22189 之後再 rebase 到本議題的成果上（DEC-14 修訂）；路徑排序規格見 `Spec.md` 第 1.6 節。
   5. 這台電腦的 `python` 是 Windows Store 空殼，不能用來改檔；Git Bash 的 `sed -i` 與 heredoc 會產生 LF，改完 `.md` 後執行 `unix2dos` 轉回 CRLF。
   6. 尚未 push；push 前先問人 remote 與分支。
   7. TEST-20 為人工測試，專案檔由人自備；正式的測試專案檔列 TODO-5。
   8. `EditorActionCheck` 的執行方式（`README.md` 於 STEP-12 補）：先 `Build.bat <組態>`，再以 MSBuild 建置 `Tools\EditorActionCheck\EditorActionCheck.csproj`，執行 `bin\<組態>\EditorActionCheck.exe`（`-Visible` 改在可見桌面）。工具以 `MyCAM\bin\<組態>` 為應用程式目錄載入 MyCAM，並自行把 `reference` 下的 OCCT 與 `libccd\bin`（`FCLTool.dll` 的相依）加入 PATH；輸出中的 `wglMakeCurrent() has failed` 是隱藏桌面無法繪圖的訊息，不影響結果。

## 待討論

1. **路徑選取的空白鍵（DEC-37 盤點補充）**
   1. 問題：`Spec.md` 第 2.7 節第 1 項（SPEC-21）寫共用選取的鍵盤操作含「空白鍵切換顯示」且運作期間都有效。施工時查證現況：只有 CAD 的零件選取有效；CAM 與模擬的路徑選取（原 `SelectPathAction`）覆寫鍵盤處理只處理 Delete，空白鍵沒有作用。TEST-7 的空白鍵檢查因此先拿掉，其餘不受影響。
   2. 建議：沿用現況，修正 `Spec.md` SPEC-21 與 `Plan.md` TEST-7 為「空白鍵切換顯示只在零件選取有效」；路徑能不能隱藏是新功能，不在本議題範圍。
   3. 另一可行選項：讓路徑選取也支援空白鍵切換顯示（`SelectPathComponent` 補上基底的處理）；屬操作規格新增，需另確認隱藏的路徑與渲染器、tree 顏色的互動。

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
