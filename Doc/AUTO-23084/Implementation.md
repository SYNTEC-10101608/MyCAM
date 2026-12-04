# 實作規劃

## 架構與風險

1. [CraftData](../../MyCAM/Data/Craft/CraftData.cs) 儲存兩個獨立補償量，複製與變更通知同步處理；[CraftDataDTO](../../MyCAM/FileManager/DataManagerDTO.cs) 負責新欄位與舊檔預設。
2. [ContourOffsetHelper](../../MyCAM/Helper/CAM/ContourOffsetHelper.cs) 共用既有角點、刪點及索引處理，依補償種類選擇偏移方向（DEC-23）；第二次補償須將索引映射回原始路徑。尺寸補償為零時直接使用原始接點；非零時沿尺寸補償後的各點計算法向補償，避免重複展開已處理的角點。尺寸計算失敗時延續舊流程回退原始輪廓，並使用原始接點計算刀長補償；尺寸補償沿用舊全圈塌陷結果，刀長補償仍拒絕無效結果（DEC-24）。
3. [ContourCache](../../MyCAM/PathCache/ContourCache.cs) 尺寸補償失敗仍回退原始輪廓；組合補償僅在刀長補償無法產生有效結果時回報失敗。Action 先以獨立候選資料驗證整批，再更新正式資料與快取；失敗不得留下部分設定或預覽。
4. 四種標準圖元的尺寸補償各自建立圖元後才離散化；法向補償須一致處理主路徑、起點與引入等關聯資料，並留意參考點、變換與索引。尺寸補償及法向補償順序須與一般輪廓一致。
5. [PathCompensationAction](../../MyCAM/Editor/Action/CAM/PathCompensationAction.cs) 與 [PathCompensateDlg](../../MyCAM/Editor/Dialog/PathCompensateDlg.cs) 需支援兩組值與各自重設；取消還原兩組進入前的值。[CAMEditor](../../MyCAM/Editor/CAMEditor.cs) 需限制初始選取，[PathRenderer](../../MyCAM/Editor/Renderer/PathRenderer.cs) 需處理僅有法向補償時的原始路徑顯示。
6. [GeometryTool](../../OCCTool/GeometryTool.cs) 的直線求交對非平行的三維歪斜線會回傳兩最近點中點，不檢查兩線是否真正相交。法向變化可能產生歪斜線；沿用既有中點行為（DEC-16）。
7. 幾何自動測試需 .NET Framework 4.8.1 與 OCCT 執行期；目前無既有測試專案。建議建立最小測試程式，沿用專案既有依賴，不先引入測試套件。

## 步驟

**STEP-3 接點對照補充**：先新增 TEST-1 回歸並確認修正前失敗。尺寸階段在角點求交與去重時追蹤實際接合的進入側和離開側，依最後仍存活的接點建立新 `ConnectPointMap`。去重刪除攜帶接點資料的點時，將兩側方向保留到存活點（REV-9）。新 map 用補償後的點作鍵；用於刀長計算的離開側資料與 map 內的進入側資料，位置同為補償後的接點，方向分別來自兩側。不按座標或原始索引猜配，也不把已分成不同位置的凸角三點合成一組。只做尺寸補償時保留舊點列和索引；尺寸失敗時保留舊回退。兩條流程共用既有刀長補償核心，不改角度門檻、求交、刪點或存檔格式。

1. STEP-1 測試基礎：建立可重複執行的最小自動測試程式，採用已確認的幾何輸入、期望座標與容差；記錄執行方式及必要執行期依賴（SPEC-4、SPEC-7；TEST-1、TEST-2）。
2. STEP-2 資料：新增獨立法向補償的儲存、複製、通知及舊檔相容，建立對應自動測試（SPEC-6；TEST-6）。
3. STEP-3 幾何：共用既有角點與去重流程，處理兩次補償的索引映射及失敗回傳；保留相同法向的重合角點，並以回歸測試確認零法向時尺寸補償結果不變（SPEC-4、SPEC-7、SPEC-8；TEST-1、TEST-2、TEST-7）。
4. STEP-4 標準圖元：依其各自資料流程套用法向補償，保持主路徑、起點與衍生路徑一致；建立圖元自動測試（SPEC-3、SPEC-7；TEST-3、TEST-8）。
5. STEP-5 操作：提供兩方向預覽、獨立重設、整批候選驗證及拒絕失敗調整；幾何資料不存在或不支援時在 LogPanel 提示並拒絕調整（REV-5）。選取含非封閉路徑時參考「起點」的選取通知機制停用補償按鈕，更新原始路徑顯示並同步四語系（SPEC-1、SPEC-2、SPEC-5、SPEC-8；TEST-4、TEST-5、TEST-7、TEST-9）。
6. STEP-6 驗證與文件：執行自動測試、建置、UI 與 NC 人工檢查；記錄實際結果，新增測試工具 README 說明建置、執行與依賴，方便後續維護（SPEC-1～SPEC-8；TEST-1～TEST-9；REV-4）。

## SPEC 對照

| 規格 | 步驟 |
| --- | --- |
| SPEC-1、SPEC-2、SPEC-5、SPEC-8 | STEP-3、STEP-5、STEP-6 |
| SPEC-3 | STEP-4、STEP-6 |
| SPEC-4、SPEC-7 | STEP-1、STEP-3、STEP-4、STEP-6 |
| SPEC-6 | STEP-2、STEP-6 |

## 待討論

無。
