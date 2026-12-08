# Review

| 回合 | 類型 | 結論 |
| --- | --- | --- |
| [第 1 回合](#第-1-回合) | 自我 review | 無必修；3 項建議不修正 |
| [第 2 回合](#第-2-回合) | 委託 review（final review） | 2 項必修已修正；6 項建議中 4 項已修正、2 項不修正 |

## 第 1 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23236 |
| 分支 | `AUTO-23236_f_SavingFileVerfication_RedoOntoV51` |
| 比對基準 | `aa76d4a4`；受審 HEAD `52f3becc` |
| 工具與模型 | Claude Code |
| 日期 | 2026-12-08 |

各段結果：

1. 門檻：`Build.bat Debug`、`Release` 成功；`EditorActionCheck` 157 個案例、`SaveProjectFileCheck` 14 個情境全部通過；4 語系 ID 一致；`GuidelineCheck` PASS；TEST-1～3 通過，TEST-4 待人工（`Plan.md` 第 1.4 節）。
2. 追溯：REQ-1～6 → SPEC-1～9 → STEP-1～6、TEST-1～4 皆有對應；每個 STEP 一個 commit；規範異動（SPEC-1、SPEC-2）與現有測試異動（SPEC-4）可追溯到 DEC-2、DEC-3，SPEC-6 的位置調整可追溯到 DEC-4。
3. 功能正確性：六類測試條件見 `Plan.md` 第 1.1 節第 3 項；有效性檢查確認測試能抓到被拿掉的處理。
4. 規範：C#、通用（多語系）、Editor 與 Action、檢查與測試、規範維護皆已對照；編碼與換行維持原檔。
5. 設計品質、文件：見下表。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-1 | 5 | 建議 | `Tools/SaveProjectFileCheck/Program.cs` | 工具以複製的 zh-TW 預設文字比對訊息全文，與 `SaveProjectFileAction` 的常數重複，修改文字時兩處要同步 | 不修正：工具輸出目錄沒有語系檔，比對全文才能驗證訊息組法；改為開放 Action 常數需為測試改 production code。同步要求已寫在工具 `README.md` 第 3 節第 4 項 |
| REV-2 | 3 | 建議 | `MyCAM/Editor/Action/CAD/SaveProjectFileAction.cs` `GetSaveErrorMessage` | 檔名過長時還沒建立任何檔案，訊息仍附「請確認備份檔（-）及暫存檔（-）是否存在」，對使用者沒有資訊 | 不修正：與 `Spec.md` 第 1 節第 4 項、原實作一致；調整屬規格變更，列於交接供人決定 |
| REV-3 | 3 | 建議 | `MyCAM/Helper/FileIO/SaveProjectFileHelper.cs` `SaveProjectFile` | 進度回呼在更新正式檔之後拋例外時，備份檔留下但 `UnexpectedError` 的訊息不列路徑 | 不修正：與原實作相同（SPEC-6）；回呼只是更新進度條，發生機率低 |

## 第 2 回合

| 項目 | 內容 |
| --- | --- |
| 議題 | AUTO-23236 |
| 分支 | `AUTO-23236_f_SavingFileVerfication_RedoOntoV51` |
| 比對基準 | `aa76d4a4`；受審 HEAD `03e61eb9`（整個分支的 final review） |
| 工具與模型 | GitHub Copilot CLI、gpt-6.2-astra、推理強度 high |
| 日期 | 2026-12-08 |

1. 門檻：施工方記錄 Debug、Release 建置、`EditorActionCheck`（157 個案例）、`SaveProjectFileCheck`（14 個情境）、四語系及 `GuidelineCheck` 通過，TEST-3 靜態比對亦已執行。本回合重跑 Debug 存檔工具為 14/14、結束碼 0；另核對兩組 XML，四語系各自的 ID 與格式參數一致。TEST-4 待人工，整體門檻尚未通過，不列為發現。
2. 追溯：已核對需求、規格與計畫的對照及六個 STEP 的提交。檔案對話框取消規則與既有案例同屬 DEC-2（取消即結束）；新工具、組件存取及必跑檢查列對應 DEC-3（獨立測試工具）；DTO 與訊息組成的位置對應 DEC-4（不建構畫面即可測試）。
3. 功能與設計：寫入或暫存檔驗證失敗時尚未替換原檔；替換後驗證失敗時保留舊內容的備份，不自動還原。已對照六類測試條件、進度步驟、Action 的 owner、取消與完成通知；測試通過不涵蓋實際錯誤視窗，也不代表候選備份路徑上的檔案存在。
4. 規範與文件：已核對工具說明、相容性、release note 草稿及交接第 3 項的八個細節。`null` DTO 歸類為準備失敗、非法路徑由 Action 接住，以及移除取消案例不再使用的成員，均與呼叫端相符；前回合已處置的三項不重列。

| REV | 段 | 嚴重度 | 位置 | 說明 | 處置 |
| --- | --- | --- | --- | --- | --- |
| REV-4 | 3 | 必修 | `MyCAM\Editor\Action\CAD\SaveProjectFileAction.cs:112`、`Doc\AUTO-23236\README.md:35` | 交接稱存檔「只寫日誌面板」，但 `LogHandler` 遇到 `Error` 會強制以主視窗開啟 modal 訊息框；例如覆蓋被鎖住的原檔時，訊息框未關閉，`End()` 就不會關進度條，主視窗也仍由進度條停用。建議比照轉出 NC，在顯示任何失敗訊息前先釋放進度條，保留 `OnEnd()` 的清理保障，並用鎖檔失敗確認畫面順序。 | 已修正：顯示結果前關閉進度條（比照轉出 NC），`OnEnd` 保留釋放；`Spec.md` 第 1 節第 4 項、SPEC-5、`Plan.md` STEP-3 同步，TEST-4 加第 8 步以鎖檔確認畫面順序 |
| REV-5 | 3 | 建議 | `MyCAM\Editor\Action\CAD\SaveProjectFileAction.cs:115` | 寫檔與顯示結果共用 `catch`：例如客製 `SaveProjectSuccess` 誤用 `{1}`，檔案已通過最終驗證，格式化提示卻會把 `IsSaveSuccess` 改回 `false`、清空檔名，導致使用者收到存檔失敗而主視窗不更新標題。建議以 helper 結果決定完成狀態，將通知失敗分開處理；格式字串無效時記錄原因並改用預設文字。 | 已修正：人同意降為建議後修正；存檔是否成功只依 `outcome`，顯示結果拋例外時不覆寫已成功的狀態，仍以「儲存檔案時發生錯誤」記錄原因。理由：只有客製語系檔格式錯誤才會發生 |
| REV-6 | 3 | 建議 | `MyCAM\Helper\FileIO\SaveProjectFileHelper.cs:314`、`Tools\SaveProjectFileCheck\Program.cs:422` | 備份路徑在 `File.Replace` 前就設定；鎖檔案例確認目錄裡沒有 `.bak`，卻要求訊息列出候選檔名，與 `Spec.md` 所寫「沒有的檔案顯示 `-`」不符。DEC-1 要求沿用原報告的復原提示；建議保留候選路徑以涵蓋部分替換或無權查詢的情況，並明訂 `-` 代表「沒有候選路徑」；若要表示「確認不存在」，則需區分不存在與無法判定，並同步改案例。 | 已回覆並修正文件：嚴重度改為建議。程式維持列出嘗試建立的備份檔路徑（與原實作相同，涵蓋部分替換）；`Spec.md` 第 1 節第 4 項改寫為 `-` 表示沒有候選路徑 |
| REV-7 | 4 | 建議 | `MyCAM\Helper\FileIO\SaveProjectFileHelper.cs:209`、`MyCAM\Helper\FileIO\SaveProjectFileHelper.cs:346` | `null` DTO 與檔名超過 218 碼元時附加的原因都是程式寫死的英文，不是系統提供的原因；`GetSaveErrorMessage` 會原樣附到日誌，中文與俄文使用者仍看到英文。建議保留真正的系統例外原因，這兩個由應用程式產生的原因則使用既有階段文字或補入四語系。 | 已修正：準備資料回傳 `null` 不再建立英文例外；檔名過長只顯示階段文字，不附例外訊息；`SaveProjectFileCheck` 與 `Spec.md` 同步 |
| REV-8 | 4 | 必修 | `Doc\AUTO-23236\README.md:38` | 本次修改的六個語系 XML 仍無 BOM，與 `.editorconfig` 及通用規範直接衝突；交接將它列為「已定、可否決」並勾選規範符合，但沒有允許例外的人工決策。建議只補這六個檔案的 BOM，不擴及其他檔案；若確需保留原編碼，應先列為待討論，由人明訂例外與後續責任。 | 已修正：人決定補上 6 個語系 XML 的 BOM；交接移除原第 3 項第 8 點 |
| REV-9 | 3 | 建議 | `Tools\SaveProjectFileCheck\Program.cs:270` | 檔名邊界案例直接在系統暫存路徑前加 `\\?\`，只適用一般磁碟機路徑；若 `%TEMP%` 指向 UNC 共用，兩個案例會使用無效路徑，也無法經該路徑清掉已建立的測試目錄。建議區分本機與 UNC（`\\?\UNC\…`）並保留已延伸的路徑，清理時使用實際建立的目錄。 | 不修正（人確認）：只影響測試工具，開發機的系統暫存資料夾不在 UNC 共用路徑 |
| REV-10 | 6 | 建議 | `Doc\AUTO-23236\Spec.md:54`、`Doc\AUTO-23236\README.md:97` | 相容性說明稱成功時不留側檔，但「清除備份失敗」的已通過案例會回報成功並留下 `.bak`；release note 的「失敗時保留原檔」也未區分舊內容留在正式路徑還是在備份。建議依替換前、替換後驗證失敗及備份清理失敗三種結果寫明舊內容的位置，避免使用者拿驗證失敗的正式檔當作舊檔。 | 已修正：`Spec.md` 第 3 節輸出第 1 項依結果寫明舊內容的位置；release note 第 1 項區分更新前失敗與更新後檢查失敗 |
| REV-11 | 6 | 建議 | `Doc\AUTO-23236\Spec.md:5` | 主規格把必要的存檔步驟、進度區間及失敗處置交由原研發報告快照定義，讀者無法單讀規格完成驗收，也不符持續維護文件不以快照為內容來源的通則。建議在主規格用一張表列出各階段、進度與失敗時保留的檔案，快照只留作 DEC-1（沿用原需求與範圍）的審核依據。 | 不修正（人確認）：與 DEC-1（規格沿用已審核的原報告）衝突，應列為提問；未提出新理由 |
