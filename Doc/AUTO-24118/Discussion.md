# 討論決策

| DEC | 結論 |
| --- | --- |
| DEC-1 | （修訂）分割路徑：選中單一非標準圖元路徑，點選切點後按「分割」提交，分割後仍持續編輯，無明確結束點，可換路徑不可多選 |
| DEC-2 | 建特徵點：在 topo edge 上建任意特徵點，有明確結束點，走完流程自動生效並結束 |
| DEC-3 | 檔案類 Action 非本議題範圍 |
| DEC-4 | 移除 `CalibrationREFAction` |
| DEC-5 | 只有畫布操作對象與 tree 不一致的 Action 可禁用 tree，對路徑操作的不禁用 |
| DEC-6 | 單一 MR 完成 |
| DEC-7 | 新增精簡的 Action 架構規範，只留不易從程式碼看出的原則 |
| DEC-8 | 本議題確保應用層擋住；後段演算法規格不同列後續；應用層 bug 照預期規則修正 |
| DEC-9 | 無明確結束點的 Action 移除取消還原，dialog 只留關閉 |
| DEC-10 | 飛邊姿態保留擋特殊姿態路徑，作為規則特例，須在議題文件與規範特別註明；與孔姿態整合列後續 |
| DEC-11 | 方向不支援標準圖元與飛切；補列不支援飛切的功能 |
| DEC-12 | G 碼本議題入口直接擋飛切，細部規格列後續 |
| DEC-13 | 尺寸補償調整為支援非封閉，連同後段演算法一起實作 |
| DEC-14 | （修訂）本議題先行並自訂排序規格，AUTO-22189 之後再 rebase；插斷規則不設排序例外 |
| DEC-15 | 模擬禁用 tree 維持現狀，範圍外 |
| DEC-16 | 再按同一入口不結束：有 dialog 帶到前景，沒有 dialog 無動作 |
| DEC-17 | 標準圖元維持擋飛切 |
| DEC-18 | 清單異動時的選取規則：刪除移出、取代者接續、新增不選、重排不變 |
| DEC-19 | （由 DEC-25 取代）Dialog owner 維持 `MyApp.MainForm`，列後續 |
| DEC-20 | 非封閉尺寸補償端點沿切線法向偏移，不延伸、不補角 |
| DEC-21 | 入口：含不合理對象則停用按鈕；只是數量不符則可按並提示 |
| DEC-22 | Action 中選取變空：統一停用編輯並提示，重新選取後恢復，無例外 |
| DEC-23 | Action 與 dialog 一律以事件交握：dialog 只回報事件，流程由 Action 決定；移除 `EditDialogBase<T>` 的泛型參數模型 |
| DEC-24 | 保留 dialog 置中顯示的行為（`DialogBase` 首次載入置中、`FormBase.Show` 每次顯示置中） |
| DEC-25 | 基底與建構（含 `EditorContext`、dialog owner）在本議題一起重整 |
| DEC-26 | 選取元件與 Action 分開，不實作 `IEditorAction`；共用的啟停與輸入掛接抽成共用部件 |
| DEC-27 | 行為完全相同的重複碼全部整合到單一位置 |
| DEC-28 | 選取元件抽離 Action 後，閒置時的選取由 Editor 直接持有並啟停選取元件維持；屬架構認知重大異動，須在議題文件與規範特別說明 |
| DEC-29 | 渲染暫停/恢復的整理不在本議題，另立重構議題 |
| DEC-30 | 多選時任一參數觸發修改，即以 dialog 上的整組參數寫入所有選中路徑 |
| DEC-31 | 沒有選取也可進入路徑 Action，進入後 dialog 參數停用並要求先選對象 |
| DEC-32 | 三點校正整個 Action 期間禁用 tree |
| DEC-33 | 路徑排序的手動操作沿用現況（單選、無置底、無插入按鈕）；最短路徑必須選起點；新操作留給 AUTO-22189 |
| DEC-34 | 最短路徑以旗標路徑為起點，不需選取 |
| DEC-35 | 無明確結束點的 dialog 提供「完成」按鈕，行為與關閉視窗相同 |
| DEC-36 | 多選寫入分整組覆寫、增量、逐欄位、操作型四類；孔姿態維持逐欄位；後續依此歸類 |
| DEC-37 | 後續階段發現現況盤點有誤或新補充，一律停下提出討論，最終結果記錄於文件 |
| DEC-38 | 新增長期性自動測試工具 `EditorActionCheck` 驗證 Action 行為，檢查表加一列 |
| DEC-39 | `ContourCompensationCheck` 保留，碰到 Action 的案例移到新工具；UICheck 改認 `ActionDialogBase` |
| DEC-40 | dialog 程式回填雙層保護（回填範圍＋控制項靜默設定），回填時機只有三種 |
| DEC-41 | 「完成」按鈕列為共用按鈕文字 |
| DEC-42 | 新增路徑整個 Action 期間禁用 tree |
| DEC-43 | 路徑清單異動由 `DataManager` 以單一事件回報事實（含取代關係、異動範圍合併），反應由 Editor 決定；屬架構認知重大異動 |
| DEC-44 | （由 DEC-53 修訂）檔案 Action 只修改呼叫 `DataManager` 的地方，為 DEC-3 的有限例外 |
| DEC-45 | `DataManager.NeedOptimizedIK` 移除，IK 優化由 Editor 依路徑清單事件決定 |
| DEC-46 | 零件事件的整理列後續處理 |
| DEC-47 | 測試工具以 `InternalsVisibleTo` 直接存取 MyCAM 內部型別，本議題改到的測試工具一起調整 |
| DEC-48 | 路徑選取沿用現況不支援空白鍵切換顯示，只有零件選取支援 |
| DEC-49 | 現況沒有重建飛切操作，選中已是飛切群組時建立飛切維持拒絕；重建的取代規則以異動範圍驗證 |
| DEC-50 | 所有 dialog 的自訂回填旗標都改用回填範圍 |
| DEC-51 | `PathTargetActionBase.IsTargetEdited` 沒有 Action 使用，自我 review 時刪除，SPEC-5 第 4 項不再提供「尚未修改」狀態 |
| DEC-52 | 建特徵點改列無明確結束點；新增路徑、夾具設計以功能按鈕為完成點；三點校正加「完成」，關閉與插斷不寫入 |
| DEC-53 | 讀檔、存檔、DXF 匯入、環形件的檔案 Action 也改以 `EditorContext` 建構，刪除舊建構子與 `IsLegacy`，Editor 對它們走一般流程；檔案處理流程不變 |
| DEC-54 | `MyCAM.Editor` 命名空間下的型別一律 `internal`，屬實作統一，由 TEST-1 檢查 |
| DEC-55 | 轉出 NC 比照匯入類功能顯示進度條，期間主視窗停用，取代按鈕 `Enabled` 防重入，不另設「轉出中」狀態 |
| DEC-56 | 選面、選線、選路徑的語系檔隨類別由 `*Action` 改名為 `*Component`，用舊檔名的客製檔不再生效，產品不提供轉換 |
| DEC-57 | 微連的長度欄是新增微連用的工具參數，選取變空與換路徑都不重設 |
| DEC-58 | 路徑點 Action 在畫布點到空白處或零件不改變選取，清空改由 tree 取消選取（修訂 DEC-22 的無例外） |
| DEC-59 | `ShowAllCAMData` 只重畫，tree 與畫布路徑清單的重建移到清單異動處理 |

## DEC-1 分割路徑的操作規格

盤點表未列分割路徑。人補充：用於將現有路徑分段；操作對象為選中的 path，會新增分段後的 path 到列表並移除原本的 path。**不支援標準圖元；無明確結束點；選中路徑再選中路徑點即生效，生效後仍持續編輯狀態；可以切換選中路徑，不可多選。**

（Review 第 3 回合修訂，REV-18）實作沿用現況：點選路徑點只增減切點，封閉路徑要至少兩個切點，須按「分割」才取代原路徑，與「選中路徑點即生效」不符；即時分割還需另定義封閉路徑與取消切點的操作。**人決定沿用現況：點選路徑點增減切點，按「分割」提交，以分段取代原路徑；分割後選取改為含原起點的一段，仍持續編輯；沒有按「分割」就結束時不分割。**其餘（不支援標準圖元、無明確結束點、可換路徑不可多選）不變。

## DEC-2 建特徵點的操作規格

盤點表未列建特徵點（`WireDiscreteVertexAction`）。**用於在現有的 topo edge 上建立任意特徵點；操作對象為可視的所有 part，會新增 part 到列表；有明確結束點；按流程操作，走完流程自動生效，生效後自動結束。**

