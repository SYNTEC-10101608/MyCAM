# 議題規格

本文件供規格審查：只讀本文件即可掌握完成後的樣子；與需求的對照見第 4 節。

本議題整體屬於常駐重點對象清單第 3 類（實作架構異動：Editor、Action、Dialog 基底與 `DataManager` 路徑清單事件的公開介面、權責與資料流都會改變），第 2 節所有 SPEC 均**需人工確認**；個別項目另有理由時再標記。

## 1. 操作規格

### 1.1 Action 的結束方式

| 情境 | 有 dialog 的 Action | 沒有 dialog 的 Action |
| --- | --- | --- |
| 自主中斷 | 關閉 dialog（標題列 X 或 dialog 內的「關閉」） | 在畫布按 Esc |
| 有明確結束點的流程走完 | 自動結束並關閉 dialog | 自動結束 |
| 再按同一入口 | dialog 帶到前景，不結束 | 無動作 |
| 按其他 Action 入口（插斷） | 選取通過該入口的驗證時，目前 Action 結束並關閉 dialog，再進入新 Action | 選取通過該入口的驗證時，目前 Action 結束，再進入新 Action |
| 按 one shot 入口（方向、姿態反向、刪除路徑等） | 目前 Action 結束，再執行 one shot | 同左 |

1. 有 dialog 的 Action 在畫布按 Esc 不結束 Action；三點校正點選中的 Esc 只取消點選這個子步驟。三點轉換在點完三點、出現 dialog 之前沒有 dialog，Esc 結束 Action。
2. 入口驗證（第 1.5 節）不通過時，例如單選功能選了多條，只提示，目前 Action 不結束；one shot 入口先結束目前 Action 再驗證，驗證不通過時提示且不執行。
3. 插斷規則沒有例外：任何 Action 執行中按工藝圖層、加工/不加工，都先結束該 Action 再套用到選中路徑（沿用現況；DEC-14 修訂）。
4. 主視窗在任何 Action 執行中都不禁用功能列與模式選單。

### 1.2 中斷時的資料結果

| 類別 | 功能 | 被中斷或關閉時 |
| --- | --- | --- |
| 有明確結束點 | 模型縫補、特徵點、兩點連線、夾具設計、三點轉換、新增路徑、三點校正 | 不更新資料（流程走完才生效） |
| 無明確結束點 | 建特徵點、軸向轉換、工件對齊、分割路徑、標準圖元、路徑排序、飛行切割、起點、孔姿態、飛邊姿態、空移、進入/退出、引線、過切、微連、R 角、G 碼、尺寸補償、位置補償、輪廓編輯、量測 | 保留最後狀態（每次編輯即生效） |

1. 無明確結束點的 dialog 移除「確認」與「取消」按鈕，改為「完成」按鈕，行為與關閉視窗相同（結束 Action、保留最後狀態）（DEC-35）；需要使用者觸發的計算（例如起點自動模式的「套用」、工件對齊的「套用」、標準圖元的「自動識別」，分割路徑的「分割」見第 5 項）保留為一般編輯操作，按下即生效且不結束 Action。
2. 軸向轉換：位移、旋轉以畫面快取即時預覽；Action 以任何方式結束（關閉、插斷）時，把累積的轉換寫入資料。「重設」把累積的轉換歸零。
3. 工件對齊：按「套用」即依選定的約束轉換資料，Action 不結束，可繼續選特徵與套用。
4. 飛邊姿態結束或換路徑時，沒有任何控制點的路徑恢復進入前的孔姿態資料：這是兩種姿態互斥的資料規則，不是取消還原，保留（DEC-10，整合見 TODO-2）。
5. 分割路徑：點選路徑點只增減切點（封閉路徑至少兩個，非封閉路徑至少一個且不可選端點），按「分割」才以分段取代原路徑；分割後選取改為含原起點的一段，仍持續編輯；沒有按「分割」就結束時不分割（沿用現況，DEC-1 修訂）。
6. 有明確結束點的 Action 依階段區分資料與外部效果（流程沿用現況）：
   1. 三點轉換：點選三點時只在畫布標示點位；點完三點出現 dialog 後，按「完成」才轉換零件，關閉或插斷不轉換。
   2. 夾具設計：「下一步」快取選面結果，屬加速重進的內部資料（DEC-52）；「生成」即把夾具加入工件並記錄參數；之後的 DXF「儲存」或「略過」是另一階段，只決定是否輸出 DXF 後結束，此階段關閉或插斷不撤回已生成的夾具。
   3. 三點校正：「計算」可能已把結果送到控制器並標記專案已傳送；「完成」才儲存本次校正的草稿（沿用現況的儲存判斷與詢問）；關閉或插斷不儲存、不詢問，也不撤回已送到控制器的資料（DEC-52）。

### 1.3 選取

1. 路徑在 tree 與畫布的選取，任何 Action 執行中都可操作（第 1.5 節的封鎖除外）；只有在 part 上選特徵或操作操縱器的 Action 禁用 tree：特徵點、兩點連線、建特徵點、三點轉換、工件對齊、量測、新增路徑、夾具設計、三點校正、軸向轉換（DEC-5、DEC-32、DEC-42）。
2. 選取改變時，以選中路徑為對象的 Action 改以新選取為對象，dialog 重新顯示代表值（第 1.4 節）；重新顯示只改畫面，不改變任何路徑的資料，使用者修改參數後才寫入（DEC-40）。
3. 選取變成空集合時（在畫布點空白處或在 tree 取消選取；路徑點 Action 在畫布點空白處不清空，見第 6 項），所有以選中路徑為對象的 Action 一律同一套規則（DEC-22）：
   1. Action 不結束，dialog 的參數停用並提示「請選擇路徑」；路徑點 Action 收起路徑點，不再編輯原路徑。
   2. 不保留原對象、不切換為其他類型（例如 G 碼不退回「路徑頭」、孔姿態不另等待挑選）。
   3. 重新選取後，以新選取為對象恢復編輯，dialog 依第 1.4 節顯示代表值。
   4. 微連的長度欄是新增微連用的工具參數，選取變空與換路徑時都不重設：點既有微連時帶出該微連的長度，點尚無微連的點時以欄位的值新增（分支起點在同一路徑內即如此）。這與第 2 項的不保留原對象不衝突，因為長度不是任何對象的資料（DEC-57：長度欄定位為工具參數，跨路徑沿用）。
