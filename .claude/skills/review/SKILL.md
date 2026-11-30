---
name: review
description: 執行 review 或委託另一個 AI 工具 review 時使用。使用者說「review」、「做 review」、「檢查這次修改」、「委託 review」、「委託 AI Tools Review」、「請另一個 AI review」、「另啟 Copilot CLI review」，或議題進入自我 review、final review 時觸發。
---

Review 的內容、報告格式與處置規則見 [Review 規範](../../../.github/workflow/review.md)。

1. **分流**：
   1. 說法含「委託」、「另一個 AI」，或指定其他工具或模型（如 Copilot CLI）時，依 [delegate.md](delegate.md) 委託，不執行以下步驟。
   2. 其他說法（如「review」、「檢查這次修改」）自己 review，從第 2 步繼續。
   3. 無法判斷時先問人要自己 review 還是委託。
2. **確認範圍**：比對基準為議題分支的起點（議題 `README.md`），受審為目前 HEAD；先讀 `Review.md` 的索引與前面的回合、`Discussion.md` 的索引，已處置的發現不重提。
3. **六段檢查**：依 Review 規範第 1 節依序進行；門檻段以 diff 查[檢查表](../../../.github/coding/testing.md#1-檢查表)並執行必跑檢查，規範段以 diff 查[規範表](../../../.github/coding/rules-by-file.md)比對。
4. **寫報告**：依 Review 規範第 2 節在 `Review.md` 新增一回合，並更新開頭的索引。
5. **處置**：依 Review 規範第 3 節；需要人決定的發現列在對話中，其他可先修正並寫「已修正（待人確認）」，修正的 commit 標示 `(REV-n)`。
6. **再確認**：修正後回到第 3 步的門檻段，直到沒有未處置的「必修」。