## DEC-3 檔案類 Action 的範圍

檔案匯入、存檔、環形件匯入理論上都是 one shot。**非本議題範圍。**

## DEC-4 CalibrationREFAction

`CalibrationREFAction` 沒有任何入口。**可以移除。**

## DEC-5 禁用 tree 的條件

盤點發現 41 處 `TreeView.Enabled` 設定。人的判斷：**禁用 tree 唯一合理的條件是畫布操作對象和 tree 不一致的 Action，主要是在 part 上選特徵點的 Action；對 path 操作的 Action 都不應該禁用 tree。**

## DEC-6 MR 切分

AI 建議分兩個 MR 以降低審查與驗證負擔。**人決定用同一個 MR。**

## DEC-7 指引提升

**寫進團隊規範，但精簡：只留從程式碼不容易看出的架構規範，不記錄本議題的所有規格。**

## DEC-8 入口條件與後段演算法

AI 盤點入口條件分散在主視窗、入口方法、Action 三處；人要求一併看後段演算法是否自己擋。盤點後人決定：**本議題至少確保應用層（入口點、editor Action）擋住；後段演算法擋的規格與應用層不同時，列後續處理；應用層的 bug（如 `OnPathSelectionChange` 的 `break`）照預期規則修正。**

## DEC-9 無明確結束點 Action 的取消還原

引線、過切、空移、位置補償、尺寸補償、標準圖元、進入/退出以確認生效、關閉即還原；飛邊姿態結束時還原備份。**依目標移除取消還原，dialog 只保留關閉；復原需求留待日後的 undo 機制。**

## DEC-10 飛邊姿態與特殊姿態路徑

飛邊姿態目前擋下已設孔姿態（特殊姿態）的路徑；結束或換路徑時，沒有控制點的路徑恢復孔姿態資料（`SetBackupDataBack`）。**保留，但屬規則上的特例：兩種參數實際互斥，只是尚未整合到同一個 Action；這是目前抓到最主要的特例，必須在議題文件與留下來的規範文件中特別註明。整合列後續處理討論。**

## DEC-11 方向與不支援飛切的功能

盤點表的方向規格有誤，**方向不支援標準圖元與飛切。**人補充不支援飛切路徑的功能：**起點、方向（飛切須依特定起點與方向）；飛邊姿態、微連、R 角、輪廓編輯（飛切是多路徑群組，這些只支援單路徑）；引線、過切（飛切不能配這類工藝，本議題一併擋下）。**

## DEC-12 G 碼與飛切

飛切的控制點不能用 G 碼，非控制點可以，規格較複雜。**本議題規格設計為入口直接擋下飛切，細部規格列後續處理。**

## DEC-13 尺寸補償與非封閉路徑

現況三層都擋非封閉，盤點表未寫此限制。**本議題規格調整為支援非封閉。**後段 `ContourOffsetHelper.ApplyOffset` 對非封閉直接回傳失敗，只開放應用層會導致計算一律失敗；**本議題連同後段演算法的非封閉尺寸補償一起實作，並補演算法測試。**

## DEC-14 AUTO-22189 的整合方式

22189 落後 `master` 27 個 commit，與本分支 17 個檔案衝突，且帶有版本號倒退。**22189 先自行 rebase 到 `master` 並修掉版本號，以獨立 MR 合併；本議題之後以它為基礎，把 `PathOrderAction` 套進新框架。排序中工藝圖層、加工/不加工轉交排序 Action 的行為，列為插斷規則的明確例外。**

## DEC-15 模擬時禁用 tree

`SimuEditor` 在模擬結果未計算前與播放中禁用 tree。**模擬不屬於編輯 Action，維持現狀，列範圍外。**

## DEC-16 再按同一入口

**再按同一入口不結束 Action：有 dialog 時把 dialog 帶到前景，沒有 dialog 時無動作。**

## DEC-17 標準圖元與飛切

現況標準圖元按鈕對飛切禁用，但盤點表與 DEC-11 的飛切清單未列。**維持擋飛切：飛切是多路徑群組，無法辨識成單一標準圖元。**

## DEC-18 清單異動時的選取

飛行切割建立群組、分割路徑會以新路徑取代原路徑，而 Action 仍在編輯中。**照 AI 建議，並在文件定下規則：刪除的路徑移出選取；被取代的路徑由取代者接續（群組取代成員；分割以含原起點的段取代原路徑），取代者多於選取模式允許時只選清單最前的一條；單純新增不自動選取；重排不改變選取。**規則見 `Spec.md` 第 1.3 節第 5 項。

## DEC-19 Dialog owner

AI 提議以 `EditorContext` 傳入 dialog owner，讓 Action 不再引用 `MyApp.MainForm`。人判斷：**若本議題調整完後這是 Action 對主視窗唯一剩下的依賴，先列後續處理，本議題維持現況**；後續另有議題會調整 Action 的建構與繼承架構。依 `Spec.md` 第 2 節，三點校正的工具列傳入與禁用主視窗都已移除，owner 確為唯一剩下的依賴。

## DEC-20 非封閉尺寸補償的端點

**照 AI 建議：端點沿端點切線的法向等距偏移，不延伸、不補角。**

## DEC-21 入口不符合條件的表現

AI 提議入口不符合就停用按鈕。人說明原設計的考量：**初始狀態沒有選取時，不希望整排功能入口都鎖住，觀感很差。**決定依原因區分：**選中路徑含不支援的對象時直接停用入口；只是選取數量不符（沒有選、單選功能選了多條）時入口可按，按下時提示目前選取狀態不符且不進入 Action。**

## DEC-22 Action 中選取變成空集合

現況各 Action 反應不一：有的改不了選取、有的忽略空選取繼續編輯原路徑、有的清空對象、G 碼退回「路徑頭」。**照 AI 建議：Action 不結束，dialog 參數停用並提示選擇路徑，路徑點 Action 收起路徑點；重新選取後以新選取恢復編輯。人要求規格必須統一，不分散成各種答案：所有以選中路徑為對象的 Action 套用同一規則，無例外，並由共用基底實作。**

## DEC-23 Action 與 dialog 的交握

`EditDialogBase<T>` 是早期參數編程功能（引線、過切等）的機制：dialog 以 `Preview(T)`、`Confirm(T)`、`Reset(T)` 回傳整組參數，並由 dialog 自己在確認時關閉，生效語意由 dialog 決定；較新的 Action 改用自訂事件，8 個 dialog 的泛型參數只是 `<object>`。**人要求 Action 與 dialog 的交握在本議題一次統一：全部走事件交握，dialog 發生什麼事就回傳事件給 Action，由 Action 自己管理流程、決定後續處理。**統一後泛型參數模型不再需要。

## DEC-24 Dialog 置中顯示

**保留 dialog 彈出時置中的行為。**`CommonUI.Forms.DialogBase` 在首次載入時置中，`FormBase.Show` 每次顯示都重新置中（再次顯示的 dialog 不會再觸發 Load）。

## DEC-25 基底與建構一起重整

AI 盤點現有基底：分類依「怎麼收輸入」（`KeyMouseActionBase`）與「建構時有沒有帶路徑」（`EditCAMActionBase`），與規格的分類軸（操作對象、單選/多選與路徑點、有無 dialog）不一致；路徑對象的 13 個 Action 只有 5 個有共用基底，建構子有 6 種參數組合。**人決定架構就在本議題一起調整，包含建構的優化；DEC-19「dialog owner 維持現況、列後續」改為本議題以 `EditorContext` 處理。**

## DEC-26 選取元件與 Action 分開

選取元件指被其他 Action 內嵌、本身不是使用者功能的選取工具：`SelectPathAction`、`SelectPartAction`、`IndexSelectAction`、`CAMIndexSelectAction`、`SelectFaceAction`、`SelectWireAction`。它們目前也實作 `IEditorAction`，`IndexSelectAction` 的 `ActionType` 借用 `SelectObject`。**人同意分開；共同的 `Start`/`End` 與畫布、tree 事件掛接，從 `KeyMouseActionBase` 抽成 `ViewerInputHook`，由選取元件基底與選特徵類 Action 基底共用。**

## DEC-27 重複程式整合

**人要求順便把行為完全相同但重複的程式碼全部整合到一起。**行為有差異者不為整合而改變行為。整合清單見 `Spec.md` 第 2.9 節。

## DEC-28 閒置時的選取