4. 編輯路徑點的 Action，正在編輯點位的路徑在畫布上不可被再次點選（以免點不到路徑點），但仍維持選中狀態，tree 上也維持選中。
5. Action 不主動新增、修改、刪除選中路徑；只有清單異動時由 Editor 依下列規則調整選取（DEC-18）：
   1. 刪除：被刪除的路徑移出選取。
   2. 取代（原路徑被移除，並由新路徑承接其加工內容）：原路徑在選取中時，由取代者接續選取；取代者多於選取模式允許的數量時，依取代關係中的接續順序只選第一條（未另指定時同清單順序，DEC-43）。
      1. 飛行切割：成員被群組取代，選取改為該群組。
      2. 分割路徑：原路徑被分段取代，選取改為含原起點的那一段，可繼續分割。
      3. 解除飛切：群組被成員取代，多選功能改選全部成員，單選功能只選最前一條（DEC-43）。
   3. 單純新增（如新增路徑）：不自動選取新路徑。
   4. 重排（如路徑排序）：選取不變。
   5. 整份替換（讀專案檔）：清空選取。
   6. 一次操作中先後的新增與刪除合併為一次淨變化：在同一範圍內解除再建立飛切（現況沒有此操作，DEC-49）時選舊群組者改選新群組；建立失敗回滾的淨變化為空，選取不變（DEC-43）。
6. 路徑點 Action（起點、分割路徑、R 角、微連、飛邊姿態、G 碼、輪廓編輯）展開路徑點時，在畫布點到空白處或零件不改變選取，路徑點維持展開，因為點路徑點時點歪幾乎都是手滑，誤清空就得重選路徑；點到其他路徑照常換路徑，要清空改在 tree 取消選取。路徑點沒有展開時（如起點自動、G 碼不在「控制點」位置、選了多條）依第 3 項（DEC-58：修訂 DEC-22 的無例外）。
7. Action 結束後，選中的路徑在 tree 與畫布上仍顯示為選中，包括 Action 結束時軸向優化重畫、Action 執行中改過畫布選取顯示（飛邊姿態隱藏再顯示選中路徑、路徑點的點選）的情況（DEC-59）。

### 1.4 多選參數

多選時參數寫入所有選中路徑的方式分四類（DEC-36）；新增或修改支援多選的功能時，先歸入其中一類，無法歸類時提出討論，不另創寫法。

| 類別 | 功能 | dialog 顯示 | 寫入方式 |
| --- | --- | --- | --- |
| 整組覆寫 | 引線、過切、空移、標準圖元（手動指定） | 各路徑一致時顯示該值，不一致時顯示該欄位的預設值（無預設值者為 0），此值只是代表 | 第一次修改任一參數時，以 dialog 上的整組參數寫入所有選中路徑，之後每次修改都即時寫入（DEC-30） |
| 增量 | 尺寸補償、位置補償 | 增量欄位一律從 0 開始 | 每條路徑以「基準值 + 增量」寫入（選「歸零」時基準為 0）；基準是進入 Action 或選取改變時各路徑當下的值，之後每次修改都以同一基準重新計算 |
| 逐欄位 | 孔姿態 | 沿用現況 | 修改哪個欄位就只把該欄位寫入所有選中路徑，其他欄位不動（沿用現況，參數間的耦合未盤點，本議題不改，DEC-36） |
| 操作型 | 飛行切割、起點（自動模式）、G 碼（非控制點）、標準圖元（自動辨識） | 依各功能 | 按下操作即對每條選中路徑各自計算並寫入，不以參數覆寫 |

### 1.5 功能的對象條件

選取模式：單＝只可選一條；多＝可選一條或多條；無＝不依選中路徑。進入後不合理的路徑在 tree 與畫布上都無法選取，退出後還原。入口依選取狀態分三種表現（DEC-21、DEC-31）：

1. **選中路徑含不合理對象**：入口按鈕停用。
2. **沒有選取**：入口可按且直接進入 Action，dialog 的參數停用並提示「請選擇路徑」，與 Action 中選取變空的規則相同（第 1.3 節第 3 項）；選取路徑後開始編輯。初始狀態沒有選取時，入口列因此不會整排停用。one shot 入口沒有 dialog，沒有選取時提示「請先選擇路徑」且不執行。
3. **單選功能選了多條**：入口可按，按下時提示「只能選擇一個路徑進行編輯」且不進入 Action。

| 功能 | 選取模式 | 不合理對象 |
| --- | --- | --- |
| 刪除路徑、工藝圖層、加工/不加工 | 多 | 無 |
| 方向 | 多 | 標準圖元、飛切 |
| 姿態反向 | 多 | 標準圖元 |
| 起點 | 自動模式多、手動模式單 | 非封閉、飛切 |
| 引線、過切 | 多 | 非封閉、飛切（引出線另對標準圖元停用） |
| 標準圖元 | 多 | 非封閉、飛切 |
| 飛行切割 | 多 | 非封閉、標準圖元 |
| 孔姿態 | 多 | 非封閉、標準圖元 |
| 飛邊姿態 | 單 | 標準圖元、飛切、已設孔姿態的路徑 |
| 微連、R 角、輪廓編輯、分割路徑 | 單 | 標準圖元、飛切 |
| G 碼 | 控制點模式單、非控制點模式多 | 標準圖元、飛切 |
| 空移、位置補償、尺寸補償 | 多 | 無（尺寸補償支援非封閉，DEC-13） |
| 進入/退出、優化軸向、轉出 NC | 無 | — |
| 路徑排序 | 進入不需選取，進入後單選（第 1.6 節） | 無 |

1. 兩種模式的 Action（起點、G 碼）：單選模式下可切到多選模式；多選模式下，選中超過一條路徑時切換到單選模式的選項停用，直到使用者把選取調整為一條。G 碼在「控制點」位置已選路徑但尚未點選點位時，位置選項可用、點位的參數停用；選取變空再選回時維持原位置。
2. **規則特例：飛邊姿態與孔姿態互斥**。兩者寫入同一條路徑的姿態資料，實際上互斥但尚未整合到同一個 Action，因此：
   1. 飛邊姿態把「已設孔姿態的路徑」列為不合理對象。
   2. 飛邊姿態結束或換路徑時，沒有任何控制點的路徑恢復進入前的孔姿態資料（第 1.2 節第 4 項）。
   3. 孔姿態的寫入讓路徑成為或不再是孔姿態時（如在對話框切換一般/特殊模式），通知 Editor 刷新入口，飛邊姿態的入口隨之啟停，不必改變選取；只改角度等不改變這一點的寫入不通知，避免 Editor 的重繪與孔姿態的模擬先後重畫造成閃動。
   4. 這三條只適用於這兩種姿態，同樣寫入 Action 架構規範（SPEC-36）；整合後移除（TODO-2）。

### 1.6 路徑排序

現況是兩個 Action：手動排序（`ManualOrderAction` + `OrderDialog`，「依次排序」與「路徑置換」兩種模式）與自動排序（`AutoSortPathAction` + `AutoSortPathDlg`，按「確定」排完即結束）。本議題合併為一個「路徑排序」Action，不以 AUTO-22189 分支為前提（DEC-14 修訂）；手動排序的操作規格沿用現況，多選移動、置底等新操作留給 AUTO-22189（DEC-33）。

