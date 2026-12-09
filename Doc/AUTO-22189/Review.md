# Review

| 回合 | 受審 HEAD | 發現數 | 處置摘要 |
| --- | --- | --- | --- |
| [第 1 回合](#第-1-回合) | `55015574` | 18（必修 8、建議 9、提問 1） | 已修正 16；不修正 2（REV-3 由必修降為建議、REV-11） |
| [第 2 回合](#第-2-回合) | `48098a72` | 9（必修 5、建議 3、提問 1） | 已修正 8；不修正 1（REV-25） |
| [第 3 回合](#第-3-回合) | `522e9dbf` | 7（必修 2、建議 5） | 已修正 7 |
| [第 4 回合](#第-4-回合) | `2a0d588a` | 8（必修 1、建議 6、提問 1） | 已修正 7；提問 1 已回覆（DEC-11） |
| [第 5 回合](#第-5-回合) | `127f669b` | 6（必修 1、建議 3、提問 2） | 已修正 6；之後由施工方自行 review 結束，不再委託 |
| [第 6 回合](#第-6-回合) | `b4a79df2` | 2（建議 2） | 已修正 2 |
| [第 7 回合](#第-7-回合) | `9fb0469e` | 3（建議 3） | 已修正 3 |

## 第 1 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `aa76d4a4`；受審 HEAD `55015574`；無前回合 |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-08 |
| 結果 | 有必修，不能判定通過；本回合僅作靜態審查 |

**門檻（第 1 段）**：36 個變更檔涉及 C#、UI、Editor/Action、四語系及指引。`Plan.md:146` 起記錄 Debug 建置成功、EditorActionCheck 209 案例零失敗、UICheck 靜態與 runtime、四語系及 GuidelineCheck 通過；新增案例有登錄於專案與 `CheckRunner`。本回合**未重跑建置或測試**。Release 建置、Release 版 EditorActionCheck 與 TEST-15 人工驗收尚未執行，門檻未全過；未執行本身不列發現。下列測試發現是比對**實際斷言與應驗結果**，不是質疑施工方記錄的執行次數。

**原分支規格的承接（第 2、3 段）**：以原研發報告文字為主，另比對 `7829c338..aec28e55`（原遠端分支）。兩個排序範例、單一視窗、手動操作、選取同步及屬性編輯均可追溯；不是完整等價，尤其是合法拖曳落點、排序失敗時保留原順序，以及重排後的選取起點。未將圖片、影片或未移植舊程式本身列為缺失。

| 原報告的規格／驗收列（各組由上往下計） | 本分支對應與差異 |
| --- | --- |
| 拖拉 1–9：單列往前／往後、多選依清單順序、Shift 範圍、點放、自己／空白／外部、Esc、跨頁捲動 | REQ-3、Spec 的拖曳範例、TEST-8/11/15。四個指定結果 `312456`、`134256`、`135246`、`156234` 都有對應；「目標列」與「插入位置」混用、空白處命中另見 REV-1、REV-6。藍線用 `ThemeColors.ACCENT`（`#0067AD`），符合原報告的藍色與 SPEC-4 的主題色要求，不需硬編原分支的 `DodgerBlue`。 |
| 拖拉 10–13：置頂、上／下移、邊界使能、不加工路徑拖移 | TEST-8/12 涵蓋前三列；第 13 列「拖移後仍是同一條不加工路徑」缺直接驗收，見 REV-10。原「移至頂端」對應 0.51.0 的「置頂」，操作未減少。 |
| 手動指定 1–8：初始旗標、設定、連續插入、已相鄰、切模式、重排後仍指同一路徑、停用條件 | Spec 的按鈕表、TEST-8/10/12 有對應。DEC-4 明定兩區常駐、保留圖符、刪除旗標文字及切換顯隱；初始由「未設定」改第一條，現行 Spec 明訂且與 0.51.0 相同。連續插入有案例；相鄰插入的旗標推進未直接驗，見 REV-10。 |
| 手動指定 9–10：重按入口、關閉、被其他 Action 插斷 | Spec 的入口與結束規則沿用 AUTO-24118：同入口帶到前景，不再切換關閉；其他入口先結束，保留已寫入順序，結束時移除旗標。與原版不同但有依據。 |
| 自動 1–3、9：分區範例、起點、至少兩條、管軸、不加工路徑 | REQ-1/6、TEST-8/9/14。`P2、P4、P5` 排成 `P5、P2、P4` 後得到 `P1、P5、P2、P4、P3`；依 DEC-2 取清單順序最前的選中路徑，而非最後點選或旗標。未設定管軸回 Z；非空但缺路徑的排序結果另見 REV-2。 |
| 自動 4–8：順／逆時針、由高／低開始、切回保留兩組帶寬並更換標籤及選項 | 與原分支一樣將兩種方向送入對應圓管演算法；0.51.0 改為直排／橫排及兩組輸入框。方向與帶寬的驗收缺口見 REV-8，輸入精度差異見 REV-11。 |
| 共通 1–2、6–7：清單／樹／畫布同步，無路徑，單改加工狀態後結束 | TEST-10/12/13 可追溯：同步以路徑 ID 為準；空清單仍可完成；加工狀態有淨變化才做一次 IK。 |
| 共通 3–5：一／多選改圖層、加工、無選取提示 | 原分支除主視窗外，排序視窗也有圖層 1–10 與加工工具列。本版以圖層下拉（仍為 1–10）及兩顆按鈕取代，清單保留色塊；無選取時對話框停用，主視窗仍走入口驗證。DEC-3 保留的是「在排序中直接改選中路徑」而非原 `SetPathLayer`／`SetProcessPath` 的插斷特例；具體測試缺口見 REV-9。 |
| 十種點選／鍵盤操作、四種拖曳操作及原實作規劃 | `SelectionController`／`DraggableGridView` 的職責依 DEC-5 分到 `SelectionRule`、樹及 `ThemedDataGridView`；選取回寫依 DEC-6，額外停用的鍵依 DEC-8。原 `SelectPathAction`、`CAMEditor`、`StartupForm` 的選取與單入口責任由 0.51.0 架構承接。原四組舊排序語系檔的移除、兩組新檔及 `StartupForm` 單入口鍵在基準已完成；本 diff 更新兩組檔的四語系，不需再次刪檔。修飾鍵、跨頁導覽、重建後定位及客製語系的差異見下表。 |

**新規範與規格／架構（第 2、4–6 段）**：REQ-1～7 均可經 Spec、Plan 對照表找到 STEP、TEST；STEP-1～8 有對應提交。`SelectionRule` 計算選取、兩個控制項套用結果、`PathOrderHelper` 計算順序、Action 寫入 `DataManager`、dialog 發事件並靜默回填、`CAMEditor` 重畫及決定結束時 IK，主要權責與規劃一致。未看到新第三方依賴、演算法替換或專案檔／NC 格式變更。**有對照表不等於行為符合**：以下標出交握邊界、實作規範與尚無驗收的細節。

交接第 4 節中，樹的無選取起點、清單重建後的錨點、不完整結果的處理，不能僅列為可否決細節（REV-2、REV-4、REV-7）。「放開才單選」只用在可拖曳清單的解讀與目的相符，但應在 Spec 明寫適用對象。多選手動按鈕仍停用；helper 內的多選計算沒有開放新的 UI 操作。管軸轉型的回傳型別可追溯到 STEP-4；排序期間暫解渲染暫停及結束後恢復可追溯到 STEP-7。右欄容器與排序中旗標字色是已登錄待討論事項，不重列；DoD、release note 與 final review 均不在本回合宣告完成。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-1 | 3 | 必修 | `MyCAM/Helper/CAM/PathOrderHelper.cs:37`；`CommonUI/Controls/ThemedDataGridView.cs:491` | 在 `1 2 3 4` 選 `2、4` 拖到 **1 的下半部**，清單正確畫線並回傳插入索引 1，helper 卻因索引 1 是已選的 2 而保留原序，不是預期的 `1 2 4 3`。禁止的是游標所在的已選列，不是插入線後方的列；應在命中目標時判斷，修正事件註解，並讓 TEST-11 從這個落點一路驗到最終順序。 | 已修正（`a24d8d81`） |
| REV-2 | 3 | 必修 | `MyCAM/Editor/Action/CAM/PathOrderAction.cs:301`；`Doc/AUTO-22189/README.md:61` | 選取中有路徑缺快取時，圓管 helper 會跳過該 ID；Action 只拒絕空結果，會把其餘結果當整區寫回，不提示且無法保證所有選中路徑連續。原分支會核對數量、重複及 ID 集合，不符就保留**整份**原序；建議在寫入前核對確為本次選取的排列，補「部分有效」案例，不以交接的「那條留在原位」取代規格。 | 已修正（`9c7ea60f`） |
| REV-3 | 3 | 建議（原必修） | `MyCAM/Editor/Action/CAM/PathOrderAction.cs:173` | 讀不到 `CraftData` 時仍建立「圖層 0、不加工」列；之後批次改屬性又靜默跳過該路徑，使用者無法區分資料不存在與真的不加工。原 Action 會指出無法取得哪條路徑的加工資訊並停止；建議保留可辨識的錯誤，避免假值或無提示的部分寫入，並補缺資料案例及四語系訊息。 | 不修正：每條路徑都有加工資料是資料前提，現有 Action 對缺資料處理不一（`LeadAction`、`LockABAction` 直接跳過）；人同意降為建議 |
| REV-4 | 3 | 必修 | `CommonUI/Controls/ThemedDataGridView.cs:171`；`Doc/AUTO-22189/README.md:54` | 先點 P4、Ctrl 點 P2，再把兩者拖到 P5 前；P2 原是 Shift 起點，重排後選取索引改變，回填卻把錨點改為最後一列 P4，接著 Shift 點 P5 會漏選 P2。原分支重建前保存錨點的路徑 ID；建議依 ID 還原錨點與目前項目，以「同一批 ID、不同索引」補測，而不只驗相同索引的重建。 | 已修正（`d48bb888`） |
| REV-5 | 3 | 建議 | `CommonUI/Controls/ThemedDataGridView.cs:398` | 原清單只在無 Ctrl／Shift 的普通按下準備拖曳，跨過門檻前按修飾鍵也會取消；本版加選或範圍選取後仍準備拖曳，按著修飾鍵移動、放開就可能改順序。建議比照原操作區分選取與拖曳並補案例；若要支援帶修飾鍵拖曳，應先明定而非默默改變。 | 已修正（`a24d8d81`） |
| REV-6 | 3 | 必修 | `CommonUI/Controls/ThemedDataGridView.cs:482` | 落點只檢查 client 範圍與 Y 座標；長清單把滑鼠移到**垂直捲軸**，只要高度對著未選列，仍可能顯示有效插入線並在放開時改序。原清單以二維 `HitTest` 排除非列區；建議只接受實際列的命中，補捲軸與清單內空白處不發移動事件。 | 已修正（`a24d8d81`） |
| REV-7 | 2 | 必修 | `CommonUI/Controls/MultiSelectTreeView.cs:233`；`Doc/AUTO-22189/README.md:41` | 長樹捲到中段、無目前節點時，0.51.0 從 `TopNode` 開始，本版從整棵樹索引 0 開始；另外原議題分支跨頁按方向鍵會 `EnsureVisible`，本版只更新反白。這影響排序外的單選 Action／模擬，不符合 SPEC-2「其他行為不變」；建議樹保留可視起點並跟隨目前節點捲動，補跨頁案例，若刻意改變則提升為待討論。 | 已修正（`04311c73`）：改回從 `TopNode` 開始並補捲到可見；0.51.0 原本就沒有捲到可見，人決定一併補上 |
| REV-8 | 2 | 必修 | `Doc/AUTO-22189/Plan.md:64`；`Tools/EditorActionCheck/PathOrderActionCases.cs:98` | TEST-9 依序選三種方法，但圓管只斷言區塊與未選順序；即使順逆時針或高低方向接反也會過，且沒有來回切模式驗證角度、間距、標籤與方向選項。原報告自動排序第 4–8 列均有明確預期，建議用可區分方向的固定路徑及兩個不同輸入值補 TEST，驗參數交握與結果即可，不必重測整個演算法。 | 已修正（`eb271bf0`） |
| REV-9 | 1 | 必修 | `Doc/AUTO-22189/Plan.md:103`；`Tools/EditorActionCheck/ActionFlowCases.cs:157` | TEST-13 把「主視窗圖層、加工先結束排序」列為已由既有案例覆蓋，但該案例啟動的是 `SetLeadLine()`，即使有人重新加回排序專屬例外也會全綠。建議從真正的 `PathOrderAction` 分別觸發兩個 one shot，驗排序已結束、已改順序保留且只寫選中路徑，另驗無選取時的提示與不寫入。 | 已修正（`eb271bf0`） |
| REV-10 | 2 | 建議 | `Doc/AUTO-22189/Plan.md:94`；`Doc/AUTO-22189/Plan.md:126` | 原報告的「拖不加工的 4 到 1 前」及「3 已在旗標 2 後，插入不改順序但旗標前進」目前分別只由自動排序的屬性檢查、純順序 helper 或有移動的旗標案例間接涵蓋。建議補這兩個完整操作，並在人工表註明數字代表原始路徑身分、每列重設初始順序；否則只看永遠顯示 `1…n` 的順序欄無法判讀。 | 已修正（`eb271bf0`） |
| REV-11 | 2 | 提問 | `Doc/AUTO-22189/Spec.md:36`；`MyCAM/Editor/Dialog/PathOrderDlg.Designer.cs:403` | 原分支分組角度／間距可輸入 `0.001`、顯示三位小數、上限 `99999`；現行沿用 0.51.0 的一位小數、下限 `0.1`，直排上限 `180`、橫排 `1000`。DEC-1 已定不移植舊程式，但此差異會排除原本能輸入的值；建議確認採現行範圍並記理由及邊界，或保留原本需要的精度。 | 不修正：輸入範圍與精度沿用 0.51.0（AUTO-24118），符合 `ui-style.md` 第 4 節第 2 項「以範圍屬性表達欄位限制」；Spec 第 1.2 節第 5 項註明（`0a6feabd`） |
| REV-12 | 3 | 建議 | `CommonUI/Controls/SelectionRule.cs:89` | 原 `GetKeyboardAction` 先排除 Alt；現在送入 `Alt+↓` 或 `Ctrl+Alt+R` 也會被判成導覽或反選，並非規格選取表中的組合。建議讓含 Alt 的鍵回到原控制項處理，或記錄要攔截的理由；這與 DEC-8 指定不作用的五個鍵是不同問題。 | 已修正（`04311c73`） |
| REV-13 | 4 | 建議 | `MyCAM/Editor/Action/CAM/PathOrderAction.cs:147`；`MyCAM/Editor/CAMEditor.cs:819`；`MyCAM/Editor/Dialog/PathOrderDlg.cs:255` | 新增的 `OnPathListChanged`、`OnPathOrderDataChanged`、`FillLayerItems` 等成員省略 `private`，與 C# 規範「所有成員明確寫出存取修飾詞」不符。建議只補本 diff 新增或改寫的宣告，不擴及舊檔的格式整理。 | 已修正（`9c7ea60f`） |
| REV-14 | 5 | 建議 | `MyCAM/Editor/Action/CAM/PathOrderAction.cs:197` | 每個選中 ID 都再對整份 `m_RowIDList` 做 `IndexOf`；Ctrl+A 選滿 n 條時，僅列索引回填就需平方級比較，且在 UI 執行緒進行。建議以選取 ID 集合一次掃過列順序產生索引，不必新增公開 API。 | 已修正（`9c7ea60f`） |
| REV-15 | 6 | 建議 | `Doc/AUTO-22189/Spec.md:136`；`Language/PathOrderDlg_zh-TW.xml:23` | 相容性只說明缺鍵與多鍵，未說明**同名鍵語意改變**：沿用 0.51.0 客製 `m_lblStartPath` 仍會顯示「以旗標路徑為起點」，與實際排序起點相反，不會觸發缺鍵回退。建議列出必須更新的舊翻譯，至少涵蓋起點、排序按鈕及選取數提示。 | 已修正（`0a6feabd`） |
| REV-16 | 6 | 建議 | `MyCAM/Editor/Dialog/PathOrderDlg.cs:93`；`Doc/AUTO-22189/Spec.md:17` | 原清單重建前保存首個可視列並嘗試還原；本版 `Rows.Clear()` 後只回填選取，未保留原捲動位置，改圖層等不改順序的操作也可能把長清單帶離正在對照的區段。建議保留仍有效的首列，或記錄改為跟隨焦點的理由，並以超過一頁的清單確認。 | 已修正（`d48bb888`） |
| REV-17 | 6 | 建議 | `MyCAM/Editor/Dialog/PathOrderDlg.cs:235`；`Doc/AUTO-22189/Spec.md:36` | 原報告要求切換時標籤跟著變，原分支顯示「分組角度／分組間距」；本版兩者都讀 `m_lblBandwidth`，以角度或毫米單位區分，Spec 只交代數值各自保留。建議明定用單位取代兩種標籤的理由，或恢復不同標籤，讓 REV-8 的驗收有唯一預期。 | 已修正（`0a6feabd`） |
| REV-18 | 6 | 建議 | `Doc/AUTO-22189/Spec.md:17`；`MyCAM/Editor/Dialog/PathOrderDlg.cs:259`；`CommonUI/Controls/ThemedDataGridView.cs:444` | 原分支可從有色工具列直接點圖層、以符號加字色辨認加工狀態、以手形游標辨認有效落點；本版改為純數字下拉、加工符號及一般箭頭，功能有承接，但文件未說清楚哪些視覺提示被取代。建議在 UI 規格簡記以清單圖層色塊、`✓`／`✕` 及主題插入線作為替代的理由，讓人工驗收不會依舊畫面判定失敗。 | 已修正（`0a6feabd`） |

## 第 2 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `55015574`（上一回合受審 HEAD）；受審 HEAD `48098a72`，只審兩者間的增量 |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-08 |
| 結果 | 9 項新發現：必修 5、建議 3、提問 1；不能判定通過 |

**門檻（第 1 段）**：依請求僅靜態比對增量與 `Plan.md:152` 起的最終記錄，**未重跑建置或測試**。施工方記錄 Debug 建置成功、EditorActionCheck 226 案例零失敗（增量登錄 17 案，與前回合 209 案相符）、UICheck 靜態及最後一次畫面修改後的 runtime 通過、四語系鍵同步、GuidelineCheck 通過。Release 建置、Release 版 EditorActionCheck 與 TEST-15 人工驗收仍待執行，不列為發現；以下只報實作反例與現有驗收方法的缺口。

**修正與追溯（第 2～6 段）**：逐項比對原研發報告、規格、TEST、STEP、交接與修正提交。合法插入線與游標命中列已分開處理，測試從滑鼠落點驗到路徑順序，也排除了捲軸與空白；排序結果會在寫入前核對數量、重複與 ID 集合；樹的可視起點、跨頁捲動與 Alt 導覽鍵均有對應修正。主視窗三個屬性按鈕改由真正的排序 Action 驗證插斷，旗標相鄰時的推進與不加工路徑拖移也有直接斷言。新增宣告的存取範圍與選取索引查表符合交接；四語系已分開角度與間距，客製鍵及視覺提示差異已寫入 Spec。原報告兩個排序範例都有對應，沒有把已決定不沿用的模式切換或輸入精度重新列為缺失。

**兩項新決策**：DEC-9（高卡片與卡片欄並排）在 UI 規範的容器條目指向版面條目，未新增常駐規則或個案例外；Designer 右欄三張卡片均為 296 像素寬。DEC-10（由 Editor 還原舊旗標字色）先清除舊旗標，比對樹中節點實例後才通知，再標新旗標；樹已重建或 Action 結束時不發此通知。新測試用另一條不加工路徑作對照，並排除加工色、驗新旗標色，確實能抓到原本的字色錯誤。以下區分目前畫面正確與尚未被檢查的契約；本回合不是 final review。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-19 | 3 | 必修 | `CommonUI\Controls\ThemedDataGridView.cs:638`；`Doc\AUTO-22189\Spec.md:56` | 點 P4，再用 Ctrl 點 P2 兩次：只剩 P4 被選，但最後不按 Shift 點到的起點是 P2；將 P4 拖到 P1 前，回填因 P2 不在選取內而改以 P4 為起點。此時 Shift 點 P5 會選到整段，而非從新位置的 P2 到 P5；應接受仍存在但未選取的起點 ID，並以此操作補測，不只驗起點也被拖動的情況。 | 已修正（`a78417ca`） |
| REV-20 | 3 | 必修 | `CommonUI\Controls\ThemedDataGridView.cs:424`；`CommonUI\Controls\ThemedDataGridView.cs:268` | 多選後先不按修飾鍵壓住一列，在滑鼠跨過拖曳門檻前才按住 Ctrl 或 Shift，`StartDrag()` 仍會執行，放開會改序；TEST-11 只測修飾鍵比滑鼠先按下。應在開始拖曳前再次檢查並取消這次待拖曳手勢，補驗不發移動事件且原多選不被當成普通點放。 | 已修正（`a78417ca`） |
| REV-21 | 3 | 必修 | `MyCAM\Editor\Dialog\PathOrderDlg.cs:104`；`CommonUI\Controls\ThemedDataGridView.cs:210`；`Doc\AUTO-22189\README.md:79` | 長清單捲到中段後將選中路徑置頂：重建使首列成為 `CurrentCell`，接著還原中段視窗；回填雖然偵測到目前列移到索引 0，`SetCurrentRow` 卻因儲存格已相同而直接返回，首列仍在畫面外。應區分「已是目前列」與「已可見」，在需要跟隨移動時確保目標列可見；補驗跨頁置頂，並保留改圖層時不跳頁的案例。 | 已修正（`a78417ca`） |
| REV-22 | 2 | 必修 | `Tools\EditorActionCheck\PathOrderActionCases.cs:236` | TEST-9 驗了 dialog 發出的順逆時針參數，但對實際直排結果只要求同起點、其餘互為反序；若 Action 傳給 helper 時把旋轉方向取反，兩個按鈕的效果對調，所有這些斷言仍成立。應對固定幾何指定至少一個已知的順時針後繼 ID 或完整期望順序，再驗逆時針反向；不必重寫排序演算法。 | 已修正（`413098f7`） |
| REV-23 | 2 | 建議 | `Tools\EditorActionCheck\PathOrderActionCases.cs:281`；`Doc\AUTO-22189\Plan.md:71` | 分組標籤只驗兩字串不相等；若兩個語系鍵的內容對調，直排仍可顯示「分組間距」、橫排顯示「分組角度」而通過，UICheck 比對同一份 XML 也無法辨別。建議在驗收語系逐模式核對可見標籤的預期語意，而非只驗不共用文字。 | 已修正（`413098f7`） |
| REV-24 | 4 | 建議 | `.github\coding\ui-style.md:71`；`Tools\UICheck\CheckStatic.ps1:623` | DEC-9 新增「欄內卡片等寬」後，`Test-CardColumn` 對一般 `Panel` 只取外框高度，未檢查欄內卡片寬度；把其中一張縮窄而不截字、不重疊，外框仍能過關。建議對含卡片欄的版面驗欄內對齊與等寬，依 UI 規範的檢查要求用一個故意不等寬的案例確認可檢出，不必為排序視窗登錄例外。 | 已修正（`872cf7dc`） |
| REV-25 | 5 | 提問 | `MyCAM\Editor\Action\CAM\PathOrderAction.cs:489`；`MyCAM\Editor\CAMEditor.cs:883` | DEC-10 已決定沿用屬性改變流程，但新呼叫不只重設字色：即使順序與加工資料都沒變，也會重建舊旗標路徑的幾何；開啟順序號時 `IndexRenderer.Show()` 還會移除並重建全清單標號。建議以大量路徑連續換旗標確認這個成本是否可接受；可接受就保留決策，否則由 Editor 區分只需恢復樹色的更新。 | 不修正：換旗標是手動點選的低頻操作，Editor 的成本與改一次圖層或加工狀態相同，畫面結果正確；另開只重設樹色的通知屬資料流變更，人同意維持 DEC-10 |
| REV-26 | 6 | 必修 | `Doc\AUTO-22189\Plan.md:128`；`MyCAM\Data\DataManager.cs:320` | TEST-15 新說明要求用「路徑名稱」辨認初始身分，但排序清單沒有名稱欄，主樹的 `path_n` 也會依新順序重新編號；兩處都無法用該名稱判定 `3 1 2 4 5 6`。建議在拖曳案例開始前把六條路徑分別設成圖層 1～6，以不隨排序改變的圖層欄讀出期望序列，無須更改產品 UI。 | 已修正（`413098f7`） |
| REV-27 | 2 | 建議 | `Tools\EditorActionCheck\PathOrderActionCases.cs:584`；`Doc\AUTO-22189\Plan.md:206` | 舊旗標顏色案例能抓到未還原，卻未觀察 DEC-10 通知的次數與 ID；把整份清單傳給 Editor 仍會得到同樣顏色，樹重建或結束時誤發也不會由此案檢出。建議沿用屬性案例的事件計數，驗單純換旗標只送一次且只含舊 ID，重建與結束不再送。 | 已修正（`413098f7`） |

## 第 3 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `48098a72`（上一回合受審 HEAD）；受審 HEAD `522e9dbf`，只審兩者間的增量 |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-08 |
| 結果 | 7 項新發現：必修 2、建議 5；本回合不能判定通過 |

**門檻（第 1 段）**：依請求靜態比對 9 個變更檔與 `Plan.md:152`～`158`，**未重跑建置或測試**。施工方記錄 Debug 建置成功、EditorActionCheck 229 案例零失敗（前回合 226 案，本增量新增 3 案）、UICheck 靜態 33 個 Designer、runtime 兩語系各 44 個畫面及 56 個控制項案例均零問題，GuidelineCheck 通過。Release 建置、Release 版 EditorActionCheck 與 TEST-15 人工驗收仍未執行，不列為發現。

**上回合修正核對（第 2～6 段）**：`a78417ca` 的測試在重排後同時驗未選取的 Shift 起點及下一次範圍選取的路徑 ID；跨拖曳門檻時才按住 Ctrl 或 Shift，會清除待拖曳與待點選狀態，放開不發事件，下一次普通拖曳仍可用。改圖層不跳頁、一般單選置頂與跨頁上下移都有斷言，但未組合「起點未被選取」與「選中路徑置頂」兩種操作。`413098f7` 的圓管直排只從實際結果取等高時未指定的起點，其後順序以幾何角度獨立推算，能抓到方向對調；橫排依中心 X 比對完整順序。分組標籤已逐模式比對可見控制項與文字；換旗標已驗事件次數、舊 ID 與不應通知的時機；TEST-15 改讀圖層後可辨識重排前後的同一條路徑。

`872cf7dc` 的欄寬、左緣與間距檢查涵蓋目前的 `PathOrderDlg`；施工方記錄的通過結果不代表所有含卡片的 `Panel` 都是卡片欄。精靈頁另由 `ShowPage` 分支處理；其他合法容器及同位置卡片的反例見下表。本回合未變更相容性、第三方依賴或公開簽章；不是 final review。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-28 | 3 | 必修 | `CommonUI\Controls\ThemedDataGridView.cs:209`；`Doc\AUTO-22189\Spec.md:17` | 長清單捲到中段，選 P40、Ctrl 點 P42 兩次後只剩 P40 被選，再按「置頂」：P40 到了首列，但未選取的起點 P42 索引不變，回填走保留捲動位置的分支，使用者看不到 P40。應將「保留 Shift 起點」和「讓本次移動的路徑可見」分開，補驗首列的 P40 可見、下一次 Shift 仍從 P42 延伸，且單改圖層不跳頁。 | 已修正（`24c27600`） |
| REV-29 | 3 | 必修 | `CommonUI\Controls\ThemedDataGridView.cs:698`；`CommonUI\Controls\ThemedDataGridView.cs:712` | 共用清單開啟選取規則且第 0 列凍結時，從其他列用 `SetSelectedRowIndexes` 改選第 0 列，該列本已可見，`ShowRow` 卻因它在首個可捲動列之前而把 0 指派給 `FirstDisplayedScrollingRowIndex`，WinForms 會拋出 `InvalidOperationException`。排序視窗目前沒有凍結列；共用控制項應先辨識已顯示的凍結列，只對可捲動列設定首列，並補一個凍結首列的案例。 | 已修正（`24c27600`） |
| REV-30 | 2 | 建議 | `Tools\EditorActionCheck\PathOrderActionCases.cs:288`；`Tools\EditorActionCheck\CheckRunner.cs:57`；`MyCAM\MyApp.cs:96` | 標籤斷言固定使用 zh-TW，但測試啟動時讀的是本機儲存的 UI 語系；設為 zh-CN 時，正確的「分组角度:」也會被判失敗，而只跑 zh-TW 又抓不到僅簡中兩鍵對調。建議在測試程序內明確指定驗收語系，兩種語系各自建 dialog 比對獨立的預期文字，結束時還原，不改使用者的設定檔。 | 已修正（`24c27600`）；另讓 `EditorActionCheck` 在程序內固定 zh-TW，其他寫死 zh-TW 的案例不再依賴本機語系 |
| REV-31 | 4 | 建議 | `Tools\UICheck\CheckStatic.ps1:639`；`MyCAM\Editor\Dialog\ToolVectorDlg.Designer.cs:91` | 只要 `Panel` 直接含 `SectionPanel` 就套用禁止並排的規則；現有 `ToolVectorDlg.m_pnlIndexParam` 已被納入，但它是整組切換 `Enabled` 的全寬區域，並沒有與高卡片並排。它目前恰好通過，若內部改為規範允許的兩張對稱卡片並排就會誤報；建議以父層同一列中是否有並排的高卡片來辨識卡片欄，並用這兩種合法版面對照。 | 已修正（`253dd159`） |
| REV-32 | 4 | 建議 | `Tools\UICheck\CheckStatic.ps1:600`；`Tools\UICheck\CheckStatic.ps1:621` | 卡片欄中兩張同尺寸卡片若完全同座標，會被合成一個精靈步驟位置；即使兩張同時顯示，且其餘卡片、欄高都正確，靜態 `DialogGrid` 也不報重疊。另只要同一表單其他地方呼叫 `SectionStack.Arrange`，欄內間距也會略過；建議在 `-Stacked` 模式逐張核對預期頂緣，一個位置只准一張，不沿用表單層級的豁免。 | 已修正（`253dd159`） |
| REV-33 | 6 | 建議 | `Doc\AUTO-22189\README.md:56`；`Doc\AUTO-22189\Plan.md:189`；`CommonUI\Controls\ThemedDataGridView.cs:661` | 交接與 STEP-3 說指定有效起點時「目前項目跟著起點」，但點 P2、Shift+↓ 到 P3 後只改圖層，選取及起點索引均未變，回填直接返回，下一次 Shift+↓ 會延伸到 P4，而非從 P2 再走到 P3。這個保留鍵盤延伸位置的行為合理；建議文件寫清楚「選取索引或起點改變時」才重設目前項目，避免後續照文字修改反而破壞操作。 | 已修正（`24c27600`） |
| REV-34 | 2 | 建議 | `Doc\AUTO-22189\Spec.md:134`；`Doc\AUTO-22189\Plan.md:29`；`Doc\AUTO-22189\Plan.md:250` | SPEC-17 現已包含 UICheck 的欄內排列檢查；TEST-2 與 STEP-8 有記錄，但文末對照表仍只列 TEST-5，依表會找到 GuidelineCheck 而漏掉真正驗證版面的工具。建議在 SPEC-17 的 TEST 欄並列 TEST-2 與 TEST-5。 | 已修正（`24c27600`） |

## 第 4 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `522e9dbf`（上一回合受審 HEAD）；受審 HEAD `2a0d588a`，僅審兩者間的增量 |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-08 |
| 結果 | 8 項新發現：必修 1、建議 6、提問 1；置頂後仍有看不到選中路徑的情況，本回合不能判定通過。 |

**門檻（第 1 段）**：依請求靜態比對 9 個變更檔與 `Plan.md:154`～`160` 的施工方紀錄，**未重跑建置或測試**。紀錄為 Debug 建置成功、EditorActionCheck 232 案例零失敗（前回合 229，本次新增置頂、凍結列、雙語標籤各一案）、UICheck 靜態 33 個 Designer、runtime 兩語系各 44 個畫面及 56 個控制項案例均零問題、GuidelineCheck 通過。Release 建置、Release 版 EditorActionCheck 與 TEST-15 人工驗收仍未執行，不列為發現。

**修正核對（第 2～6 段）**：`24c27600` 保留以路徑 ID 還原 Shift 起點（REV-4、REV-19），也保留選取與目前項目不變時的捲動位置（REV-16）。一般單選置頂（REV-21）、未選起點索引不變時置頂（REV-28）均有對應分支與案例；設定凍結列為選取時，`ShowRow` 不再把凍結列索引設為首個可捲動列（REV-29）。雙語標籤分別以新 dialog 及獨立的預期文字核對，語系 setter 不寫設定檔（REV-30）。STEP-3 與交接已區分何時保留鍵盤延伸位置（REV-33）；SPEC-17 的對照已補上負責版面的 TEST-2（REV-34）。

`253dd159` 不再把 `ToolVectorDlg` 的全寬區域當成卡片欄（REV-31）；`PathOrderDlg` 右欄內每張卡片各自核對位置，同座標重疊與間距錯誤不再受表單層的精靈或 `SectionStack` 豁免（REV-32）。本增量未改公開簽章、相容格式或第三方依賴；以下是不同於前回合反例的行為、檢查與追溯缺口，不是 final review。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-35 | 3 | 必修 | `CommonUI\Controls\ThemedDataGridView.cs:668`；`Tools\EditorActionCheck\PathOrderActionCases.cs:621`；`Doc\AUTO-22189\Spec.md:17` | 長清單捲到中段，選 P42，再 Ctrl 點它前面的 P40 兩次後置頂：P42 移到首列，未選取的起點 P40 也向後移一列；`ShowSetSelection` 因目前索引改變，只顯示 P40 就返回，首列的 P42 仍在畫面外。應保留 P40 作為 Shift 起點，但在重排後讓移出畫面的選中路徑可見；TEST-10 增加起點在被移動路徑**之前**的案例，同時驗首列可見與下一次 Shift 的範圍。 | 已修正（`5bc2c487`）：人決定把回填捲動簡化為兩條依序判斷（選取改變且選中列都不可見時捲到最靠近目前項目的選中列；否則目前項目移動且不可見時捲到目前項目） |
| REV-36 | 3 | 建議 | `CommonUI\Controls\ThemedDataGridView.cs:681`；`CommonUI\Controls\ThemedDataGridView.cs:721` | 共用清單若一頁完整顯示索引 1～3、索引 8 隱藏，保持起點 1 並把選取改為可見屬性的索引 10，`ShowRow` 算出的新首列是 8，因該列隱藏而直接返回，索引 10 仍在畫面外。建議依實際可捲動列及顯示範圍定位，而非將顯示列數當成連續索引；以這組輸入驗證目標列完整可見。 | 已修正（`5bc2c487`） |
| REV-37 | 2 | 建議 | `Tools\EditorActionCheck\PathOrderListCases.cs:170`；`Doc\AUTO-22189\Plan.md:93` | 凍結列案例驗了「不拋例外、選取正確、第 0 列完整可見」，未驗「不捲動」：即使選第 0 列時錯把中段畫面捲回第一個可捲動列，凍結列仍然完整可見。建議在改選凍結列前後比對 `FirstDisplayedScrollingRowIndex`，並把這項預期寫入 TEST-11。 | 已修正（`5bc2c487`） |
| REV-38 | 4 | 建議 | `Tools\UICheck\CheckStatic.ps1:639` | 卡片欄辨識只要求同一個 `Top` 群組有另一個 `SectionPanel`，未要求它在另一個水平位置；與 `Panel` **同座標**輪替顯示的卡片也算「並排」，可能把普通切換區域內的兩張對稱卡片誤報為違規。建議從父層已分好的水平位置（`$slots`）找另一欄的卡片，並以同位置輪替與左右並排作對照。 | 已修正（`940271b0`） |
| REV-39 | 4 | 建議 | `Tools\UICheck\CheckStatic.ps1:691`；`Tools\UICheck\CheckStatic.ps1:695`；`Doc\AUTO-22189\Plan.md:227` | 在已辨識的卡片欄保留一張 `SectionPanel`，把另一張換成同尺寸、同座標的空白 `Panel`，新檢查仍將後者算成卡片，連高度也直接採用外框，與 STEP-8「欄內只有卡片」不符。建議只把直接子層的 `SectionPanel` 列入卡片清單，其餘型別報錯；卡片內用於分組的普通 `Panel` 不受影響。 | 已修正（`940271b0`） |
| REV-40 | 3 | 建議 | `Tools\EditorActionCheck\PathOrderActionCases.cs:345` | 雙語案例的 `finally` 先呼叫 `ResetCAM()` 才還原語系；若在 zh-CN 結束 Action 或清除選取時拋例外，`CaseList` 仍會跑下一案，但後續預期 zh-TW 的斷言會連帶失敗。建議把還原語系放在不受 `ResetCAM()` 成敗影響的 `finally`，保留原本的清理錯誤。 | 已修正（`5bc2c487`） |
| REV-41 | 2 | 建議 | `Doc\AUTO-22189\Plan.md:71`；`Doc\AUTO-22189\Plan.md:251` | 新增的 TEST-9 直接驗證兩種驗收語系的分組標籤；SPEC-16 的對照仍只指向檢查四語系鍵是否同步的 TEST-4，依表找不到能抓出角度與間距譯文對調的案例。建議 SPEC-16 的 TEST 欄並列 TEST-4 與 TEST-9，區分鍵同步與顯示文字的驗收。 | 已修正（`5bc2c487`） |
| REV-42 | 6 | 提問 | `Doc\AUTO-22189\README.md:23`；`Doc\AUTO-22189\README.md:76`；`Tools\EditorActionCheck\CheckRunner.cs:65` | 交接寫「待討論無」，但也明載將 REV-30 的雙語標籤修正擴及整個測試程序「待人確認」；`9bf90334` 記錄的是同意處置前回合發現，沒有記錄這項延伸決定。建議將全工具固定 zh-TW 列入待討論，取得決定後記入 DEC 與 Plan，讓既有中文斷言不受本機設定影響；另一選項是只在需要固定文字的案例內切換，保留其他案例原有的啟動語系。 | 已回覆：人同意全工具固定 zh-TW，記為 DEC-11（`d8f09351`），提問結案 |

## 第 5 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `2a0d588a`（上一回合受審 HEAD）；受審 HEAD `127f669b`，僅審清單回填捲動與 UICheck 卡片欄辨識 |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-08 |
| 結果 | 6 項新發現：必修 1、建議 3、提問 2。清單縮短時仍可能看不到應顯示的選中列。 |

**門檻（第 1 段）**：依施工方在受審 HEAD 的紀錄，Debug 建置成功、EditorActionCheck 234 案例零失敗、UICheck 靜態與 `runtime`、GuidelineCheck 均通過。本回合**未重跑建置或測試**；Release 建置、Release 版 EditorActionCheck 與 TEST-15 人工驗收未執行，不列為發現。

**修正核對（第 2～6 段）**：`5bc2c487` 的 TEST-10 在未選取起點位於被移動路徑之前、之後兩種置頂情境，均驗首列可見、起點索引，以及下一次 Shift 選到的路徑 ID（REV-4、19、21、28、35）；只改圖層仍驗首列不變（REV-16）。TEST-11 改選凍結列時直接比較捲動前後的首列，跨過隱藏列時用實際顯示矩形核對整列高度（REV-29、36、37）。`940271b0` 以同列的另一個水平位置辨認並排卡片，同位置輪替不算；已辨識欄內的直接子控制項逐一驗型別、寬度與頂緣，不受表單層的精靈或 `SectionStack` 豁免（REV-24、31、32、38、39）。兩處分別對應 STEP-3 的回填規則與 STEP-8 的版面檢查；本回合不是 final review。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-43 | 3 | 必修 | `CommonUI\Controls\ThemedDataGridView.cs:671`；`CommonUI\Controls\ThemedDataGridView.cs:203` | 40 列時選索引 `{10,39}`、起點為 10，將畫面捲到只見 0～2；重建為 39 列並回填 `{10}`、起點仍為 10。傳給 `ShowSetSelection` 的變更旗標是以**新列數**裁掉舊索引 39 後才比較，因此兩條捲動規則都不執行，唯一剩下的選中列 10 仍在畫面外。建議以回填前保存的完整索引集合判斷選取是否改變，另保留「只改圖層、集合未變」不捲動的斷言。 | 已修正（`76b211d7`） |
| REV-44 | 3 | 提問 | `CommonUI\Controls\ThemedDataGridView.cs:673`；`CommonUI\Controls\ThemedDataGridView.cs:710` | 若畫面只見 0～2、索引 8 已隱藏，回填選取 `{8,12}` 並指定目前項目 9，第一條規則選中最近的 8，但 `ShowRow` 無法顯示它便返回，連可顯示的 12 也看不到。REV-35 決定取最近的選中列，REV-36 處理的是捲動途中遇到隱藏列，兩者未說明**目標本身隱藏**時如何取捨；建議只在可顯示的選中列中取最近者，全部隱藏時再判斷第二條，另一選項是明定最近者隱藏時保留畫面。 | 已修正（`76b211d7`）：人決定只在可顯示的選中列中取最近者，全部隱藏時改判第二條 |
| REV-45 | 2 | 建議 | `Tools\EditorActionCheck\PathOrderActionCases.cs:688`；`Tools\EditorActionCheck\PathOrderListCases.cs:211` | 新增的捲動案例在判斷可見位置時都只剩一列被選；即使一律捲到最小選取索引，或只看選中列、漏掉第二條規則，也能通過這些斷言。建議以只見 0～2 的清單分別回填 `{5,15}`：目前項目 12 時應見 15、目前項目 10 時應見 5；另以 `{1,15}` 且目前項目移到 12，驗已有選中列可見時仍捲到 12。 | 已修正（`76b211d7`） |
| REV-46 | 4 | 建議 | `Tools\UICheck\CheckStatic.ps1:700`；`Tools\UICheck\DesignerParser.ps1:151` | 排序視窗右欄第一張卡片本來就在 `(0,0)`；只省略它的 `Location` 賦值，WinForms 版面不變，但 `Get-Bounds` 因缺少該屬性而不回傳矩形，欄內檢查無法計入第一張卡片的高度，於是把第二張正確的 `y=78` 判錯。建議對有 `Size` 且未指定 `Location` 的欄內卡片採用控制項預設原點，並用有、無該賦值的等價版面驗收。 | 已修正（`76b211d7`） |
| REV-47 | 4 | 建議 | `Tools\UICheck\CheckStatic.ps1:639`；`Tools\UICheck\CheckStatic.ps1:642` | 若左右各放一個不作頁面或狀態切換的等大 `Panel`，左包兩張卡片、右包三張，兩邊看到的另一個位置都只有 `Panel`；外框可通過並排檢查，但兩欄都跳過 `Test-CardColumnCards`，即使右欄卡片重疊也不報 `DialogGrid`。這不是 DEC-9 認可的「一張高卡片與一欄卡片」；建議對兩個純卡片容器並排辨識並回報不支援的結構，保留 REV-31 已排除的合法全寬切換區。 | 已修正（`76b211d7`） |
| REV-48 | 4 | 提問 | `Tools\UICheck\CheckStatic.ps1:611`；`Tools\UICheck\CheckStatic.ps1:639` | 在 600 像素內容區放 360 寬的高卡片、8 像素間距、232 寬的卡片欄，欄內卡片全寬且對齊，工具卻在辨識卡片欄前就要求兩側各寬 296。DEC-9 認可高卡片與卡片欄並排，UI 規範第 5 節第 1 項明寫**欄內**等寬，未明定兩側也要對半；建議此版面只驗間距、填滿與欄內等寬，若兩側等寬也是必要條件，則保留檢查並明定此限制。 | 已修正（`57d7f229`）：人決定在 `ui-style.md` 第 5 節第 1 項補「兩欄等寬」（DEC-9），工具維持要求等寬 |

## 第 6 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `aa76d4a4`；受審 HEAD `b4a79df2`，全量（階段 10 自我 review） |
| 工具與模型 | Claude Code |
| 日期 | 2026-12-08 |
| 結果 | 2 項新發現：建議 2，無必修；門檻待 Release 建置與 TEST-15 |

**門檻（第 1 段）**：修正後重跑 Debug 建置、`EditorActionCheck` 238 案例零失敗（新增 1 案，先以修正前的程式確認失敗）、UICheck 靜態 33 個 Designer 零問題。Release 建置、Release 版 `EditorActionCheck` 與 TEST-15 人工驗收未執行，留在交接的人工待辦。

**追溯與其餘各段（第 2～6 段）**：REQ-1～7 經 Spec 第 4 節、Plan 第 3 節對到 STEP-1～8 與 TEST-1～15；diff 中的 production code、測試程式、規範與工具異動都有對應 STEP 或 TEST，常駐重點對象清單的項目（`CommonUI` 公開成員、`SetSelectedIDs` 例外、`ui-style.md` 版面、`EditorActionCheck` 與 UICheck 規則、測試語系）都有 DEC 與 Plan 的「需人工確認」或規劃審查核可。第 1～5 回合已處置的發現不重提；本回合看的是前幾回合增量審查沒涵蓋的共用控制項其他路徑與工具文件。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-49 | 3 | 建議 | `CommonUI/Controls/ThemedDataGridView.cs:583` | 拖曳時上下緣自動捲動以索引加減一設定首列：第 0 列凍結時捲到頂會把首列設成凍結列，或下一列隱藏時設成隱藏列，WinForms 都拋 `InvalidOperationException`，且發生在計時器事件中。排序視窗沒有凍結或隱藏列，但 REV-29、REV-36 已讓共用清單的回填支援這兩種列，自動捲動應一致：改以可見的可捲動列前進或後退，底端以最後一列可見判斷；TEST-11 加凍結列與隱藏列的自動捲動案例。 | 已修正（`d2bf817c`） |
| REV-50 | 6 | 建議 | `Tools/EditorActionCheck/README.md:34` | 第 3 節第 5 項只寫 MyCAM 以 `InternalsVisibleTo` 開放 `internal` 成員；STEP-1 第 2 項讓 `CommonUI` 也開放，工具直接存取 `SelectionRule`，文件未同步。 | 已修正（`d2bf817c`） |

## 第 7 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-22189 |
| 分支 | `AUTO-22189_f_PartitionPathSorting_RedoOntoV51` |
| 比對基準 | `b4a79df2`（第 6 回合受審 HEAD）；受審 HEAD `9fb0469e`，僅審第 6 回合之後的增量（REV-49、REV-50 的修正，DEC-12～14） |
| 工具與模型 | Claude Code |
| 日期 | 2026-12-08 |
| 結果 | 3 項新發現：建議 3，無必修 |

**門檻（第 1 段）**：修正後重跑 Debug 建置、`EditorActionCheck`、UICheck 靜態（33 個 Designer 零問題）與 GuidelineCheck（含議題資料夾）；結果見 `Plan.md` 第 1.4 節。修正只動繪圖尺寸來源、換行與文件用詞，畫面不變，UICheck `runtime` 與 TEST-15 沿用 `4fd66f22` 的結果。

**追溯與其餘各段（第 2～6 段）**：DEC-12～14 都反映到 Spec 第 1.2、2.6 節與 Plan STEP-6、STEP-8、TEST-11、TEST-13、TEST-15；主視窗工具列改用 `ClickThroughToolStrip` 超出排序視窗，由 DEC-14 人決定並列入 release note。常駐重點對象（`CommonUI` 新增公開元件、`ui-style.md` 與 `editor-action.md` 異動、UICheck 白名單）都有 DEC 與 Plan 記錄。新案例 `CheckToolBarClickThrough` 先以一般 `ToolStrip` 確認情境重現，`CheckDragScrollSkipsRows` 涵蓋 REV-49；語系四檔的鍵一致，移除的鍵都是本議題新增，不影響 0.51.0 客製語系檔。`ClickThroughToolStrip` 只改寫 `MA_ACTIVATEANDEAT`，選單 `MenuStrip` 不受影響；`DialogBase.OnLoad` 套用工具列字型對沒有工具列的對話框沒有作用。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-51 | 4 | 建議 | `MyCAM/StartupForm.cs:998`；`Tools/EditorActionCheck/PathOrderActionCases.cs:1587`、`:1712` | 三行超過 120 字元（`general.md` 第 4 項）；同檔 `CheckPropertyEnabled` 改成只剩一個控制項後仍以迴圈走單一元素陣列。換行，迴圈改為直接檢查 `m_tsLayer`。 | 已修正（`31eee79c`） |
| REV-52 | 5 | 建議 | `MyCAM/Editor/Dialog/PathOrderDlg.cs:461` | 清單加工欄的圖示大小以常數 20 另寫一份，與工具列 Designer 的 `ImageScalingSize` 重複；工具列依螢幕縮放圖片時兩者會不同，與 DEC-13「畫同一組圖示」的目的不符。改取 `m_tsLayer.ImageScalingSize`，刪除常數。 | 已修正（`31eee79c`） |
| REV-53 | 6 | 建議 | `Doc/AUTO-22189/Spec.md:17` | 第 1.2 節表格的加工欄仍寫「加工 / 不加工符號」，DEC-13 後已改為工具列按鈕的圖示（同節第 6 項已更新）。改為「工具列加工 / 不加工按鈕的圖示」。 | 已修正（`31eee79c`） |