人提問：選取元件抽離 Action 繼承鏈後，「沒有任何 Action 執行時，畫布仍可選取路徑或零件」的規格如何維持。**由 Editor 直接持有選取元件取代預設 Action：閒置時運作；不佔用畫布的 Action 執行期間持續運作；佔用畫布的 Action 執行期間停止、結束後恢復。**現況的預設 Action 本來就只是選取元件，Editor 閒置時改為「沒有目前 Action」，啟停規則集中在 Editor 一處（`Spec.md` SPEC-21）。**人同意，並要求這項「選取從執行中的 Action 變成基底元件」的架構認知異動，在規範文件與議題文件中特別描述**（`Spec.md` SPEC-38、SPEC-36）。

## DEC-29 渲染整理的範圍

AI 在重複程式清單列入 `CAMEditor` 兩組渲染暫停/恢復序列。**人決定本議題只整合已討論的部分，渲染另立重構議題。**

## DEC-14 修訂：AUTO-22189 與路徑排序

原決策為 22189 先 rebase 合併、本議題以其為基礎，並把排序中工藝圖層、加工/不加工的轉交列為插斷例外。**人改為本議題先行，22189 之後再 rebase 到本議題上；22189 還有規格待討論，本議題忽略該分支。**排序規格改由本議題依現況的手動排序與自動排序合併訂定（`Spec.md` 第 1.6 節）；轉交例外是 22189 的設計，本議題不採用，插斷規則因此沒有例外。

## DEC-30 多選參數的寫入範圍

AI 指出多選時改一個欄位會以整組參數覆蓋所有路徑，未改的欄位也會被代表值蓋掉。人說明：參數之間是否耦合（改一個就得連動其他）要另做盤點，較麻煩。**規格維持：只要觸發修改，就以畫面上取得的整組參數修改所有選中路徑。**

## DEC-31 沒有選取時進入 Action

原規格（DEC-21）沒有選取時入口可按但提示並不進入。人指出 DEC-22 已規定 Action 中選取變空時 dialog 停用，**同一規則可直接沿用到進入前沒有選取：入口可按且直接進入，進入後所有參數編程都封鎖，要求先選中對象。**AI 同意，入口表現因此只剩「含不合理對象則停用」與「單選功能選了多條則提示不進入」；one shot 入口沒有 dialog，沒有選取時仍提示不執行。

## DEC-32 三點校正的 tree

**同意三點校正歸為佔用畫布的 Action，整個 Action 期間禁用 tree**（現況只有點選中禁用）。

規劃審查時發現此結論漏記於 `Spec.md` 第 1.3 節第 1 項與 SPEC-24（仍寫「點選中」），人確認以本決策為準，已補正。

## DEC-33 路徑排序的規格

AI 盤點一版合併規格，其中多選移動、置底、旗標插入按鈕、沒有選取時以第一條為最短路徑起點為 AI 提議。人審查：**上移、下移、置頂維持現況只支援單選，不新增置底，這些新操作在 AUTO-22189 的新規格中會有；旗標只能以雙擊設定、以 Enter 插入，沒有插入按鈕；最短路徑必須由使用者選一條路徑作為起點，沒有選取時要求選取（沿用現況）；自動排序套用後不結束、IK 優化只在結束時且順序有變時執行一次，同意。**現況中任何 Action 執行時按工藝圖層、加工/不加工都會先結束該 Action（`ValidateBeforeOneShotEdit` 先呼叫 `EndActionIfNotDefault`，且這兩組按鈕所在的 `m_tsLayer` 不在禁用主視窗的範圍內），排序沿用此行為。

人於下一輪確認無異議：**合併後旗標一直有效（現況「路徑置換」模式下旗標無作用）；單選功能選了多條時維持提示並不進入（DEC-21）。**

## DEC-34 最短路徑的起點

**旗標合併後一直有效，自動排序的最短路徑直接以旗標路徑為起點，不再要求選取，規格更簡單明白。**旗標不是目前選中的路徑時起點與現況不同，人可以接受。

## DEC-35 完成按鈕

只留關閉視窗不夠直覺。**無明確結束點的 dialog 提供「完成」按鈕，行為與關閉視窗相同。**

## DEC-36 多選寫入的類別

人要求確認現行支援多選的功能是否都走整組覆寫。AI 盤點發現四種寫法：整組覆寫（引線、過切、空移、標準圖元手動指定）、增量（尺寸補償、位置補償）、逐欄位（孔姿態）、操作型（飛行切割、起點自動、G 碼非控制點、標準圖元自動辨識）。孔姿態的參數間是否耦合屬於需要另做盤點的對象，人不敢保證改規格不會出問題。**孔姿態維持現況，多列為一個種類；四種類別記錄在規格文件，後續維護也依此原則歸類。**增量類的基準為進入 Action 或選取改變時各路徑當下的值（取代原本的取消還原備份）。

## DEC-37 盤點異動的處理

人觀察到每一輪盤點都可能發現先前講錯或有新的補充。**後續任何階段（含規劃、施工、測試、review）發現現況盤點有異動，對本議題都屬於重點：停下來提出討論，並把最終結果記錄在文件上。**此要求寫入 `README.md` 交接，確保換 session 後仍會遵守。

## DEC-38 Action 行為的測試方式

測試規劃時 AI 盤點：本議題約 30 個 Action 的結束方式、資料生效、入口使能、選取、tree、多選寫入與回填要驗證，組合上百種，專案沒有 Editor 層的自動測試，人工測試表無法回歸。**照 AI 建議：新增長期性自動測試工具 `Tools/EditorActionCheck`，在隱藏桌面建立主視窗、以程式放入各類路徑並驅動入口、選取與 dialog，檢查 Action、dialog、tree、選取、入口使能與資料；需要真實滑鼠或目視的操作留人工測試表。`coding/testing.md` 檢查表加一列「修改 `MyCAM/Editor/**` 時執行」。**可行性（路徑能否脫離零件建立、隱藏桌面中的選取 API）在施工第一步驗證，不可行時停下回報，改以靜態檢查加人工測試。

## DEC-39 現有測試工具的配合異動

盤點補充（DEC-37）：`ContourCompensationCheck` 的 `TestCompensationActionRejectsInvalidBatch` 以舊建構子反射建立 `PathCompensationAction`；UICheck 的 `CheckStatic.ps1` 以 `DialogBase|FormBase|EditDialogBase<.+>` 判定 dialog，`LayoutRunner` 只略過 `FormBase`。施工後兩者會失敗。人提議若 `ContourCompensationCheck` 與新測試內容一致就整合刪除；查證後 22 個案例中 21 個測補償演算法、序列化相容、標準圖元、`ContourCache` 與 NC 輸出，與 Action 無關。**照 AI 建議：`ContourCompensationCheck` 保留，碰到 Action 的案例移到 `EditorActionCheck`，原工具新增非封閉尺寸補償的演算法測試；UICheck 改認 `ActionDialogBase` 並略過它本身。**

## DEC-40 dialog 程式回填不觸發事件

人提出：dialog 控制項的值分使用者觸發與程式回填，程式回填不應發出參數改變事件。盤點補充（DEC-37）：只有數值框有 `SilentSetValue`；勾選框、下拉、單選鈕沒有共用機制，只有 `LockMSAxisDlg`、`AxisTransformDlg` 自訂旗標；`TraverseDlg`、`StartPointDlg`、`PatternSettingDlg` 等約 15 個 dialog 回填會觸發事件。SPEC-31 改為事件即寫入、多選整組覆寫後，換選取的回填會把代表值寫入所有選中路徑，因此必須處理。

人提議兩種都做。**最終決策：**

1. **雙層保護：`ActionDialogBase` 提供回填範圍，範圍內所有控制項（含數值框，不設特例）的事件都不往 Action 發；控制項已有的靜默設定照用。數值框的事件是防抖延遲發出，範圍結束後才觸發，所以數值框兩層都必須用。本議題只改 dialog，不改 `CommonUI` 控制項；日後新增的控制項需要時自行提供靜默設定。**
2. **回填時機只有三種：初始化（Action 進入、選取改變含變空）、dialog 編輯的連動（如飛邊姿態改主從軸後回填 A、B）、畫布操作的結果（如軸向轉換拖曳操縱器、三點校正點選、微連拖曳）。**人原列前兩種，第三種為 AI 盤點補充。只顯示結果的欄位不在此規則內。
3. 日後的 undo 可視為以備份參數做一次初始化回填再寫入資料，規範只註記不展開。

## DEC-41 「完成」按鈕的共用文字

盤點補充（DEC-37）：`ui-style.md` 規定共用按鈕文字以 `ThemedButton.CommonText` 指定並集中在 `CommonUI` 語系檔，`Spec.md` 原寫成各 dialog 各自新增「完成」字串，與規範衝突。**照 AI 建議：`CommonButtonText` 新增「完成」，按鈕為 `Primary`，`ui-style.md` 的共用文字清單加入「完成」。**不沿用「確定」，因為「確定」常帶有「套用」的意味，與「結束且保留最後狀態」不符。

