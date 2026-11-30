---
name: release-note
description: 產出議題的 release note 與 merge log（MR 描述）時使用。使用者說「產出 release note」、「寫 MR 描述」、「準備送 MR」時觸發。
---

Release note 與 merge log 的規則見 [Git 流程](../../../.github/workflow/git.md)第 4 節。

1. **整理內容**：讀議題 `README.md`、主文件的目標與相容性異動，以及議題分支的 diff，列出團隊與 QA 需要知道的處理。
2. **寫 release note**：依 Git 流程第 4.1 節寫入議題 `README.md` 的 Release Note 一節；自我 review 時寫草稿，final review 後定稿。
3. **組 merge log**：準備送 MR 時，依第 4.2 節由 release note 組成 MR 描述，列在對話中供人送 MR，不另存於議題文件；有相容性異動時在 MR 說明附上影響與處理方式。
4. **Push**：需要 push 時，先詢問 remote 與分支（Git 流程第 1 節第 4 項）。