1. **分類**：無明確結束點；每次排序操作立即改變路徑順序，關閉或被插斷都保留最後的順序。
2. **選取**：進入不需選取；進入後選取限制為單選（手動排序只針對一條路徑），多選時依 REQ-5 不改變選取，相關按鈕停用並提示「只能選擇一個路徑」。排序只改變順序、不改變選取（第 1.3 節第 5 項「重排」）；現況手動排序後重選被移動的路徑、自動排序後改選第一條路徑，兩者都移除。
3. **dialog 組成**：一個 dialog 分「手動」與「自動」兩區，同時可用，不再有模式切換。
4. **手動排序**（操作對象為選中的單一路徑，沿用現況）：
   1. **上移、下移**：選中路徑在順序中前移或後移一位；已在最前或最後時無動作。
   2. **置頂**：選中路徑移到最前。
   3. **旗標插入**（原「依次排序」）：旗標標示一條路徑，在 tree 以旗標圖示顯示，進入 Action 時在第一條路徑；在 tree 或畫布雙擊路徑即把旗標移到該路徑；在 tree、畫布或 dialog 上按 Enter（dialog 的下拉選單與數值框保留自己的 Enter，不觸發插入），把選中路徑移到旗標路徑之後，旗標隨之移到被插入的路徑，方便連續插入；自動排序重排後，旗標仍標在同一條路徑上。沒有插入按鈕。現況「路徑置換」模式下旗標不顯示、雙擊與 Enter 無作用；合併後旗標一直有效。
   4. 沒有選取時，上移、下移、置頂停用並提示「請選擇路徑」，Enter 無作用並提示。
5. **自動排序**（操作對象為全部路徑）：
   1. **方法**：最短路徑、圓筒直排、圓筒橫排；圓筒類可設軸向（X/Y/Z）、旋轉與擠出方向的遞增/遞減、分組頻寬（擠出 mm、旋轉 deg），預設值沿用現況。
   2. **最短路徑的起點**：以旗標路徑為起點，不需選取（DEC-34）。旗標不是目前選中的路徑時，起點仍是旗標路徑。現況以選中路徑為起點、沒有選取時要求選取。
   3. **套用**：按「套用」立即依設定重排全部路徑，Action 不結束，可再手動微調（現況按「確定」後結束）。路徑少於 2 條時「套用」停用。
6. **顯示**：排序中暫停刀向、空移、工藝、方向與標記的顯示，只顯示路徑與順序號，結束後恢復（沿用現況）。
7. **軸向優化**：結束時若順序有改變，執行一次 IK 連續性優化（現況手動排序結束時與自動排序每次排完都執行）。
8. **工藝圖層、加工/不加工**：不放進排序 dialog；排序中按主視窗的這兩個入口，與其他 Action 執行中相同，先結束排序再執行（沿用現況，第 1.1 節）。

### 1.7 轉出 NC

按「轉出NC」先結束目前 Action，再開存檔對話框；確認存檔後比照匯入類功能顯示進度條，直到轉出結束（DEC-55）。

1. **進度條**：標題「轉出NC」，主題為 NC 檔名；依序顯示「產生NC檔案」「傳輸NC檔案」「指定加工檔」三個階段，沒有設定控制器時只有「產生NC檔案」，傳輸失敗或控制器未連線時不顯示「指定加工檔」。產生 NC 沒有內部進度，只顯示階段；同步的產生與傳輸期間進度視窗不重繪，與匯入相同。
2. **主視窗停用**：進度條期間主視窗停用，不能再按「轉出NC」或修改資料；結束後（含失敗與例外）關閉進度條並恢復主視窗。這是轉出期間的整體停用，與第 1.1 節第 4 項（Action 執行中不禁用功能列）無關。
3. **結果訊息**：沿用現況的訊息與訊息框，在進度條關閉後顯示。
4. 存檔對話框按取消時不顯示進度條。

## 2. 實作規格

### 2.1 架構總覽

```text
Action（使用者功能，實作 IEditorAction）
EditActionBase(EditorContext)                 生命週期、防重入、Activate
├─ PathTargetActionBase                       以選中路徑為對象
│  └─ PointEditActionBase                     單一路徑＋路徑點
├─ FeaturePickActionBase                      在 part 上選特徵或操縱器，佔用畫布
└─ （直接繼承）                               基底不追蹤選取：模型縫補、進入/退出、路徑排序、檔案 Action

選取元件（不實作 IEditorAction，由 Editor 或宿主 Action 啟停）
SelectionComponentBase
├─ SelectObjectComponent → SelectPathComponent、SelectPartComponent
├─ IndexSelectComponentBase → IndexSelectComponent、CAMIndexSelectComponent
└─ SelectFaceComponent、SelectWireComponent

共用部件（組合）
ViewerInputHook          把畫布滑鼠、鍵盤與 tree 鍵盤事件轉送給 IViewerInputReceiver，負責掛接與解除
ActionDialogBase         dialog 行為基底，疊在 FormBase → DialogBase 之上
```

1. **主軸依操作對象繼承，dialog 與輸入以組合處理**：有沒有 dialog、要不要收畫布輸入會跨主軸出現，因此不放進繼承鏈；有無明確結束點由 Action 自己決定何時寫入資料，不進基底。直接繼承 `EditActionBase` 只表示基底不隨選取改變對象，不表示不讀選取：模型縫補在 `Start` 取一次選中零件的快照作為對象，路徑排序的手動區每次操作讀當下的選取。`SPEC-1`
2. **架構認知的重大異動：選取從「執行中的 Action」變成「基底元件」**。現況選路徑、選零件是 Editor 閒置時執行的預設 Action，選路徑點、選面、選線也以 Action 的形式被宿主啟停；重整後它們都是不實作 `IEditorAction` 的選取元件，只由 Editor 或宿主 Action 啟停，「Action」一詞只指使用者看得到的功能。Editor 閒置時沒有目前 Action，畫布與 tree 的選取由 Editor 持有的選取元件提供（SPEC-16、SPEC-21，DEC-26、DEC-28）。`SPEC-38`
3. **架構認知的重大異動：資料只回報事實，反應由 Editor 決定**。現況路徑清單異動的通知散在各處：`DataManager` 有的發、有的不發，呼叫端以安靜版參數告訴資料層「不要驚動畫面」，飛行切割從外部代發事件，IK 優化也由資料層要求。重整後 `DataManager` 是路徑清單異動唯一的通知來源，以單一事件回報新增、移除、取代、重排與整份替換，不再知道誰在聽、聽了要做什麼；同步 tree 與畫面、調整選取、IK 優化都由 Editor 依事件決定，Action 不代發、不壓制事件（SPEC-23、SPEC-42～SPEC-44，DEC-43）。`SPEC-45`
4. **Editor 型別一律 internal**：`MyCAM.Editor` 與其子命名空間（`MyCAM/Editor/**`，以及宣告在 `MyCAM.Editor.Dialog` 的 `MyCAM/CNC/ConnectDlg`）的型別一律 `internal`，屬實作統一：MyCAM 是可執行檔，沒有外部使用者，測試工具經 `InternalsVisibleTo` 存取；XmlSerializer、反射載入、資料繫結、UICheck 與語系檔都不依賴這些型別公開（DEC-54）。外層 `internal` 的巢狀型別依有效可見性視為不公開，不另改。`SPEC-46`