## DEC-42 新增路徑的 tree

盤點補充（DEC-37）：SPEC-8 把新增路徑歸 `FeaturePickActionBase`（整個 Action 期間禁用 tree），`Spec.md` 第 1.3 節第 1 項卻寫「選面與選線步驟」；現況只在 `SelectFaceAction`、`SelectWireAction` 執行時禁用。**照 AI 建議：比照三點校正（DEC-32），整個 Action 期間禁用 tree；新增路徑的對象是零件，期間選路徑沒有作用。**

## DEC-43 路徑清單異動的通知

盤點補充（DEC-37）：SPEC-23 原以「`DataManager` 的路徑異動事件」帶出取代關係，查證後 `PathRemoved` 從未發出，刪除、分割、飛切解除由呼叫端自行同步，飛行切割從外部代發 `PathAdded`，`AddPath` 的安靜版參數把「不要驚動畫面」的考量放進資料層；新增路徑也會發生在 CAD 的檔案 Action（`Goal.md` 第 1.9 節）。

人說明事件最初放在 `DataManager`，是因為它是唯一真正知道事情發生的人，並問這是否屬於資料管理者的權責。AI 的看法：回報「清單發生了什麼變化」（含取代關係，屬資料語意）是資料擁有者的權責；變化之後畫面怎麼同步、選取怎麼調整、要不要做 IK 優化不是。現況的問題是該報的沒報、不是它的人代報、畫面考量滲進資料層。

**照 AI 建議：`DataManager` 以單一事件 `PathListChanged` 回報新增、移除、取代、重排與整份替換；以異動範圍合併組合操作，只發一次淨變化（取代關係串接、互相抵銷者不發）；取代關係只由 `DataManager` 的組合操作記錄（飛切建立與解除、新增的 `ReplacePath`），重排只經 `SetSortedPathIDList` 與新增的 `MovePath`；移除安靜版參數與呼叫端代發事件；Editor 只在運作期間訂閱，未運作期間的異動由 `EditStart` 全量同步補上。解除飛切時群組由成員取代，多選功能選全部成員、單選功能選最前一條。**人要求此為架構認知的重大異動，須在文件上特別記錄：`Spec.md` 以 SPEC-45 獨立說明，Action 架構規範獨立一節（SPEC-36）。

AI 對照現況補正（明顯錯誤，人確認）：分割的分段在 `BuildSplitGeometry` 依切點排序，封閉路徑含原起點的分段通常在最後；原寫「含原起點的分段排最前」會改變加工順序，改為分段的清單順序沿用現況，`Replacement` 另以接續順序標示含原起點者為第一順位。範圍因例外結束時照常回報已發生的淨變化。

## DEC-44 檔案 Action 的有限例外

`ReadProjectFileAction`、`PlaceRingShapeAction`、`GlassDXFImportAction` 屬範圍外（DEC-3），但使用安靜版參數。**照 AI 建議：只修改這些 Action 呼叫 `DataManager` 的地方，流程不變，作為 DEC-3 的有限例外。**

（由 DEC-53 修訂）「流程不變」改為：這些 Action 與存檔 Action 的建構改用 `EditorContext`，刪除舊建構子與 `IsLegacy`，Editor 對它們走一般流程；其餘檔案處理流程不變。

## DEC-45 IK 優化的觸發

`DataManager.NeedOptimizedIK` 在新增路徑時發出，要不要優化是 Editor 的反應策略，與 DEC-43 同類。**照 AI 建議：刪除 `DataManager.NeedOptimizedIK`，由 `CAMEditor` 在路徑清單事件含新增或取代時執行；`LockABAction`、`ToolVectorAction` 自己的 `NeedOptimizedIK` 不變。**

AI 對照現況補正（明顯錯誤，人確認）：現況刪除路徑、建立與解除飛切、分割、新增都會做 IK 優化；原寫「含新增或取代」漏了刪除，改為含新增、移除或取代時執行，純重排與整份替換不執行，維持現況的優化時機。

## DEC-46 零件事件

`PartChanged`、`PartRemoved`、`FeatureAdded` 可能有同類問題，但本議題未盤點，且與選取無關。**照 AI 建議：列後續處理（TODO-6），日後依 DEC-43 的模式整理。**

## DEC-47 測試工具存取 MyCAM 內部型別

施工 STEP-1 時 AI 提出：Editor、Action、`DataManager` 都是 `internal`，可行性驗證以反射存取；後續案例數量大，且本議題會大量改名與刪除這些成員，反射寫法要執行才發現對不上。人確認 `InternalsVisibleTo` 是 .NET 測試專案存取內部型別的標準做法。**照 AI 建議並擴大：`MyCAM` 以 `InternalsVisibleTo` 開放給 `EditorActionCheck` 與 `ContourCompensationCheck`，本議題改到的這兩個測試工具都改以型別直接存取 `internal` 成員，只有 `private` 成員維持反射；UICheck 不存取內部成員，不適用。**

## DEC-48 路徑選取的空白鍵

施工 STEP-3 時盤點補充（DEC-37）：SPEC-21 寫共用選取的鍵盤操作含空白鍵切換顯示；現況只有 CAD 的零件選取有效，CAM 與模擬的路徑選取（原 `SelectPathAction`）只處理 Delete。**照 AI 建議：沿用現況，修正 SPEC-21 與 TEST-7；路徑能否隱藏是新功能，不在本議題範圍。**

## DEC-49 重建飛切

施工 STEP-5 時盤點補充（DEC-37）：SPEC-23 與 TEST-6 寫「重建飛切」，查證後現況選中的對象已有飛切群組時，「建立飛切」會因非輪廓路徑拒絕，沒有重建操作。**照 AI 建議：維持現況的拒絕，不新增重建操作；舊群組 → 新群組的取代規則由 `DataManager` 的取代串接得出，TEST-6 改以異動範圍直接驗證。**

## DEC-50 自訂回填旗標

施工 STEP-7 時盤點補充（DEC-37）：SPEC-40 第 5 項只列 `LockMSAxisDlg`、`AxisTransformDlg` 的自訂回填旗標，查證後 `FlyCutDlg`、`ContourEditDlg`、`ExtendedGCodeDlg`、`StartPointDlg`、`OrderDialog` 也有。**照 AI 建議：一併改用回填範圍，同一 dialog 不並存兩套擋事件的機制；`OrderDialog` 隨 STEP-11 刪除。**

## DEC-51 尚未修改狀態的去留

施工 STEP-7 時 AI 提出：SPEC-5 第 4 項要求基底提供多選代表值的「尚未修改」狀態，實作為 `IsTargetEdited`；但每次參數事件都直接寫入整組值，STEP-7 的 Action 都不需要這個判斷。**照 AI 建議：保留到 STEP-8 完成（起點、G 碼的模式切換可能用到）；自我 review 時仍沒有 Action 使用，就刪除並修改 SPEC-5 第 4 項。**

自我 review（REV-1）時以 `git grep IsTargetEdited` 確認除了 `PathTargetActionBase` 本身沒有使用者（STEP-8 的起點、G 碼也沒有用到）。**依上述結論刪除 `IsTargetEdited`，SPEC-5 第 4 項改為不提供「尚未修改」狀態。**

## DEC-52 有明確結束點 Action 的盤點補充

施工 STEP-9 時盤點補充（DEC-37）：建特徵點每點一個離散點即加入特徵點、Action 不自動結束；新增路徑、夾具設計以「生成路徑」「生成」等功能按鈕完成流程，三點校正沒有完成按鈕，現況使用者關閉 dialog 即依狀態儲存（不確定時詢問）；夾具設計在「下一步」就快取選面結果到 `DataManager`。**照 AI 建議：建特徵點改列無明確結束點（每點即生效，中斷保留已加入的點）；新增路徑、夾具設計保留功能按鈕作為完成點；夾具設計的選面快取屬於加速重進的內部資料，維持。人另外決定：三點校正加「完成」按鈕，沿用現況關閉時的儲存判斷與詢問，寫入後結束；標題列關閉與插斷都不寫入、不詢問，與其他有明確結束點的 Action 一致。**計算已把結果送到控制器並標記專案已傳送，未按「完成」就關閉時專案不記錄本次計算結果，由使用者以「完成」收尾。

## DEC-53 範圍外檔案 Action 的遷移

