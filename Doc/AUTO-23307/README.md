# AUTO-23307 規範指引的初版痛點修正

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 分支起點 | `e7e0601f`（0.49.0） |
| 類型 | feature（分級取消，見 DEC-15.7） |
| 狀態 | 規格審查：Spec.md 初稿完成，待人審查 |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Spec.md](Spec.md) | 規格（SPEC）：目標目錄、檔案去向、各規範檔的決策重點、相容性異動 |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：規格審查。`Goal.md` 定案（REQ-1～REQ-11），`Spec.md` 初稿完成（SPEC-1～SPEC-28），待人審查；決策見 [Discussion.md](Discussion.md) DEC-1～DEC-26。
2. 下一步：規格審查通過後撰寫 `Plan.md`（測試與實作兩節，DEC-20.8），進入規劃審查。本議題本身即為新寫法（DEC-20：主文件自足、只寫重點、引用附簡述、需人工確認標在項目旁）的第一次試跑。
3. 注意：
   1. 現行 `.github/` 指引與 DEC 衝突時以 DEC 為準（例如分級已取消、`SESSION.md` 改為本節）。
   2. 已修改的指引：`team/env-ai-tools.md`（VS 18.12）、`project/env-build.md`（v143）；其餘指引尚未動。
   3. Worktree 資料夾與 Remote Control host 名稱仍為舊分支名 `AUTO-23307_f_AICollabProcess_2nd`（DEC-1）。
   4. 新增或修改的 `.md` 在工作目錄維持 CRLF（`.editorconfig`）。

## 待討論

1. 部署流程規範：架構已預留位置（DEC-5.9），於本議題後段補上（Goal REQ-11）。
2. 流程主體的位置（Spec SPEC-10）：建議階段、分工、回溯、DoD 寫在 `workflow/issue.md`，`issue` skill 只寫步驟並引用，因為 DoD 與回溯也被 `review`、`handoff` 引用；另一選項是全部寫在 `issue` skill，觸發後一份讀完，但其他 skill 要反向引用 skill 檔。
3. 「怎樣算測過」（Spec SPEC-21）：建議以「檢查表的必跑檢查全過，且每個 TEST 都有最終結果」為定義，每條 SPEC 至少一個 TEST；另一選項是只要求檢查表通過，較輕，但 SPEC 是否被驗證就沒有保證。

## DoD

1. [ ] 依新流程的 DoD（DEC-18）逐項列出

## Release Note