### 2.2 Action 基底

1. **`IEditorAction`**：`ActionType`、`Start`、`End`、`Activate`（再按同一入口時呼叫）、`UsesPathSelection`（為假時 Editor 停止共用選取並禁用 tree），以及 `StartAction`、`EndAction` 回呼。`SPEC-2`
2. **`EditActionBase`**：建構子只收 `EditorContext`，刪除只收 `DataManager` 的舊建構子，Editor 對所有 Action 走同一流程，沒有舊流程的分支（DEC-53）；`End` 只執行一次（統一防重入）；持有至多一個 `ActionDialogBase`，`Activate` 預設把它帶到前景，`End` 時以 `CloseByAction()` 關閉。`End` 的清理（`OnEnd`）失敗時仍嘗試關閉 dialog，關閉也失敗時仍發出結束通知（dialog 可能未關閉）；多個步驟失敗時往外拋最後一個例外，先前的例外不保留。`SPEC-3`
3. **`EditorContext`**：打包 `DataManager`、`Viewer`、`TreeView`、`ViewManager`、dialog owner（`IWin32Window`）與 Editor 的共用選取元件；所有 Action 建構子統一為 `( EditorContext context, <該 Action 專屬參數> )`，Action 不再引用 `MyApp.MainForm`（DEC-25，取代 DEC-19）；讀檔、存檔、DXF 匯入、環形件的檔案 Action 也是，檔案對話框、DXF 參數 dialog 與載入進度條的 owner 取自 `EditorContext`（DEC-53）。`SPEC-4`
4. **`PathTargetActionBase`**：
   1. 以 `CAMActionRule` 取得自己的選取模式與 `IsSupported`，`Start` 時向共用選取套用限制（`SelectionConstraint`），`End` 時還原。
   2. 對象一律取自目前選取，建構子不再帶路徑；訂閱選取改變後只呼叫兩個掛點：選取為空時 `OnTargetsCleared()`，否則 `OnTargetsChanged( IReadOnlyList<string> )`（DEC-22）。
   3. 提供單選/多選切換 `TrySwitchToSingle()`、`SwitchToMulti()`，前者在選取超過一條時回傳失敗（REQ-5）。
   4. 提供 `PathDataChanged( IReadOnlyList<string> )` 事件，Editor 啟動 Action 時統一訂閱並重繪；取代各 Action 自宣告的 `PropertyChanged`。不另記多選代表值的「尚未修改」狀態，因為每次參數事件都直接寫入整組值，沒有 Action 需要這個判斷（DEC-51）。
   `SPEC-5`
5. **`PointEditActionBase`**：在對象為單一路徑時建立路徑點選取元件、對象改變時重建、清空或結束時銷毀，並讓正在編輯的路徑在畫布上點不到；可由子類在執行中開啟或關閉路徑點模式（起點、G 碼）。子類只實作 `OnPointSelected( int index, TopoDS_Shape selectedVertex )`（多帶點到的頂點供高亮）。分工：
   1. `PathTargetActionBase` 每次取得對象後、呼叫 `OnTargetsChanged` 或 `OnTargetsCleared` 之前，呼叫給中間基底用的 `OnTargetsTaken`；`PointEditActionBase` 在此重建路徑點選取元件。
   2. `CreatePointSelection` 決定路徑點選取元件：預設為 CAD 點，輪廓編輯、分割路徑覆寫為 CAM 點（主路徑上的點）。
   3. 正在編輯的路徑以 `PathTargetActionBase.SetUnpickablePaths( 路徑, 是否為路徑點 )` 重套選取限制：該路徑在畫布點不到，點選只命中路徑點或沒有命中任何路徑時不改變共用選取（SPEC-22，DEC-58）。
   4. 輪廓編輯在第一次取得對象前會清除座標圖示，`CoordIconRenderer.Remove` 因此在尚未顯示時可安全呼叫。
   `SPEC-6`
6. **`FeaturePickActionBase`**：`UsesPathSelection` 為假；以 `ViewerInputHook` 收畫布輸入；沒有 dialog 時在畫布按 Esc 結束；tree 的禁用與還原由 Editor 依 `UsesPathSelection` 處理，Action 不自己設定 `TreeView.Enabled`。`SPEC-7`
7. **歸屬**：

   | 基底 | Action |
   | --- | --- |
   | `PathTargetActionBase` | 引線、過切、空移、尺寸補償、位置補償、標準圖元、飛行切割、孔姿態 |
   | `PointEditActionBase` | 微連、R 角、輪廓編輯、飛邊姿態、分割路徑、起點、G 碼 |
   | `FeaturePickActionBase` | 特徵點、兩點連線、建特徵點、三點轉換、軸向轉換、工件對齊、量測、新增路徑、夾具設計、三點校正 |
   | `EditActionBase` | 模型縫補、進入/退出、路徑排序、讀檔、存檔、DXF 匯入、環形件 |

   `SPEC-8`

### 2.3 Editor 流程

1. **進入 Action 的單一流程**：`EditorBase.StartEditAction( action )`：目前為同類 Action 時呼叫 `Activate()` 並返回；否則結束目前的非預設 Action，依 `UsesPathSelection` 啟停共用選取與禁用 tree，再啟動新 Action。各入口不再呼叫 `EndActionIfNotDefault`、不再以 `IsSameAction` 結束 Action；`m_IsNextAction` 收進 `EditorBase` 內部（DEC-16）。`SPEC-9`
2. **one shot 入口**：`EditorBase.RunOneShot( Action )` 先結束目前 Action 再執行，沒有例外。`SPEC-10`
3. **移除禁用主視窗**：刪除 `CAMEditor.RaiseWithDlgActionStatusChange`、`StartupForm.OnCAMDlgActionStatusChange` 與 `OnCAMActionStatusChange` 中對它的呼叫。`SPEC-11`

### 2.4 Dialog 基底與交握