自我 review 前 STEP-11 煞車：SPEC-3、SPEC-4 與 TEST-1 要求所有 Action 以 `( EditorContext, … )` 建構，但 DEC-44 規定讀檔、存檔、DXF 匯入、環形件的檔案 Action 流程不變，因此保留了舊建構子 `EditActionBase( DataManager )`、`IsLegacy` 與 Editor 的舊流程（進入前停止共用選取、不設定 tree）。AI 建議維持現狀並在規格註明例外。**人決定一併遷移：4 個檔案 Action 改以 `( EditorContext, … )` 建構，`Viewer`、`ViewManager` 與檔案對話框、DXF 參數 dialog、載入進度條的 owner 取自 `EditorContext`，不引用 `MyApp.MainForm`；刪除舊建構子、`IsLegacy` 與 Editor 依它的舊流程，Editor 對它們走一般流程（`UsesPathSelection` 為真，共用選取持續運作）；讀檔、匯入、存檔本身的流程與 `ActionCompleted` 等事件不變。**理由：當初不動它們，只是因為它們理論上不配合畫布與 tree 元件操作、完全是檔案對話框，不是因為要保留舊流程；遷移後規範與 TEST-1 沒有例外。

行為差異（人已接受）：存檔在檔案對話框按取消時 Action 不結束（既有行為，不改結束邏輯），舊流程下共用選取停用到下一個 Action，一般流程下選取仍可用。本決策修訂 DEC-44 的「流程不變」，並擴大 DEC-3 的有限例外。

## DEC-54 Editor 型別的可見性

Review 第 3 回合 REV-21 指出：本議題把 `AxisTransformDlg` 與排序型別由 `public` 收為 `internal`，規格沒有寫可見性的遷移；同目錄其他 dialog、`ActionDialogBase`、`FormBase` 等仍是 `public`，可見性不一致。AI 盤點 `MyCAM.Editor` 命名空間下的公開型別（`MyCAM/Editor/**` 35 個頂層型別，另有 `MyCAM/CNC/ConnectDlg` 宣告在 `MyCAM.Editor.Dialog`），確認沒有外部組件或需要公開型別的機制使用它們：XmlSerializer 只序列化 `DataManagerDTO`，不含這些型別；沒有 `Type.GetType`、`Activator` 以字串載入它們，也沒有資料繫結或 PropertyGrid；UICheck 以 `Assembly.GetTypes()`（含非公開型別）與非公開建構子反射建立畫面；語系檔依類別名稱讀取，與可見性無關；只有 `EditorActionCheck`、`ContourCompensationCheck` 參考 `MyCAM`，經 `InternalsVisibleTo` 存取。**人決定：`MyCAM.Editor` 命名空間下的型別一律 `internal`，屬實作統一。**理由：MyCAM 是可執行檔，沒有外部使用者，測試工具經 `InternalsVisibleTo` 存取，公開沒有用途。`ConnectDlg` 的檔案在 `MyCAM/CNC`，但命名空間屬 Editor，依命名空間判斷一併改為 `internal`。由 TEST-1 檢查；規範不另寫，因為工具已能檢出。

## DEC-55 轉出 NC 改用進度條

Review 第 3 回合 REV-11 指出：轉出 NC 以按鈕的 `Enabled` 防止重入，但按鈕也由入口使能表（`CAMActionRule` 規則為無選取、永遠可按）寫入，在等待控制器指定主程式期間換選取會重新啟用按鈕，可再轉出一次。Review 建議另立「轉出中」狀態，讓點擊與入口刷新都套用。**人決定：比照匯入類功能，以 `LoadingBarManager` 顯示進度條，存檔對話框確認後顯示，涵蓋產生 NC、傳送到控制器與指定主程式；進度條期間主視窗停用，結束後恢復；不另設「轉出中」狀態，按鈕使能只由入口使能表決定。**理由：進度條同時擋住重入與等待期間的資料修改，與匯入類功能一致；「轉出中」狀態只擋住按鈕，等待期間仍可修改路徑。限制：`NCWriter` 沒有內部進度，只顯示階段；同步的產生與傳送期間進度視窗不重繪，與匯入相同。這是擴大範圍的新使用者行為，人已同意。

實作細節（AI 決定，可否決）：結果訊息在進度條關閉後才顯示，因為警告與錯誤訊息會跳出以主視窗為 owner 的訊息框，關閉訊息框時 Windows 會重新啟用主視窗，與進度條對主視窗的停用與恢復互相干擾；階段以固定百分比顯示（產生 10%、傳送 60%、指定 85%），沒有完成訊息。

## DEC-56 選取語系檔改名的相容性

Review 第 3 回合 REV-15 指出：選面、選線、選路徑的語系檔隨類別改名（DEC-26 把選取元件與 Action 分開，SPEC-16），由 `SelectFaceAction`、`SelectWireAction`、`SelectPathAction` 改為 `SelectFaceComponent`、`SelectWireComponent`、`SelectPathComponent`，客製目錄中用舊檔名的語系檔因此不再生效；DEC-26 只決定類別分開，沒有涵蓋這項相容性異動。**人於 2026-12-06 處置 REV-15 時接受：三組語系檔照新類別名稱改名，用舊檔名的客製檔不再生效，改顯示產品語系檔的字串；產品不提供轉換，客製者自行把檔名改為新名稱，Release Note 與 `Spec.md` 第 3 節寫明。**Review 第 4 回合 REV-41 指出這項決定只記在 REV-15 的處置，本節補記，不是新的決定。

## DEC-57 微連長度欄跨路徑沿用

Review 第 4 回合 REV-33 指出：點選路徑 A 的既有微連後清空選取，停用的長度欄仍顯示 A 的微連長度；改選路徑 B 並點尚無微連的點，會以該值在 B 新增微連，與 DEC-22「選取變空不保留原對象」看似衝突，需決定長度欄是所選微連的資料還是工具參數。**人於 2026-12-06 處置 REV-33 時決定：長度欄是新增微連用的工具參數，選取變空或換路徑都不重設；點既有微連時帶出該微連的長度，點尚無微連的點時以欄位的值新增。理由：長度不是任何對象的資料，因此不受 DEC-22 約束；沿用分支起點在同一路徑內的行為。**Review 第 5 回合 REV-50 指出這項決定只記在 REV-33 的處置，本節補記，不是新的決定。

## DEC-58 路徑點 Action 點歪不清空選取

TEST-21 人工測試發現（2026-12-07）：DEC-22 與 Spec 第 1.3 節第 3 項規定在畫布點空白處即清空選取；在路徑點 Action（起點、分割路徑、R 角、微連、刀向、G 碼、輪廓編輯，皆繼承 `PointEditActionBase`）點路徑點時容易點歪，誤清空後路徑點收起、dialog 停用，須重選路徑。這是規格共識，不是實作偏差。**照 AI 建議：路徑點 Action 執行中，在畫布點到空白處或零件不改變共用選取，路徑點維持展開；點其他路徑照常換路徑；要清空改由 tree 取消選取。其他以選中路徑為對象的 Action 仍依 DEC-22。**理由：點路徑點時點空白處幾乎都是手滑，誤清空的代價高；DEC-22 的其餘規則（清空後停用、重選後恢復）不變。本決策修訂 DEC-22 的「無例外」。另一選項「只加大點選容差」不採用：只能降低誤清空，且影響密集點位的點選精度。

## DEC-59 ShowAllCAMData 只重畫

TEST-21 人工測試發現（2026-12-07）：選一條路徑進入飛邊姿態按「完成」，共用選取仍有該路徑，但 tree 與畫布都沒有選中。原因：`ShowAllCAMData` 自 `678e4d1b`（AUTO-22661 飛切，2026-10-15）起除重畫外也執行 `SyncPaths`、`SyncPathTree`，重建 tree 丟掉選取；本議題只在清單異動（`OnPathListChanged`）重建後以 `SetSelectedIDs` 重新同步，只重畫的呼叫端（飛邊姿態與鎖定 AB 結束的軸向優化、「優化軸向」、排序結束、進入/退出的 `DataChanged`）沒有同步。分支起點每個 Action 結束後選取重新開始，所以看不出問題；本議題讓共用選取跨 Action 保留後才顯現。這是 `Goal.md` 現況盤點漏掉的項目（DEC-37）。**照 AI 建議：`ShowAllCAMData` 恢復為只重畫；`SyncPaths`、`SyncPathTree` 移到清單異動處理與初始化、讀檔等真正改變清單的地方，重建後照 SPEC-23 以 `SetSelectedIDs` 同步選取。**理由：重畫不該順便重建 tree，從根本消除選取遺失，以後新增的重畫呼叫端也不會再漏。另一選項「在 `ShowAllCAMData` 尾端補選取同步」不採用：職責仍混在一起。

## 附錄 A 現況盤點明細

