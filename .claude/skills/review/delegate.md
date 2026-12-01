# 委託 review

委託另一個 AI 工具或模型 review 的步驟；要不要委託由人決定。Review 的內容、報告格式與處置規則仍依 [Review 規範](../../../.github/workflow/review.md)。

## 1. 角色

1. 施工方：施工並與人對話的 AI；準備請求、啟動 reviewer、分析結果，在人決定後填處置、修正與 commit。
2. Reviewer：受委託的 AI 工具；只依請求檔在報告檔新增一回合，不填處置、不改其他檔案、不 commit。
3. 人：決定是否委託、reviewer 的模型與推理強度、每項發現的處置、是否再開一回合。

## 2. 步驟

1. **選模型**：施工方列出 reviewer 工具可用的模型、費用等級與各模型支援的推理強度，並提出建議：與施工方不同家族、可用的最高等級；由人決定。
2. **寫請求檔**：施工方提交待審的修改，在工作目錄根目錄依 [request-template.md](request-template.md) 寫 `REVIEW-REQUEST.md`（由 `.gitignore` 排除）。請求檔寫明 reviewer 規則，reviewer 不需要讀本文件。
3. **啟動 reviewer**：以 Copilot 的模型 review 時（含在 VS Copilot 中選用的模型），一律由施工方以 [Invoke-CopilotReview.ps1](Invoke-CopilotReview.ps1) 在工作目錄（主 checkout 或 worktree）背景執行，不請人在 IDE 中啟動；CLI 的安裝與登入見 [Copilot CLI](../../../.github/tools/copilot-cli.md)。其他工具由人在該工具中輸入「依 `REVIEW-REQUEST.md` 做 review」。
   1. `-ListModels`：列出可用的模型、費用等級與各模型支援的推理強度，用於第 1 步。
   2. `-Model <模型> -Effort <推理強度>`：依 `REVIEW-REQUEST.md` 執行 review，結束後列出工作樹的異動與請求檔狀態；HEAD 或分支變動、或狀態不是 `狀態：完成` 時回傳失敗。
   3. 腳本以全部允許的權限（`--allow-all`）執行，避免中途一再詢問；限制只靠請求檔的 reviewer 規則，所以結束後必須確認異動只有報告檔與請求檔。
   4. 腳本會先清除 VS Copilot 傳下來的 `COPILOT_HOME` 等環境變數，所以 VS Copilot 也能當施工方委託。
4. **分析**：Reviewer 完成後，施工方先確認 HEAD 與分支沒變、工作樹只改了報告檔與請求檔，再逐項分析：同意、不同意（附理由）、需要人決定；需要人決定的依常駐協作原則「回覆人時」列在對話中。
5. **處置**：人決定後，施工方依 Review 規範第 3 節填處置、修正並 commit，更新 `Review.md` 開頭的索引。

## 3. 回合與終止

1. 第一回合審整個議題分支；之後只審上一回合受審 HEAD 之後的修改（增量回合）。
2. 增量回合沒有「必修」就結束，要再跑由人決定：reviewer 每回合都會挑上一回合修正的措辭，不設終點就停不下來。
3. 前回合的處置是人決定的結論：與既有 `DEC` 或「不修正」衝突的發現，只能列「提問」並附新理由。