1. **事件交握**：dialog → Action 只發事件，事件參數用各 dialog 自己的型別（如 `ParamChanged( LeadParam )`、`ModeChanged`、`ApplyRequested`、`CompleteRequested`、`CloseRequested`）；Action → dialog 只呼叫方法（設定參數、停用編輯並提示、`CloseByAction()`）。dialog 不改資料、不自己關閉、不知道結束點（DEC-23）。dialog 不向 Action 查詢：原本的查詢回呼（`OverCutDlg.CheckValueGeomRestriction`、`PathCompensateDlg.IsGeomConstraintExceedsLimit`）改為 Action 收到參數事件後驗證，拒絕時呼叫 dialog 的方法退回上一次被接受的值；新增路徑回傳錯誤字串的回呼改為事件，錯誤由 Action 呼叫 dialog 的 `ShowError` 顯示。`SPEC-12`
2. **`ActionDialogBase`**：取代 `EditDialogBase<T>`，繼承 `FormBase`；使用者關閉（標題列 X 或「關閉」按鈕）時取消關閉並發出 `CloseRequested`，`CloseByAction()` 關閉時不發事件；提供 `SetEditEnabled( bool, string hint )` 統一「停用編輯並提示」。刪除 `EditDialogBase<T>` 與其 `Preview`、`Confirm`、`Cancel`、`Reset`、`m_ConfirmCheck`。`SPEC-13`
3. **置中顯示**：保留 `DialogBase` 首次載入置中與 `FormBase.Show` 每次顯示置中（DEC-24）；新增路徑、三點校正的 dialog 由直接繼承 `DialogBase` 改為繼承 `ActionDialogBase`，軸向轉換、路徑排序的 dialog 由 `FormBase` 改為 `ActionDialogBase`。`SPEC-14`
4. **按鈕**：無明確結束點的 dialog 刪除「確認」「取消」，新增「完成」，按下發出 `CloseRequested`，與關閉視窗相同（DEC-35）；有明確結束點的 dialog 以「完成」發出 `CompleteRequested`（DEC-9），新增路徑、夾具設計以原有的功能按鈕（「生成路徑」「生成」與「儲存」「略過」）作為完成點；三點校正新增「完成」，沿用現況的儲存判斷與詢問後結束，標題列關閉與插斷都不寫入、不詢問（DEC-52）。「完成」為共用按鈕文字：`CommonButtonText` 新增此值，字串放 `CommonUI` 語系檔，按鈕種類為 `Primary`（DEC-41）。**需人工確認**：UI 操作規格變更；`CommonUI` 共用列舉新增值（重點對象清單第 3 類）。`SPEC-15`
5. **程式回填**（DEC-40）：
   1. **回填範圍**：`ActionDialogBase` 提供回填範圍（如 `using( BeginFill() )`），範圍內 dialog 的所有控制項事件處理都不發出往 Action 的事件，數值框不例外；範圍可巢狀，最外層結束才恢復。
   2. **控制項的靜默設定照用**：範圍內數值框一律以 `SilentSetValue` 設定，因為數值框的事件在防抖延遲後才發出，只靠範圍擋不住；其他控制項沒有靜默設定，由範圍保護。本議題不改 `CommonUI` 控制項。
   3. **時機只有三種**：dialog 只在下列時機回填可編輯控制項，皆由 Action 呼叫 dialog 的方法並經過回填範圍：
      1. 初始化：Action 進入、選取改變（含選取變空時填代表值並停用編輯）。
      2. dialog 編輯的連動：使用者修改參數後，Action 計算的連動值（如飛邊姿態改主從軸後回填 A、B）。
      3. 畫布操作的結果：使用者在畫布上操作後，Action 計算的結果（如軸向轉換拖曳操縱器、三點校正點選、微連點選路徑點）。
   4. **範圍外**：只顯示結果、不發出參數事件的欄位（量測結果、分割段數、狀態文字、補償總量）不受此規則限制。
   5. **取代自訂旗標**：各 dialog 自訂的回填旗標（`LockMSAxisDlg`、`AxisTransformDlg`、`FlyCutDlg`、`ContourEditDlg`、`ExtendedGCodeDlg`、`StartPointDlg`）改用回填範圍（DEC-50）。
   `SPEC-40`

### 2.5 選取元件與輸入

1. **選取元件與 Action 分開**：`SelectObjectAction`、`SelectPathAction`、`SelectPartAction`、`IndexSelectActionBase` 與其子類、`SelectFaceAction`、`SelectWireAction` 改名為 `…Component`，不實作 `IEditorAction`、不使用 `EditActionType`；由 Editor（共用選取）或宿主 Action（路徑點、選面、選線）呼叫 `Start`/`End`（DEC-26）。`SPEC-16`
2. **共用的啟停與輸入掛接**：`KeyMouseActionBase` 拆成 `ViewerInputHook`（掛接與解除畫布滑鼠、鍵盤及 tree 鍵盤事件）與 `IViewerInputReceiver`（接收轉送的事件）；`SelectionComponentBase`、`FeaturePickActionBase` 與路徑排序實作 `IViewerInputReceiver` 並各持有一個 hook，開始與結束時掛接與解除，現有各類別的事件掛接重複碼全部移除。tree 的選取改變、雙擊等專用事件不經 hook，由需要的元件或 Action 直接訂閱（共用選取的 `SelectionChanged`、路徑排序的 `NodeDoubleClicked`）。`SPEC-17`

### 2.6 入口條件

1. **對象條件單一來源**：新增 `CAMActionRule`，以 `EditActionType` 為鍵定義選取模式與 `IsSupported( pathID )`，內容即第 1.5 節的表；`PathTargetActionBase` 的選取限制、入口使能、入口驗證都由它推得，各 Action 的 `CreateLockList` 刪除。`SPEC-18`
2. **入口使能**：Editor 在選取改變、Action 開始/結束、路徑資料改變時，依 `IsSupported` 計算各入口（只看是否都合理，不看數量），以 `EntryEnableChanged( IReadOnlyDictionary<EditActionType, bool> )` 通知主視窗；取代 `EditableInfo`、`PathPropertyChanged`、`PathShapeTypeChanged`，並修正 `OnPathSelectionChange` 遇非封閉即 `break` 的錯誤。入口方法驗證數量：沒有選取時直接進入並由 `PathTargetActionBase` 以空選取處理（DEC-31）；單選功能選了多條時提示並不進入（DEC-21）。`SPEC-19`
3. **CAD 入口**：模型縫補需選中零件，其餘 CAD Action 以「有零件」為條件，同樣以 `EntryEnableChanged` 通知。`SPEC-20`

### 2.7 選取控制層

1. **共用選取由 Editor 擁有**：`EditorBase` 以 `m_SelectionComponent`（CAD 為 `SelectPartComponent`，CAM 與模擬為 `SelectPathComponent`）取代 `m_DefaultAction`；`m_CurrentAction` 只放使用者功能 Action，閒置時為 `null`。選取元件的啟停只由 Editor 依下列規則決定，維持「沒有 Action 執行時畫布與 tree 都可選取」的規格（DEC-28）：
   1. `EditStart` 啟動、`EditEnd` 停止。
   2. 閒置時運作；`UsesPathSelection` 為真的 Action 執行期間持續運作；為假的 Action 執行期間停止，結束後恢復。
   3. 選取元件的鍵盤操作（Delete 刪除路徑、Ctrl+A、Ctrl+R；零件選取另有空白鍵切換顯示，路徑選取沒有，DEC-48）在運作期間都有效；Delete 屬 one shot 入口，依 `RunOneShot` 先結束目前 Action（SPEC-10）。
   `EditActionType.SelectObject` 隨之刪除。`SPEC-21`