分支起點（`3af58216`）的現況，原為 `Goal.md` 第 1 節，精簡主文件時移到此處；主文件只留痛點摘要。

### A.1 框架現況

1. **Editor**：`EditorBase`（`Editor/IEditor.cs`）持有 `m_DefaultAction`（`SelectObjectAction` 子類）與 `m_CurrentAction`；`StartEditAction` 以 `m_IsNextAction` 旗標結束目前 Action 後啟動下一個，`OnEditActionEnd` 在沒有下一個 Action 時重啟預設 Action。`CADEditor`、`CAMEditor`、`SimuEditor` 繼承此基底。
2. **Action**：`IEditorAction` 只有 `Start`、`End` 與 `StartAction`、`EndAction` 回呼；基底分為 `EditActionBase`、`EditCAMActionBase`（建構時帶入選中路徑）、`KeyMouseActionBase`（訂閱 viewer 與 tree 事件）。
3. **Dialog**：`EditDialogBase<T>` 提供 `Preview`、`Confirm`、`Cancel`、`Reset`；使用者關閉視窗觸發 `Cancel`。部分 dialog 另訂自己的事件（`AxisTransformDlg.FormCancel`、`StartPointDlg.Apply` 等），所有 dialog 以 `MyApp.MainForm` 為 owner 非模態顯示。
4. **選取**：CAD 用 `SelectPartAction`、CAM 與模擬用 `SelectPathAction` 作為預設 Action；編輯路徑點的 Action 把 editor 的 `SelectPathAction` 當作 `m_PathIndexAction` 傳入，自己呼叫其 `Start`/`End`，再自建 `IndexSelectAction` / `CAMIndexSelectAction` 選路徑點。

### A.2 痛點

1. **自主中斷方式不一**：有 dialog 的 Action 以關閉 dialog 結束，但 `AxisTransformAction`、`ThreePtTransformAction`、`MeasureAction`、`CalibrationREFAction`、`CNCThreePointAction`（點選中）同時接受 Esc；`AddPointAction`、`AddLineAction`、`WireDiscreteVertexAction` 沒有 dialog，以 Esc 結束；另外所有入口「再按一次同一按鈕」也會結束 Action（`CAMEditor`、`CADEditor` 的 `IsSameAction` 判斷），三種方式並存。
2. **插斷流程重複且不一致**：多數 CAM 入口在 `StartEditAction` 前先呼叫 `EndActionIfNotDefault`，造成預設 Action 先被重啟再被結束；`ValidateBeforeOneShotEdit` 與 `ValidateBeforeActionEdit` 的結束時機不同（前者驗證前結束、後者只在驗證失敗時結束）。
3. **以禁用主視窗防止插斷**：`CAMEditor.OnEditActionStart` 對 12 種有 dialog 的 Action 發出 `RaiseWithDlgActionStatusChange`，主視窗據此禁用 `m_tsCAMFunction` 與 `m_msMode`；`StartupForm.OnCAMActionStatusChange` 又對另一組 6 種 Action 重複禁用/解禁，兩份清單不一致（例如飛行切割、進入/退出、手動排序只在主視窗清單）。原始理由「插斷時不會關閉 dialog」已不成立：各 Action 的 `End` 都會關閉自己的 dialog。CAD Action 沒有此機制。
4. **中斷時的資料行為與目標相反**：引線、過切、空移、位置補償、尺寸補償、標準圖元、進入/退出以 `m_IsConfirmed` 加備份實作「確認才生效、未確認即還原」。這些在功能盤點中屬於「無明確結束點」，目標是隨改隨生效、中斷保留最後狀態。軸向轉換以 `SetLocalTransformation` 預覽，只有按確認才套用到資料。飛邊姿態在 `End` 與切換路徑時呼叫 `SetBackupDataBack`，只在路徑沒有控制點時恢復孔姿態資料，屬兩種姿態互斥的資料規則，不是取消還原（DEC-10）。
5. **入口條件分散且有缺口**：主視窗按鈕使能（`CAMEditor.OnPathSelectionChange` 算出的 `EditableInfo`）、入口方法檢查（`ValidateBeforeActionEdit` 等）、Action 內的封鎖清單與檢查各自擋，有重複也有缺口，逐功能比對見第 1.4 節。
6. **選取封鎖與 tree 禁用並存**：有路徑點選取的 Action 以 `AddLockedPaths`、`ExcludeFromSelection` 封鎖不合理路徑；只有 dialog 的路徑 Action 因不支援換路徑而整個禁用 tree。禁用 tree 的位置分類見第 1.5 節。
7. **共用 SelectPathAction 的狀態還原不完整**：單選模式、封鎖清單、排除清單、事件訂閱由各 host Action 自行設定與還原；`End` 只清封鎖清單，排除清單沒有統一還原；`EnterSingleSelectMode` 會直接清空選取。
8. **Action 主動改變選取**：自動排序、飛行切割排序完成、手動排序在完成或操作中呼叫 `ClearSelection`、`SelectPathByID`；模擬 editor 也直接指定選取。
9. **單選/多選切換規則不一**：起點的手動/自動切換、G 碼的控制點/非控制點切換各自進出單選模式；沒有「多選時不可切回單選」的一致規則。
10. **多選參數代表值**：多選進入時，dialog 以第一條路徑的參數顯示（`LeadAction` 註記 `TODO: check all CAMData has same lead param`），使用者看到的值不代表其他路徑。
11. **Action 與主視窗的交握**：
    1. `RaiseCADActionStatusChange`、`RaiseCAMActionStatusChange`：主視窗以 `switch` 逐一點亮按鈕並重排工具列。
    2. `PathPropertyChanged`（`EditableInfo`）、`PathShapeTypeChanged`：主視窗依此設定按鈕 `Enabled`。
    3. `StartThreePointCalibration( owner, params Control[] )`：主視窗把 7 個工具列傳給 Action，由 Action 在點選中禁用。
    4. 所有 Action 以 `MyApp.MainForm` 作為 dialog 與檔案對話框的 owner。
12. **第二層功能條殘留**：`StartupForm` 的 `m_tsbManualTransPlane_Click` 等 5 個處理函式已無控制項連接，`CADEditor.ApplyManualTransform` 只被這些函式呼叫；`EUIStatus` 已無第二、三層狀態。
13. **其他**：`CalibrationREFAction` 沒有任何入口；手動排序與自動排序仍是兩個 Action。
14. **程式回填會觸發參數事件**：只有數值框有 `SilentSetValue`；勾選框、下拉、單選鈕沒有共用的靜默機制，只有 `LockMSAxisDlg`、`AxisTransformDlg`、`FlyCutDlg`、`ContourEditDlg`、`ExtendedGCodeDlg`、`StartPointDlg`、`OrderDialog` 自訂旗標（DEC-50 補充）。`TraverseDlg`、`StartPointDlg`、`PatternSettingDlg` 等約 15 個 dialog 以 `.Value =`、`.Checked =`、`.SelectedIndex =` 回填時會發出事件；數值框以 `.Value =` 設定也會在防抖延遲後發出。現況因「確認才生效」而被掩蓋，改為隨改隨生效後會把回填值寫入資料（DEC-40）。
15. **Action 行為沒有自動測試**：Editor 層沒有自動測試，Action 的結束、插斷、入口與選取規則只能人工驗證（DEC-38）。
16. **路徑清單異動的通知不完整**：`DataManager.PathRemoved` 從未發出，刪除、分割、飛切解除由呼叫端自行同步；飛行切割從外部代發 `PathAdded`；`AddPath` 的安靜版參數與 `AddPartAndPathsSilently` 把「不要驚動畫面」的考量放進資料層；`NeedOptimizedIK` 這種反應策略也由 `DataManager` 發出。Editor 因此無法依單一來源調整選取，逐處盤點見第 1.9 節（DEC-43）。

### A.3 功能與 Action 對照

