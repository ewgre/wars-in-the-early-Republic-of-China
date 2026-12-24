---
name: verify
description: 改完民國亂世的程式或模型後，建置、跑自動測試、看截圖，確認真的沒壞再推上去。
---

1. 建置：`& .\build_and_test.ps1 -Dir .\Build_hd3 -SkipTest`，要看到 `errors=0`。不要動 `Build_hd2`。
2. 跑相關測試：`& .\tools\rt.ps1 -Parts 'guide,ladder' -Max 3`。每個都要 `fail=0 errors=0`。
3. 幀率測試（`a`、`e`）用 `-Max 1` 單獨跑，同時跑會互搶效能而誤報。
4. 打開 `Build_hd3\test\*.png` 用眼睛看，不能只看數字。
5. 有新句子：加進 `tools/lang/t/extra.txt`，跑 `python build.py`，錯誤要是 0。
6. 推送前檢查暫存的檔案：不能有 `HD2/`、`hd2_` 開頭的高階素材，也不能有個人路徑或信箱。