2. **選取限制**：`SelectPathComponent.ApplyConstraint( SelectionConstraint )` 回傳 `IDisposable`，限制含 `IsSelectable`、單選旗標、畫布不可點的路徑與宿主 Action 自己點選的圖形（`isHostShape`，如路徑點）；帶有宿主圖形時，畫布點選只命中宿主圖形，或沒有命中任何路徑（空白處、零件），都不改變共用選取，宿主圖形沒有展開時沒有這項例外（DEC-58）；`Dispose` 完整還原，同時只允許一個限制，兩者都不改變選中路徑。取代 `AddLockedPaths`、`ExcludeFromSelection`、`RestoreFromExclusion`、`EnterSingleSelectMode`、`ExitSingleSelectMode`。`SPEC-22`
3. **清單異動時的選取**：Editor 依 `PathListChanged`（SPEC-42）的移除、取代與整份替換，按第 1.3 節第 5 項調整選取：選中的路徑被取代時由取代者接續，只有此時才依選取模式限制數量，單選時依取代關係中的接續順序取第一條；刪除與重排不因選取模式截斷選取，例如多選進入路徑排序後重排，選取不變（DEC-18、DEC-43）。Editor 以 `SelectObjectComponent.SetSelectedIDs` 設定調整後的選取。tree 與畫布路徑清單只在真正改變清單時重建（清單異動、整份替換、`EditStart`），重建後以 `SetSelectedIDs` 重新同步；`ShowAllCAMData` 只重畫，不重建（DEC-59：重畫順便重建 tree 會丟掉選取）。Action 結束時共用選取仍在運作，Editor 以目前選取重新映射一次 tree 與畫布，因為 Action 執行中可能清掉畫布上的選取顯示：飛邊姿態隱藏再顯示選中路徑，重新顯示的路徑不帶選取；路徑點選取元件開始與結束時清除畫布選取；選取內容不變，不發選取改變（DEC-59）。Action 不呼叫 `ClearSelection`、`SelectPathByID`。`SPEC-23`
4. **tree 禁用**：只由 Editor 依 `UsesPathSelection` 設定；刪除 `CAMEditor.OnEditActionStart`/`OnEditActionEnd` 與各 Action 內的 `TreeView.Enabled` 設定（三點校正由點選中暫時禁用改為整個 Action 期間禁用，DEC-32）。`SimuEditor` 維持現狀（DEC-15）。`SPEC-24`

### 2.8 主視窗交握

1. **Editor 對主視窗的事件**：只保留 `ActionStatusChanged( EditActionType, EActionStatus )`、`EntryEnableChanged` 與既有的檔案匯入事件；`RaiseCADActionStatusChange`、`RaiseCAMActionStatusChange` 合併到 `EditorBase`。主視窗以 `EditActionType` 對應按鈕的對照表取代 `switch`，Action 開始/結束不再重排工具列。`SPEC-25`
2. **三點校正**：`StartThreePointCalibration` 不再接收主視窗控制項，刪除點選中禁用工具列的處理。`SPEC-26`
3. **第二層功能條殘留**：刪除 `StartupForm` 的 `m_tsbManualTransPlane_Click` 等 5 個處理函式與 `CADEditor.ApplyManualTransform`。`SPEC-27`
4. **轉出 NC 的進度條**（第 1.7 節，DEC-55）：`CAMEditor.ConvertNCAsync` 在存檔對話框確認後以 `LoadingBarManager`（owner 為主視窗，`disableOwner` 預設為真）顯示進度條，涵蓋 `ExportNC`、FTP 傳輸與 `await CncApi.AssignMainProgramAsync`，在 `finally` 釋放；結果訊息在釋放後顯示，因為訊息框關閉時會重新啟用主視窗。`LoadingWorkflow` 新增 `NCExport`，`LoadingStep` 新增 `GenerateNC`、`TransmitNC`、`AssignMainProgram`，`LoadingBarManager` 新增 `ShowNCExport`。`StartupForm.m_tsbConvertNC_Click` 刪除自己切換按鈕 `Enabled` 的程式，按鈕使能只由入口使能表決定，保留例外處理與 log；`LoadingBarManager` 報告階段時的 `Application.DoEvents` 不會重入，因為主視窗已停用。**需人工確認**：擴大範圍的新使用者行為（重點對象清單第 5 類），人已同意。`SPEC-47`

### 2.9 重複程式整合

行為完全相同的重複碼整合到單一位置（DEC-27）；只整合下表已討論的項目，行為有差異者保留在各 Action，不為整合而改變行為。渲染的暫停與恢復等其他整理另立議題（DEC-29，TODO-4）。

| 重複內容 | 現況 | 整合到 |
| --- | --- | --- |
| dialog 建立、顯示、解除事件、關閉、防重入 | 25 個 Action 各寫一份 | `EditActionBase` + `ActionDialogBase` |
| 換路徑：載入 geom/craft/cache、驗證 | 8 個 Action 的 `TryChangePath`、`SetupPath` | `PathTargetActionBase` |
| 封鎖清單 | 9 個 Action 的 `CreateLockList` | `CAMActionRule` |
| 路徑點選取的建立、重建、銷毀與排除路徑 | 7 個 Action | `PointEditActionBase` |
| `PropertyChanged` 宣告與 Editor 端逐一訂閱 | 6 個 Action、`CAMEditor` 十餘處 | `PathTargetActionBase.PathDataChanged` |
| 取消還原（`m_IsConfirmed` 與備份） | 7 個 Action | 刪除（DEC-9） |
| tree 禁用/解禁成對設定 | 12 個 Action | Editor 依 `UsesPathSelection` |
| 畫布 Esc 結束 | 4 個 Action | `FeaturePickActionBase` |
| 事件掛接與解除 | `KeyMouseActionBase` 與各選取元件 | `ViewerInputHook` |
| 選取同步（tree ↔ 畫布 ↔ 集合） | `SelectObjectAction` 與 `SelectPathAction` 各一份幾乎相同的 `SyncSelectionFromSet`、`SyncSelectionFromTree` | `SelectObjectComponent`，子類只覆寫差異（排除根節點、可選判斷） |
| 「不可選取」提示 | 飛邊姿態、孔姿態各一份 `SelectPathAlert` | `PathTargetActionBase` |
| 入口驗證 | `CAMEditor` 的 `ValidateBeforeActionEdit`、`ValidateBeforeOneShotEdit`，`CADEditor` 的 `ValidateBeforeEdit` | `EditorBase` 依 `CAMActionRule` |

`SPEC-28`

### 2.10 Action 調整

