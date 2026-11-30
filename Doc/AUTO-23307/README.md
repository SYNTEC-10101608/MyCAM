# AUTO-23307 規範指引的初版痛點修正

| 項目 | 內容 |
| --- | --- |
| 分支 | `AUTO-23307_f_GuidelinePainPointFix` |
| 分支起點 | `e7e0601f`（0.49.0） |
| 類型 | feature（分級取消，見 DEC-15.7） |
| 狀態 | 規格制訂：Goal.md 定案，撰寫 Spec.md |

## 文件

| 文件 | 內容 |
| --- | --- |
| [Goal.md](Goal.md) | 現況盤點、目標、範圍、需求（REQ） |
| [Discussion.md](Discussion.md) | 討論決策（DEC） |
| [FollowUp.md](FollowUp.md) | 後續處理（TODO） |

## 交接

1. 目前階段：`Goal.md` 定案（REQ-1～REQ-11）；決策見 [Discussion.md](Discussion.md) DEC-1～DEC-26。
2. 下一步：依新流程（DEC-15）與新寫法（DEC-20：主文件自足、只寫重點、引用附簡述、需人工確認標在項目旁）撰寫 `Spec.md` 進入規格審查。本議題本身即為新寫法的第一次試跑。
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
