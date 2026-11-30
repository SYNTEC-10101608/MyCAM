---
name: issue
description: 處理議題的各階段時使用：開議題、需求討論、規格、測試與實作規劃、施工、測試驗證、自我 review。使用者說「開議題」、「開始議題」、「繼續議題」、「進入下一階段」、「開始施工」，或要開始處理新的 bug、功能時觸發。
---

議題的階段、審查點與 DoD 見[議題流程](../../../.github/workflow/issue.md)；以下每步對應一個或數個階段。接手進行中的議題時，先讀議題 `README.md` 的交接一節，從對應的步驟繼續。

1. **建立議題**：依 [Git 流程](../../../.github/workflow/git.md)第 2 節開分支；依[議題文件](../../../.github/docs/issue.md)第 1 節建立資料夾，依第 6 節建立 `README.md`。
2. **需求討論**：盤點現況，依議題文件第 2、3 節寫 `Goal.md`（bug 寫 `Bug.md` 的問題現象與重現方式）；涉及常駐重點對象清單的項目主動編列並標記；依議題流程第 2 節第 5 項決定要提升到指引的結論。
3. **規格制訂**：依議題文件第 3 節寫 `Spec.md`（bug 寫 `Bug.md` 的問題原因與修正方式的 SPEC），含相容性異動。
4. **規格審查**：停下，請人審查 `Spec.md`，待討論列在對話中；人明確表示「審查通過」才進入下一步（議題流程第 2 節第 1 項）。
5. **測試規劃**：依議題文件第 3.4 節與[檢查與測試](../../../.github/coding/testing.md)第 3 節寫 `Plan.md` 的測試。
6. **實作規劃**：寫 `Plan.md` 的實作，STEP 依施工順序排列。
7. **規劃審查**：停下，同第 4 步；通過後提議以 [handoff](../handoff/SKILL.md) 交接再開始施工。
8. **程式實作**：依議題流程第 3 節逐個 STEP 施工，每個 STEP 一個 commit（Git 流程第 3 節）：
   1. 修改檔案前以[規範表](../../../.github/coding/rules-by-file.md)查出要讀的規範。
   2. 遇到重點對象清單的項目而文件沒有共識時煞車，依清單下的煞車後處理。
9. **測試驗證**：以 diff 查[檢查表](../../../.github/coding/testing.md#1-檢查表)跑必跑檢查，執行 `Plan.md` 的每個 TEST，最終結果寫入執行結果；未通過時修正後重跑，需要改前段文件時依議題流程第 4 節回溯。
10. **自我 review**：依 [review](../review/SKILL.md) 自己 review；在 `README.md` 勾選 DoD 自我 review 組（議題流程第 5.1 節），以 [release-note](../release-note/SKILL.md) 寫好 release note 草稿。
11. **交給人 final review**：回報完成，列出需要人工接手的待辦，停下等人進行 final review。
