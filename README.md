# TNDA Ring Battle ｜ main

在圓形競技場裡，用強擊迫使 AI 減速，或利用黑洞和四個旋轉彈板改變球路。球門開始閃爍時，準備到場地另一側防守。

**單人對戰 AI** · Unity **2022.3.9f1** · 滑鼠或方向鍵 · [下載此分支 ZIP](https://github.com/Remiel0306/TNDA-Ring-Battle/archive/refs/heads/main.zip)

想試玩移除四個彈板、拍子速度提高至每秒 270° 的版本，請切換到 [phase-1](https://github.com/Remiel0306/TNDA-Ring-Battle/tree/phase-1)。

## 開始遊戲

1. 解壓縮上方 ZIP，或用 Git 下載這個分支。
   ```sh
   git clone --branch main https://github.com/Remiel0306/TNDA-Ring-Battle.git TNDA-Ring-Battle-main
   ```
2. 在 Unity Hub 選擇 **Add → Add project from disk**，選取直接包含 `Assets`、`Packages` 和 `ProjectSettings` 的資料夾。
3. 使用 Unity **2022.3.9f1** 開啟專案。等套件匯入完成，在 Project 視窗雙擊 [Assets/1.unity](Assets/1.unity)。
4. 按下 **Play**，點一下 **Game** 視窗取得輸入焦點。開球後，先用藍色拍子接住白球。

> 兩個分支的 Unity 版本不同。若要交替試玩，建議分別下載到不同資料夾，避免編輯器改寫另一個版本的設定。

## 怎麼得分

你控制**藍方**，AI 控制**紅方**。拍子碰到球就會自動反彈，球的顏色代表最後擊球的一方。把藍球打進紅門可得 1 分，紅球進藍門則由 AI 得分。白球尚未有球權，碰到球門只會反彈。

多球時只計第一顆進球。得分後，場上與洞內的球都會清空，從中央重新發球。左上角的比分跨回合累計，重新載入場景後歸零。

## 操作

| 輸入 | 效果 |
| --- | --- |
| 移動滑鼠 | 拍子沿圓周追向半透明虛影，每秒最多移動 240°。虛影只提示位置，實體拍子才能接球。 |
| 接球時按左鍵 | 強力擊球。可在接觸前後約 0.2 秒內按下。 |
| 接球時按右鍵 | 精準格擋。判定時間為接觸前後約 0.075 秒，成功時球會變成金黃色。 |
| 凍結時按左鍵 | 依拍子朝向與相對位置發射反擊。等待 3 秒也會自動發射。 |
| 滑鼠模式下按 Esc | 解除游標鎖定。 |
| ← 或 → | 切換至方向鍵模式，按畫面左右方向沿圓周移動，速度為每秒 220°。 |
| ↑ 或 ↓ | 在方向鍵模式觸發強擊，或在凍結時發射反擊。 |

**切回滑鼠**時，先放開左右方向鍵，再點滑鼠左鍵或右鍵。只移動滑鼠不會切換模式。精準格擋需使用滑鼠右鍵。

## 球門與場地機關

- **球門交換**｜每 15 秒，雙方球門交換角度，再一起隨機順時針或逆時針偏轉 15°。交換前 2 秒球門會閃爍。看到閃爍時，先看對方球門的位置，預判自己的防守區。
- **強擊與暈眩**｜接到仍有暈眩效果的敵方強擊時，精準格擋可以化解效果。若未成功格擋，拍子移速會降到正常的 35%，持續 1.5 秒。AI 也能強擊或格擋。
- **四個旋轉彈板**｜接觸面與球的移動方向一致時加速，反向時減速。碰撞也會改變球的旋轉。
- **中央黑洞**｜越靠近中心，球路偏轉與自旋變化越明顯。球穿過引力區並正常離開時，速度會變成入區時的 1.25 倍。若觸發分裂，則依下方的出洞規則處理。

## 分裂與旋轉

有球權的球進入中央洞後會停留 **0.5 秒**。中心球沿入洞方向射出，兩顆側球分別偏轉 14°，三顆球都繼承原球權。子球可以再次進洞，其他球仍繼續飛行。

場上最多 **5 顆球**，等待出洞的球也占用名額。已有 4 顆時，進洞球直行出洞，只多發射 1 顆側球。已有 5 顆時，只有原球出洞。

觀察球後方的尾流可以看出移動軌跡。球旁弧形箭頭表示自轉方向，停止自轉時箭頭消失。

## 開發入口

| 想調整的項目 | 檔案 |
| --- | --- |
| 拍子操作與限速 | [RingPaddle.cs](Assets/Scripts/RingPaddle.cs) |
| 球門交換與閃爍 | [RingGoalRotator.cs](Assets/Scripts/RingGoalRotator.cs) |
| 引力與彈板 | [RingBlackHole.cs](Assets/Scripts/RingBlackHole.cs)、[RingRotor.cs](Assets/Scripts/RingRotor.cs) |
| 球權、技能與分裂 | [RingBall.cs](Assets/Scripts/RingBall.cs)、[RingPillar.cs](Assets/Scripts/RingPillar.cs) |
| AI 與計分 | [RingEnemyPaddle.cs](Assets/Scripts/RingEnemyPaddle.cs)、[RingScore.cs](Assets/Scripts/RingScore.cs) |

調整數值時，先查看主場景物件在 Inspector 中的設定。場景已儲存的數值會優先於腳本預設值。歷次改動見 [CHANGELOG.md](CHANGELOG.md)。
