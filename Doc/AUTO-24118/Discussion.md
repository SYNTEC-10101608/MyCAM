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