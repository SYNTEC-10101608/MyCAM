# AUTO-23307 規範指引的初版痛點修正

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 分支起點 | `e7e0601f`（0.49.0） |
| 類型 | feature（分級取消，見 DEC-15.7） |
| 狀態 | 規劃審查：Plan.md 初稿完成（2026-11-30），待人審查 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 規格（SPEC）：目標目錄、檔案去向、各規範檔的決策重點、相容性異動 |
| [Plan.md](Plan.md) | 規劃：測試（TEST）與實作（STEP） |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：規劃審查。規格審查已通過（2026-11-30，DEC-31）；`Plan.md` 完成（TEST-1～TEST-18、STEP-1～STEP-14）。規劃討論已決定：UICheck 訊息與 `.editorconfig` 註解（DEC-33）、主文件骨架範本（DEC-34）、長期性測試先列與 TEST 重排（DEC-35）、長期檢查工具 `Tools/GuidelineCheck/`（DEC-36，回溯 Goal 3.1、SPEC-18、SPEC-20、SPEC-27，新增 SPEC-29）、同層引用以不循環判斷（DEC-37）、編號排序規則（DEC-38，回溯 SPEC-16）；尚待人通讀並明確表示「審查通過」。決策見 [Discussion.md](Discussion.md) DEC-1～DEC-38。
2. 下一步：人審查 `Plan.md`；通過後建議切換 session（DEC-23），從 STEP-1 開始施工。
3. 注意：
   1. 現行 `.github/` 指引與 DEC 衝突時以 DEC 為準（例如分級已取消、`SESSION.md` 改為本節）。
   2. 已修改的指引：`team/env-ai-tools.md`（VS 18.12）、`project/env-build.md`（v143）；其餘指引尚未動。
   3. Worktree 資料夾與 Remote Control host 名稱仍為舊分支名 `AUTO-23307_f_AICollabProcess_2nd`（DEC-1）。
   4. 新增或修改的 `.md` 在工作目錄維持 CRLF（`.editorconfig`）。

## 待討論

1. 部署流程規範：架構已預留位置（DEC-5.9），於本議題後段補上（Goal REQ-11）。

## DoD

1. [ ] 依新流程的 DoD（DEC-18）逐項列出

## Release Note
