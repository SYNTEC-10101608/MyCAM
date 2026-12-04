# AUTO-23084 [五軸切CAM] 刀長方向輪廓補償

| 項目 | 內容 |
| --- | --- |
| 類型 | 功能 |
| 分支 | `AUTO-23084_f_ToolDirectionContourOffset` |
| 分支起點 | `ca76390a`（`origin/master`，`V0_49_0-4-gca76390a`；同步後） |
| 級別 | L（DEC-1） |
| 狀態 | final review 通過 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍與需求 |
| [Spec.md](Spec.md) | 操作、實作及相容性規格 |
| [TestPlan.md](TestPlan.md) | 測試規劃與執行結果 |
| [Implementation.md](Implementation.md) | 實作架構與步驟 |
| [Discussion.md](Discussion.md) | 討論決策 |
| [Review.md](Review.md) | Review 回合與處置 |
| [FollowUp.md](FollowUp.md) | OpenGL 既有訊息的後續追查 |

## 交接

1. 目前狀態：SPEC-7 與實作、測試規劃補充已審查通過；接點去重方向已修正並驗證（REV-9）；REV-8 依 DEC-27 採人工確認，保留快取回退；final review 已通過。
2. 下一步：由人決定是否送 MR；尚未 push 或建立 MR。
3. 注意：輸出 NC 前須人工逐條以零增量確認補償設定；若警告，先調整並核對路徑。此流程不會自動阻止 NC 輸出。主視窗關閉後的 OpenGL 訊息在議題起點亦可重現，已交 [FollowUp.md](FollowUp.md) 後續追查；Release 自動測試使用 Debug 的 `PostTool.dll`，詳見 [TestPlan.md](TestPlan.md)。

## 待討論

無。

## DoD

1. [x] 每個 REQ 有 SPEC、每個 SPEC 有 TEST。
2. [x] 輸入與輸出的相容性異動已寫明；沒有異動寫「無」。
3. [x] `TestPlan.md` 附最終執行結果。
4. [x] 每個 STEP 可追溯到 commit。
5. [x] Review 門檻通過。
6. [x] Review 報告寫入 `Review.md`，「必修」全部已修正。
7. [x] 範圍外項目依需要寫入 `FollowUp.md`。
8. [x] Release note 寫入本文件。
9. [x] 各確認點分別經人確認。
10. [x] 長期有效的結論已提升到指引規範；本議題未新增通用規則。

## Release Note

1. 新增 刀長補償，支援閉合路徑與標準圖元，並可與尺寸補償分別設定。
2. 修改 選取包含非封閉路徑時停用輪廓補償操作；非封閉輪廓原本可設定尺寸補償值，但路徑不會偏移。
3. 修改 尺寸補償後進行刀長補償時保留去重接點的兩側方向，避免接點資料不完整造成路徑結果差異。