1. **移除 CalibrationREFAction**：刪除 `CalibrationREFAction`、`CalibrationREFDlg`、`CAMEditor.SetCalibrationREF` 與對應語系檔（DEC-4）。`SPEC-29`
2. **路徑排序**：刪除 `ManualOrderAction`、`AutoSortPathAction`、`OrderDialog`、`AutoSortPathDlg` 與其語系檔，新增 `PathOrderAction`（繼承 `EditActionBase`，`UsesPathSelection` 為真）與 `PathOrderDlg`，行為依第 1.6 節；入口合併為一個「路徑排序」按鈕，`EditActionType.ManualOrder`、`AutoSortPath` 合併為 `PathOrder`。排序演算法沿用 `PathSortHelper`。**需人工確認**：UI 操作規格變更（兩個入口合併）（DEC-14 修訂）。`SPEC-30`
3. **無明確結束點的資料生效**：引線、過切、空移、位置補償、尺寸補償、標準圖元、進入/退出在 `ParamChanged` 即寫入資料；多選時依第 1.4 節各類別的寫入方式（DEC-9、DEC-36）。`SPEC-31`
4. **快取預覽的 Action 結束時套用**：軸向轉換維持以 `SetLocalTransformation` 預覽（效能考量），`End` 不論原因都以 `TransformHelper` 把累積轉換寫入資料，累積轉換為單位矩陣時略過；工件對齊的「確認」改為「套用」，套用即寫入且不結束 Action。`SPEC-32`
5. **有明確結束點的 Action**：模型縫補、特徵點、兩點連線、夾具設計、三點轉換、新增路徑、三點校正維持流程走完才寫入；被中斷或關閉時清除預覽、不寫入。建特徵點每點即加入特徵點，屬無明確結束點（DEC-52）。`SPEC-33`
6. **飛邊姿態特例**：保留擋已設孔姿態路徑與結束或換路徑時恢復孔姿態資料；孔姿態的寫入改變路徑是否為孔姿態時，以 `PathDataChanged` 通知 Editor 刷新入口（第 1.5 節第 2 項，DEC-10）。`SPEC-34`

### 2.11 尺寸補償的非封閉支援

1. **演算法**：`ContourOffsetHelper.ApplyOffset` 支援非封閉輪廓：沿法向等距偏移，首尾端點沿端點切線的法向偏移、不延伸、不補角（DEC-20）；法向補償同封閉路徑。`PathCompensationAction` 與入口刪除非封閉檢查（DEC-13）。`SPEC-35`

### 2.12 規範

1. **Action 架構規範**：新增 `.github/coding/editor-action.md`，只寫不易從程式碼看出的原則：基底分類依操作對象與組合部件的分工、**選取是由 Editor 或宿主 Action 啟停的元件而不是 Action（獨立一節說明這項認知異動）**、Action 結束方式與插斷、明確結束點與資料生效、dialog 事件交握、共用選取由 Editor 擁有與 `SelectionConstraint` 的還原責任、入口條件單一來源與入口的兩種表現、可禁用 tree 的條件、空選取與清單異動時的選取規則、多選寫入的四種類別與歸類原則、dialog 程式回填的雙層保護與三種時機（註記日後 undo 可視為以備份參數做一次初始化回填再寫入資料），**資料只回報事實、反應由 Editor 決定（獨立一節說明這項認知異動，含異動範圍與組合操作只發一次淨變化）**，以及**飛邊姿態與孔姿態互斥的特例**（獨立一節標明為特例與其原因）；在規範表加一列 `MyCAM/Editor/**`（DEC-7）。**需人工確認**：新增規範（重點對象清單第 1 類）。`SPEC-36`
2. **UI 風格規範**：`ui-style.md` 第 3 節第 2 項的行為基底由 `FormBase`、`EditDialogBase<T>` 改為 `FormBase`、`ActionDialogBase`；共用按鈕文字清單加入「完成」（DEC-41）。**需人工確認**：異動現有規範（重點對象清單第 1 類）。`SPEC-37`
3. **檢查表**：`coding/testing.md` 第 1 節檢查表新增一列：修改 `MyCAM/Editor/**` 時執行 `Tools\EditorActionCheck`，全部通過（DEC-38）。**需人工確認**：異動現有規範（重點對象清單第 1 類）。`SPEC-41`

### 2.13 測試工具

1. **新增 `EditorActionCheck`**：長期性自動測試工具，在隱藏桌面建立主視窗，以程式放入各類路徑，驅動入口、選取與 dialog，檢查目前 Action、dialog、tree、選取、入口使能與資料；附 `README.md`。需要真實滑鼠或目視的操作不在工具內，以人工測試補足。可行性在施工第一步驗證，不可行時停下回報（DEC-38）。
2. **`ContourCompensationCheck`**：保留；`TestCompensationActionRejectsInvalidBatch` 移到 `EditorActionCheck`，改從 Action 入口驗證缺幾何時整批拒絕並寫 log；新增非封閉尺寸補償的演算法測試（SPEC-35，DEC-13）；`README.md` 同步（DEC-39）。
3. **UICheck**：`CheckStatic.ps1` 的 dialog 基底判定改為 `DialogBase|FormBase|ActionDialogBase`；`LayoutRunner` 的略過清單加入 `ActionDialogBase`（DEC-39）。
4. **存取 MyCAM 內部型別**：`MyCAM` 以 `InternalsVisibleTo` 開放給 `EditorActionCheck` 與 `ContourCompensationCheck`；兩個工具以型別直接存取 `internal` 成員，只有 `private` 成員用反射（DEC-47）。UICheck 只在執行期以型別名稱辨識 dialog，不存取內部成員，不適用。

**需人工確認**：新增測試工具、異動現有測試工具（重點對象清單第 1 類）。`SPEC-39`

### 2.14 路徑清單異動

本節的認知異動見 SPEC-45。

1. **單一事件**：`DataManager.PathListChanged( PathListChange )` 取代 `PathAdded`、`PathRemoved`；`PathListChange` 含 `Added`、`Removed`、`Replacement`（被移除的路徑 → 取代者，一對多，依接續順序，第一條為接續首選，見 SPEC-43 第 2 項）、`IsReordered`、`IsReset`；取代關係的兩端只列在 `Replacement`，不列入 `Added`、`Removed`；`IsReset` 為真時其他成員為空；`HasMembershipChange` 表示有新增、移除或取代，供 Editor 區分成員變化與純重排、整份替換。`DataManager` 每個改變路徑清單的公開方法都經由它通知，沒有安靜版：刪除 `AddPath` 的 `shouldTriggerEvent`、`shouldNotify` 參數，`AddPartAndPathsSilently` 改名為 `AddPartAndPaths` 並照常通知（DEC-43）。`SPEC-42`
2. **異動範圍與組合操作**：
   1. `BeginPathListChange()` 回傳 `IDisposable`，只包住一次操作的程式呼叫（如按一次「建立飛切」、完成一次分割），不跨使用者操作，與 Action 或 dialog 的生命週期無關；範圍內的異動累積，最外層結束時只發一次合併後的淨變化；範圍可巢狀；先新增後移除同一路徑互相抵銷，取代關係串接（甲 → 乙、乙 → 丙合併為甲 → 丙，甲 → 乙、乙 → 甲抵銷），淨變化為空時不發事件；範圍因例外結束時，照常回報已發生的淨變化。範圍外的單一操作自成一個範圍。
   2. 取代關係只由 `DataManager` 的組合操作記錄：`AddFlyCutGroup`（成員 → 群組）、`RemovePath( 群組 )`（群組 → 成員）、新增 `ReplacePath( 原路徑, 分段幾何 )`（原路徑 → 分段；分段在路徑清單中的順序沿用現況，取代關係另由呼叫端指定含原起點的分段為接續第一順位；取代 `SplitPathAction.ReplacePath`）。`Replacement` 的取代者依接續順序排列，與路徑清單順序分開。
   3. 重排只經由 `SetSortedPathIDList` 與新增的 `MovePath( 路徑, 位置 )`；`PathInsert`、`PathRemoveAt` 改為私有。
   4. 呼叫端不得代發事件：刪除 `FlyCutAction` 外部呼叫 `PathAdded` 的寫法；飛切的解除、失敗回滾與多條刪除各包在一個範圍內。
   `SPEC-43`