| 功能 | Action | 明確結束點 | 現況差異摘要 |
| --- | --- | --- | --- |
| 模型縫補 | `SewPartAction` | 有 | 無 |
| 特徵點/兩點連線 | `AddPointAction`、`AddLineAction`；包圍盒中心為 one shot | 有 | 無 |
| 建特徵點 | `WireDiscreteVertexAction` | 無（DEC-52） | 無（DEC-2） |
| 夾具設計 | `DesignSupportBracketAction` | 有 | 無 |
| 三點轉換 | `ThreePtTransformAction` | 有 | 同時接受 Esc |
| 軸向轉換/工件對齊 | `AxisTransformAction`、`ManualTransformAction` | 無 | 現為確認/取消 |
| 新增路徑 | `AddPathAction` | 有 | 無 |
| 刪除路徑 | `CAMEditor.RemovePath` | 有（one shot） | 無 |
| 分割路徑 | `SplitPathAction` | 無 | 允許未選取進入（DEC-1） |
| 標準圖元 | `PatternAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 路徑排序 | `ManualOrderAction`、`AutoSortPathAction` | 無 | 兩個 Action；主動改選取（本議題合併為單一 Action，AUTO-22189 之後再 rebase，DEC-14） |
| 飛行切割 | `FlyCutAction` | 無 | 主動改選取 |
| 起點 | `StartPointAction` | 無 | 單/多選切換自訂 |
| 方向、姿態反向、優化軸向、工藝圖層、加工/不加工 | `CAMEditor` one shot | 有 | 無 |
| 孔姿態 | `LockABAction` | 無 | 允許空選取進入 |
| 飛邊姿態 | `ToolVectorAction` | 無 | 禁用主視窗 |
| 空移 | `TraverseAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 進入/退出 | `EntryAndExitAction` | 無 | 取消還原；禁用主視窗 |
| 引線/過切 | `LeadAction`、`OverCutAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 微連、R 角、輪廓編輯 | `MicroJointAction`、`RCornerAction`、`ContourEditAction` | 無 | 禁用主視窗 |
| G 碼 | `ExtendedGCodeAction` | 無 | 單/多選切換自訂；禁用主視窗 |
| 尺寸補償、位置補償 | `PathCompensationAction`、`PathEditAction` | 無 | 取消還原；禁用 tree；禁用主視窗 |
| 碰撞檢查、動畫播放 | `SimuEditor` | 有 | 模擬計算前與播放中禁用 tree，範圍外（DEC-15） |
| 三點校正 | `CNCThreePointAction` | 有 | 由主視窗傳入工具列並禁用 |
| 轉出 NC | `CAMEditor.ConvertNCAsync` | 有（one shot） | 主視窗自行禁用按鈕 |
| 設定偏置、工藝設置 | `CNCUIManager` | 無 | 非 Editor Action，範圍外 |
| 量測 | `MeasureAction` | 無 | 同時接受 Esc |
| 檔案匯入/存檔/環形件 | `ReadProjectFileAction` 等 | one shot | 範圍外（DEC-3） |
| （無入口） | `CalibrationREFAction` | — | 移除（DEC-4） |

### A.4 入口條件盤點

本議題只確保應用層（主視窗入口與 editor Action）擋住；後段演算法擋的規格與應用層不同時列後續處理（DEC-8）。各層代號：主＝主視窗按鈕使能（`EditableInfo`）；入＝`CAMEditor` 入口方法；動＝Action 內的封鎖清單或檢查。

| 功能 | 目標對象條件 | 現況應用層 | 應用層差異 | 後段（僅供參考） |
| --- | --- | --- | --- | --- |
| 起點 | 不支援非封閉、飛切 | 主：非封閉、飛切禁用；動：封鎖非封閉與飛切，`TryChangePath` 再查 | 重複，無缺口 | `StartPointHelper` 跳過特殊點 |
| 方向 | 不支援標準圖元、飛切（DEC-11） | 主：非輪廓、飛切禁用 | 一致 | 各 PathCache 皆支援反向 |
| 引線 | 不支援非封閉、飛切；引出線不支援標準圖元 | 主：非封閉禁用，**飛切可進入**；動：標準圖元關閉引出線 | 缺擋飛切 | `ContourCache` 只在封閉時加引線 |
| 過切 | 不支援非封閉、飛切 | 主：非封閉、飛切禁用 | 一致 | `ContourCache` 只在封閉時加過切 |
| 標準圖元 | 不支援非封閉、飛切（DEC-17） | 主：只在選到飛切時禁用，**非封閉可進入** | 缺擋非封閉 | `PatternRecognizeHelper` 拒絕非封閉 |
| 飛行切割 | 不支援非封閉、標準圖元 | 主：從不禁用；動：封鎖非輪廓、非飛切 | 缺擋非封閉 | — |
| 孔姿態 | 不支援非封閉、標準圖元 | 主：非輪廓禁用；入：允許空選取；動：封鎖非輪廓、非飛切 | 缺擋非封閉；允許空選取 | — |
| 飛邊姿態 | 不支援標準圖元、飛切；特例擋特殊姿態路徑（DEC-10） | 主：多選、非輪廓、飛切、特殊姿態禁用；動：封鎖非輪廓與特殊姿態 | 一致 | — |
| 姿態反向 | 不支援標準圖元 | 主：非輪廓禁用 | 一致 | — |
| 微連、R 角、輪廓編輯 | 不支援標準圖元、飛切；單選 | 主：多選、非輪廓、飛切禁用；入：單選；動：封鎖非輪廓（輪廓編輯入口另查類型） | 重複，無缺口 | — |
| G 碼 | 不支援標準圖元、飛切（入口直接擋，DEC-12）；控制點單選、非控制點多選 | 主：非輪廓、飛切禁用；入：允許多選；動：封鎖非輪廓 | 一致 | — |
| 尺寸補償 | 選中的 Path，支援非封閉（DEC-13） | 主：非封閉禁用；入：再查非封閉；動：計算時再查 | 三層都擋非封閉 | `ContourOffsetHelper` 拒絕非封閉，本議題一併支援（DEC-13） |
| 空移、位置補償 | 選中的 Path | 主：從不禁用 | 一致 | — |
| 分割路徑 | 不支援標準圖元；單選 | 主：無；入：允許未選取；動：封鎖非輪廓 | 允許未選取 | — |

另 `OnPathSelectionChange` 遇到第一條非封閉路徑即 `break`，其後路徑的非輪廓檢查不會執行，依預期規則修正（DEC-8）。

### A.5 禁用 tree 盤點

`TreeView.Enabled` 的 41 處設定分屬 13 個檔案（多為禁用與解禁成對），依「畫布操作對象與 tree 是否一致」分類（DEC-5）：

| 分類 | 位置 | 處置方向 |
| --- | --- | --- |
| 在 part 上選特徵，畫布對象與 tree 不一致 | `AddPointAction`、`AddLineAction`、`WireDiscreteVertexAction`、`ThreePtTransformAction`、`ManualTransformAction`、`MeasureAction`、`SelectFaceAction`、`SelectWireAction`（新增路徑的子步驟）、`CNCThreePointAction`（點選中） | 保留 |
| 操作操縱器，畫布對象與 tree 不一致 | `AxisTransformAction`（隱藏零件與路徑，只顯示操縱器） | 保留 |
| 對路徑操作 | `CAMEditor.OnEditActionStart`：引線、過切、空移、標準圖元、位置補償、尺寸補償 | 移除 |
| 模擬 | `SimuEditor`（16 處）：模擬結果未計算前與播放中禁用 | 維持，範圍外（DEC-15） |
| 移除對象 | `CalibrationREFAction` | 隨 Action 移除 |

### A.6 AUTO-22189 現況

本議題先行，不以 AUTO-22189 為前提；排序規格由本議題訂定（`Spec.md` 第 1.6 節），AUTO-22189 之後再 rebase 到本議題的成果上（DEC-14 修訂）。

1. **分支**：`origin/AUTO-22189_f_PartitionPathSorting`（`aec28e55`），分支點 `7829c338`（2026-11-16），落後 `master` 27 個 commit；與本分支試合併有 17 個檔案衝突（舊排序 dialog 與語系被 AUTO-23254 修改後在 22189 刪除、`EditActionType` 列舉、`StartupForm`、`AssemblyInfo`）。
2. **內容**：以 `PathOrderAction` 與 `PathOrderDlg`（可拖拉的路徑清單 `DraggableGridView`）合併手動與自動排序；新增 `SelectionController` 處理清單的選取模式與鍵盤操作；`SelectPathAction` 新增 `SelectPathsByID` 供清單同步選取。
3. **已符合本議題目標**：關閉 dialog 即結束、不還原；不再禁用主視窗；選取與 tree 雙向同步。
4. **與本議題目標的落差**：
   1. 排序 Action 執行中，工藝圖層、加工/不加工入口轉交 `PathOrderAction.ChangePathProperties`，不插斷；本議題不採用此例外（DEC-14 修訂）。
   2. 排序後與屬性變更後以 `SetSelection` 重設選取（清單重排後的還原，屬清單異動）。
   3. 仍沿用再按入口即結束與 `EndActionIfNotDefault` 的舊入口寫法。
5. **需注意**：`StartupForm.SOFTWARE_Version`、`SOFTWARE_Name` 與 `AssemblyInfo` 的版本被改成舊值（0.47.0），合併時不可帶入。

### A.7 Action 與 Dialog 基底

1. **Action 繼承鏈**：`EditActionBase` 之下分 `KeyMouseActionBase`（收畫布與 tree 事件）、`EditCAMActionBase`（建構時帶路徑清單）與直接繼承三支。
   1. `KeyMouseActionBase` 同時是選取元件（`SelectObjectAction`、`IndexSelectActionBase`、`SelectFaceAction`、`SelectWireAction`）與選特徵類功能 Action 的基底；新增路徑、夾具設計、三點校正也在選特徵，卻直接繼承 `EditActionBase`。
   2. 以選中路徑為對象的 13 個 Action 只有 5 個繼承 `EditCAMActionBase`；其餘各自重寫路徑清單、`PropertyChanged` 與共用選取的啟停。
   3. 編輯路徑點的 7 個 Action 各自實作換路徑、路徑點選取的建立與銷毀、排除路徑。
   4. 選取元件實作 `IEditorAction`：`SelectPathAction`、`SelectPartAction` 作為預設 Action 在閒置時由 Editor 啟動，其餘只被宿主 Action 內嵌；`IndexSelectAction` 的 `ActionType` 借用 `SelectObject`。
2. **分類軸不一致**：現有基底依「怎麼收輸入」與「建構時有沒有帶路徑」分類，規格依操作對象、單選/多選與路徑點、有無 dialog、有無明確結束點分類；有無 dialog 與明確結束點都沒有在基底表達，各 Action 自行處理。
3. **建構子**：參數組合有 6 種以上、順序不一，路徑在建構時固定，與「選取改變就換對象」衝突。
4. **Dialog 基底**：外觀層 `CommonUI.Forms.DialogBase`（外框、字型、色彩、語系、首次載入置中）之上有兩種行為層：
   1. `FormBase`：`Show( owner )` 每次顯示都置中。
   2. `EditDialogBase<T>`：早期參數編程功能的機制，以 `Preview(T)`、`Confirm(T)`、`Reset(T)` 回傳整組參數並在確認時自己關閉；8 個 dialog 的型別參數只是 `<object>`，實際走自訂事件。
   3. 另有新增路徑、三點校正的 dialog 直接繼承 `DialogBase`，沒有關閉語意。
5. **重複程式**：dialog 開關與防重入（25 個 Action）、換路徑（8 個）、封鎖清單（9 個）、路徑點選取（7 個）、取消還原（7 個）、tree 禁用（12 個）等行為相同的程式碼分散各處，整合清單見 `Spec.md` 第 2.9 節。
6. **共用按鈕文字**：`ui-style.md` 規定確定、取消、重設、預覽、關閉以 `ThemedButton.CommonText` 指定、集中在 `CommonUI` 語系檔；`CommonButtonText` 沒有「完成」（DEC-41）。

### A.8 測試工具現況

1. **`ContourCompensationCheck`**：22 個案例中 21 個測補償演算法、序列化相容、標準圖元、`ContourCache` 與 NC 輸出；`TestCompensationActionRejectsInvalidBatch` 以舊建構子 `( DataManager, List<string> )` 反射建立 `PathCompensationAction` 並呼叫 `IsGeomConstraintExceedsLimit`，基底重整後會失敗（DEC-39）。
2. **UICheck**：`CheckStatic.ps1` 以基底名稱 `DialogBase|FormBase|EditDialogBase<.+>` 判定 dialog；`LayoutRunner` 的略過清單只有 `FormBase`；改用 `ActionDialogBase` 後兩者會誤報（DEC-39）。

### A.9 路徑清單異動盤點

`DataManager` 是 `internal`，只在 MyCAM 內使用；事件 `PathAdded`、`PathRemoved`、`NeedOptimizedIK` 由 `CAMEditor` 在建構子訂閱，所以 CAD 模式下新增路徑也會觸發 CAM 的重繪，安靜版參數因此存在（DEC-43）。

| 位置 | 操作 | 現況的通知 |
| --- | --- | --- |
| `AddPathAction`、`SelectWireAction` | 新增 | `AddPath` 發出 `PathAdded` 與 `NeedOptimizedIK` |
| `PlaceRingShapeAction`、`GlassDXFImportAction`（CAD） | 新增（含零件） | 安靜版，不發；CAM 在 `EditStart` 全量同步 |
| `ReadProjectFileAction`（CAD） | 整份替換（`ResetDataManger`） | 不發；靠 `PartChanged` 與切到 CAM 時全量同步 |
| `CAMEditor.RemovePath`（含 Delete 鍵） | 刪除多條 | 呼叫端逐條清渲染、同步 tree |
| `FlyCutAction` 建立 | `AddFlyCutGroup`：成員移出清單、群組插入 | 從外部代發 `PathAdded` |
| `FlyCutAction` 解除、建立失敗回滾 | `RemovePath( 群組 )`：群組移除、成員放回；回滾另以 `SetSortedPathIDList` 還原順序 | 呼叫端自行處理 |
| `SplitPathAction` | 安靜版加入分段、`SetSortedPathIDList`、`RemovePath` 原路徑 | 以 `SplitCompleted` 回呼 `CAMEditor` 收尾 |
| `ManualOrderAction` | `PathRemoveAt` 加 `PathInsert` | 呼叫端刷新 |
| `CAMEditor` 自動排序 | `SetSortedPathIDList` | 呼叫端刷新並清選取 |

`CAMEditor.ShowAllCAMData` 除了重畫，也以 `SyncPaths`、`SyncPathTree` 重建畫布路徑清單與 tree（AUTO-22661 飛切起），重建 tree 會丟掉 tree 上的選取；呼叫端除了清單異動，還有只為重畫而呼叫的軸向優化（「優化軸向」、飛邊姿態與鎖定 AB 結束、排序結束、加工/不加工）與進入/退出的資料改變。飛邊姿態以 `ErasePath` 隱藏正在編輯的路徑、結束時以 `DisplayPath` 重新顯示，重新顯示的路徑在畫布上不帶選取；路徑點選取元件開始與結束時清除畫布選取。分支起點每個 Action 結束後選取重新開始，所以看不出這兩點（DEC-59：本盤點漏列，於 TEST-21 發現）。

零件的事件（`PartChanged`、`PartRemoved`、`FeatureAdded`）未盤點，列後續處理（DEC-46，TODO-6）。

## 附錄 B 施工中已定的實作細節

各 STEP 施工時決定、人已確認的實作細節，原為 `README.md` 交接一節，精簡時移到此處。STEP-15 的細節為 2026-12-07 新增。

共通：`ActionDialogBase.SetEditEnabled` 與入口的提示都顯示在 log 面板；入口驗證失敗時不再結束目前 Action（Spec「提示並不進入」）；`EditorActionCheck` 以 `MyCAM\bin\<組態>` 為應用程式目錄的 AppDomain 執行、UI 執行緒切到隱藏桌面，案例結束直接結束程序（關閉主視窗會跳存檔詢問）。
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
10. STEP-15（DEC-58、DEC-59，2026-12-07，人已於 2026-12-07 確認）：
   1. 點歪不清空只在路徑點展開時生效（限制帶有宿主圖形判斷，`SelectionConstraint.HasHostShape`）：起點自動、G 碼不在「控制點」位置、選了多條時路徑點沒有展開，點空白處照常清空（DEC-58 寫「路徑點 Action 執行中」，此處收窄為展開路徑點時，理由是點歪的情境只在點路徑點時發生）。
   2. 「沒有命中路徑」以點選結果中沒有任何路徑 ID 判斷；CAM 模式下零件本來就不可點選，點零件與點空白處相同。點空白處時不重新映射畫布選取，與點路徑點時相同（被編輯的路徑在畫布上的高亮會被畫布點選清掉，tree 仍選中）；TEST-21 新增列目視確認。
   3. Action 結束時 `EditorBase` 一律重新映射一次共用選取（CAD、CAM、模擬都適用）。實作中發現 DEC-59 的盤點之外還有一處：路徑點選取元件（`IndexSelectComponentBase`）開始與結束時清除畫布選取，所以起點、輪廓編輯、微連、R 角、分割路徑結束後畫布也不顯示選取（自動案例拿掉修正時抓到）；同一個重新映射一併修正，已補進 `Goal.md` 第 1.9 節與 SPEC-23。
   4. DEC-59 的案例放在 TEST-7（tree 與共用選取），不是交接原寫的 TEST-6；DEC-58 的案例改寫 TEST-6 既有的畫布點選案例（原本斷言點空白處清空）。
   5. `editor-action.md` 第 10 節第 1.2 項原寫「不設例外」，改為指向新增的第 3 項；另新增第 4 項（重建只在清單改變時、Action 結束時重新映射）。
