---
name: issue
description: 處理議題的各階段時使用：開議題、需求討論、規格、測試與實作規劃、施工、測試驗證、自我 review。使用者說「開議題」、「開始議題」、「繼續議題」、「進入下一階段」、「開始施工」，或要開始處理新的 bug、功能時觸發。
---


依[議題流程](../../../.github/workflow/issue.md)第 1 節的階段進行；每步寫做第幾階段、要讀的規範與停點，階段的內容與規則以議題流程為準。接手進行中的議題時，先讀議題 `README.md` 的交接一節，從對應的步驟繼續；依舊結構建立的議題，依其 `README.md` 的文件索引找對應的檔案。任何階段要建立 worktree 時，先讀 [Git 流程](../../../.github/workflow/git.md)第 5 節與[工作目錄](../../../.github/setup/workspace.md)，再回到原本的階段。

1. **階段 1 建立議題**：讀 [Git 流程](../../../.github/workflow/git.md)第 2 節（使用 worktree 時另讀第 5 節）、[議題文件](../../../.github/docs/issue.md)第 1、6 節、議題流程第 5 節（README 的 DoD）；新工作目錄的環境準備讀[工作目錄](../../../.github/setup/workspace.md)。
2. **階段 2 需求討論**：讀議題文件第 2、3 節；讀議題流程第 2 節第 5 項（指引提升）。
3. **階段 3 規格制訂**：讀議題文件第 3 節。
4. **階段 4 規格審查**：停下，請人審查 `Spec.md`，待討論列在對話中；依議題流程第 2 節第 1 項，人明確表示「審查通過」才繼續。
5. **階段 5 測試規劃**：讀議題文件第 3.3、3.4 節與[檢查與測試](../../../.github/coding/testing.md)第 3 節。
6. **階段 6 實作規劃**：讀議題文件第 3.3、3.4 節。
7. **階段 7 規劃審查**：停下，請人審查 `Plan.md`，條件同第 4 步；通過後提議以 [handoff](../handoff/SKILL.md) 交接。
8. **階段 8 程式實作**：讀議題流程第 3 節；每次修改檔案前查[規範表](../../../.github/coding/rules-by-file.md)；遇到常駐重點對象清單的項目而文件沒有共識時停下。
9. **階段 9 測試驗證**：以 diff 查[檢查表](../../../.github/coding/testing.md#1-檢查表)，執行 `Plan.md` 的每個 TEST；要改前段文件時讀議題流程第 4 節。
10. **階段 10 自我 review**：使用 [review](../review/SKILL.md) 自己 review，在 `README.md` 勾選 DoD；使用 [release-note](../release-note/SKILL.md) 寫草稿。
11. **交給人**：回報完成並列出人工接手的待辦，停下等人進行 final review（階段 11）。
