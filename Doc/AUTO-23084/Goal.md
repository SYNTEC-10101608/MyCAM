# 現況盤點與目標

## 背景

1. 四軸 Z 軸隨動需要隨動下刀距離。據現場回饋，解除隨動時 ORX 為使 Z 軸停在原地設定方向偏置，導致後續 Z 軸命令的表現由絕對變成增量，原先偏移路徑或增加刀長無法達成目的。
2. 現場已測試調整控制器 `LASER_OFF` 與 `G201` Macro：關隨動後以 ORX 內部命令讓隨動軸回到開隨動前的位置，消除額外偏置，配合 CADCAM 可達到隨動下刀效果。以上為需求提供的背景，尚未在本議題驗證。
3. CADCAM 需新增刀具方向輪廓偏移，並可同時調整既有方向與新增方向；標準圖元也要能使用。

## 現況盤點

1. 「尺寸補償」操作由 [CAMEditor](../../MyCAM/Editor/CAMEditor.cs) 啟動，[PathCompensateDlg](../../MyCAM/Editor/Dialog/PathCompensateDlg.cs) 目前只有一個補償距離輸入；[PathCompensationAction](../../MyCAM/Editor/Action/CAM/PathCompensationAction.cs) 對所選路徑支援預覽、確認、取消與重設，並顯示總補償或不一致。
2. 補償量存於 [CraftData](../../MyCAM/Data/Craft/CraftData.cs) 的 `CompensatedDistance`，並由 [CraftDataDTO](../../MyCAM/FileManager/DataManagerDTO.cs) 儲存與讀取；讀取時現有欄位是必填。新增資料時需評估既有檔案及新舊版本相容性。
3. 一般輪廓在 [ContourCache](../../MyCAM/PathCache/ContourCache.cs) 先以 [ContourOffsetHelper](../../MyCAM/Helper/CAM/ContourOffsetHelper.cs) 根據切線與第一法向量的叉積做補償，之後套用變換及局部編輯，再建立 CAM 點；現有演算法對非封閉路徑不執行補償，失敗時回退原始輪廓。
4. 標準圖元已有尺寸補償，但採獨立的計算流程：[CircleCache](../../MyCAM/PathCache/CircleCache.cs)、[RectangleCache](../../MyCAM/PathCache/RectangleCache.cs)、[PolygonCache](../../MyCAM/PathCache/PolygonCache.cs) 與 [RunwayCache](../../MyCAM/PathCache/RunwayCache.cs) 分別產生補償後的圖元資料；[PathCompensationAction](../../MyCAM/Editor/Action/CAM/PathCompensationAction.cs) 會檢查尺寸下限。
5. [CAMPoint](../../MyCAM/Data/PointData.cs) 的初始刀具方向來自第一法向量，並可反向；[ContourCache](../../MyCAM/PathCache/ContourCache.cs) 後續還會依刀具方向設定計算 `ToolVec`。本議題補償方向固定為法向，不使用 `ToolVec`（DEC-2）。

## 目標

新增法向的輪廓補償，配合四軸 Z 軸隨動下刀；此處所稱刀具方向固定為法向，不使用 `ToolVec`（DEC-2）。

## 範圍

1. 包含封閉路徑的法向補償、與既有尺寸補償同時調整，以及標準圖元支援（DEC-3）。
2. 範圍外：非封閉路徑的法向補償、控制器 Macro 修改；Macro 為外部配合條件（DEC-3、DEC-4）。
3. 相容性：新版讀取缺少刀長補償欄位的舊檔時以零處理；舊版讀取新版檔案不保證保留新增欄位（DEC-8；詳見 Spec.md）。

## 需求

1. REQ-1 對封閉路徑提供法向輪廓補償，可設定補償距離。
2. REQ-2 可同時調整既有尺寸補償與法向補償。
3. REQ-3 標準圖元可使用法向補償。

## 待討論

無。