3. **Editor 的反應**：
   1. `CAMEditor` 在 `EditStart` 訂閱、`EditEnd` 解除；未運作期間的異動（如 CAD 模式下的檔案匯入）由 `EditStart` 的全量同步補上，並把選取中已不存在的路徑剔除。
   2. 依事件同步 tree 與畫面、清除被移除路徑的渲染資料、依 SPEC-23 調整選取；刪除 `SplitCompleted` 回呼與 `CAMEditor.RemovePath` 中自行同步的程式。
   3. 刪除 `DataManager.NeedOptimizedIK`，`CAMEditor` 在事件含新增、移除或取代時靜默執行 IK 連續性優化，與現況各呼叫端的優化時機相同，建立與解除飛切因此不再顯示優化完成的提示；只有重排（路徑排序依第 1.6 節第 7 項在結束時自行優化）或整份替換時不執行；`LockABAction`、`ToolVectorAction` 自己的 `NeedOptimizedIK` 不變（DEC-45）。
   4. 範圍外的檔案 Action（讀專案檔、環形件、DXF 匯入）修改呼叫 `DataManager` 的地方（DEC-44）；建構依 SPEC-4 改用 `EditorContext`，其餘檔案處理流程不變（DEC-53）。
   `SPEC-44`

## 3. 相容性異動

輸入：

1. **專案檔、機構檔、`AppSetting.xml`**：不變。
2. **語系檔**：程式依類別名稱讀 `<名稱>_<語系>.xml`，客製目錄 `Custom\Language` 的同名檔逐鍵覆蓋產品語系檔。下列異動四種語系（繁中、簡中、英、俄）相同：
   1. 刪除的語系檔（6 個）：`ManualOrderAction`、`OrderDialog`、`AutoSortPathAction`、`AutoSortPathDlg`、`CalibrationREFDlg`（DEC-4、SPEC-30）；`EditDialogBase`（類別隨 SPEC-13 刪除，沒有程式讀取）；同名的客製檔不再被讀取。
   2. 新增的語系檔（3 個）：`PathOrderAction`、`PathOrderDlg`（路徑排序，沿用舊排序檔的部分鍵名）、`PathTargetActionBase`（「請選擇路徑」與「選取的路徑不支援此功能」）。
   3. 改名的語系檔（3 個）：`SelectFaceAction`、`SelectWireAction`、`SelectPathAction` 改為 `SelectFaceComponent`、`SelectWireComponent`、`SelectPathComponent`（隨類別改名，SPEC-16，DEC-56）；用舊檔名的客製檔不再被讀取，改顯示產品語系檔的字串；產品不提供轉換，客製者需把檔名改為新名稱。`SelectFaceComponent` 的檔案改名前後都沒有程式讀取。
   4. 刪除或改用共用字串的鍵：`CAMEditor` 的 `OnlyContourPathSupported`、`OnlyClosedPathsSupported` 合併為新鍵 `UnsupportedPath`；`LockABAction`、`ToolVectorAction` 的 `PathCannotSelect` 改用 `PathTargetActionBase` 的同名鍵；`ContourEditAction`、`ExtendedGCodeAction`、`MicroJointAction`、`RCornerAction`、`SplitPathAction` 刪除 `NotContourPath`，`RCornerAction` 另刪除 `StatusSelectPath`；`StartPointAction` 刪除 `CannotGetPathGeomInfo`、`PathNotClosed`（對象條件改由入口與選取限制處理，SPEC-18）；`StartupForm` 的 `m_tsbManualOrder`、`m_tsbAutoOrder` 與其 `_ToolTip` 合併為 `m_tsbPathOrder`、`m_tsbPathOrder_ToolTip`。
   5. 新增的鍵：`CommonUI` 的 `Complete`（共用「完成」，DEC-41）；`ManualTransformDlg` 的 `m_btnApply`（工件對齊「套用」）；`LoadingProgress` 的 `NCExportTitle`、`GenerateNC`、`TransmitNC`、`AssignMainProgram`（轉出 NC 的進度條，SPEC-47）。
   6. 客製檔中被刪除的鍵與刪除的檔案不再使用，不影響執行；新增與改名的鍵沒有客製翻譯時顯示產品語系檔的字串。

輸出：無。

## 4. REQ 對照

| REQ | SPEC |
| --- | --- |
| REQ-1 自主中斷統一 | SPEC-2、SPEC-3、SPEC-7、SPEC-9、SPEC-12、SPEC-13 |
| REQ-2 插斷統一 | SPEC-9、SPEC-10、SPEC-11、SPEC-30 |
| REQ-3 中斷時的資料行為 | SPEC-15、SPEC-31、SPEC-32、SPEC-33、SPEC-34 |
| REQ-4 入口使能與對象封鎖 | SPEC-5、SPEC-18、SPEC-19、SPEC-20、SPEC-22 |
| REQ-5 單選/多選切換 | SPEC-5、SPEC-18、SPEC-22 |
| REQ-6 選取控制層 | SPEC-5、SPEC-6、SPEC-16、SPEC-17、SPEC-21、SPEC-22、SPEC-23、SPEC-24 |
| REQ-7 多選參數代表值 | SPEC-5、SPEC-31 |
| REQ-8 Action 與主視窗解耦合 | SPEC-4、SPEC-11、SPEC-25、SPEC-26、SPEC-27、SPEC-29、SPEC-47 |
| REQ-9 功能操作規格 | SPEC-8、SPEC-18、SPEC-34、SPEC-35 |
| REQ-10 Action 架構規範 | SPEC-36、SPEC-37 |
| REQ-11 基底整合與重複程式整合 | SPEC-1～SPEC-8、SPEC-13、SPEC-16、SPEC-17、SPEC-28、SPEC-38、SPEC-46 |
| REQ-12 Dialog 程式回填 | SPEC-15、SPEC-36、SPEC-40 |
| REQ-13 Action 行為的自動測試 | SPEC-39、SPEC-41 |
| REQ-14 路徑清單異動的通知 | SPEC-23、SPEC-36、SPEC-42、SPEC-43、SPEC-44、SPEC-45 |
