# TNDA Ring Battle · Galaxy

一款單人對戰 AI 的 360° 太空球賽。你操控青藍色琉璃拍，沿圓周守住自己的球門。黑洞出現時，把球打進核心就能分三路進攻。換成三角行星後，同一條路線會被斥力推開。

**Unity 2022.3.62f3** · [下載 Galaxy 專案](https://github.com/Remiel0306/TNDA-Ring-Battle/archive/refs/heads/Galaxy.zip) · [主場景](Assets/1.unity) · [更新紀錄](CHANGELOG.md)

![Galaxy 競技場。橙色光圈標示黑洞的吸引範圍，箭頭朝向核心。](Docs/Galaxy/Glass-Arena.png)

## 啟動遊戲

1. 下載上方 ZIP 並解壓縮，或執行以下指令取得 `Galaxy` 分支。
   ```sh
   git clone --branch Galaxy --single-branch https://github.com/Remiel0306/TNDA-Ring-Battle.git TNDA-Galaxy
   ```
2. 在 Unity Hub 選擇 **Add → Add project from disk**，選取直接包含 `Assets`、`Packages` 和 `ProjectSettings` 的資料夾。
3. 使用 Unity **2022.3.62f3** 開啟專案。等套件匯入完成，在 Project 視窗雙擊 `Assets/1.unity`。
4. 按 **Play**，點一下 **Game** 視窗取得輸入焦點。先移動拍子接住白球，熟悉反彈角度。

## 認識雙方

| 玩家 · 青藍琉璃 | AI · 玫紅琉璃 |
| --- | --- |
| ![玩家拍子特寫](Docs/Galaxy/Glass-Player.png) | ![AI 拍子特寫](Docs/Galaxy/Glass-AI.png) |

琉璃拍帶有半透明切面和移動高光。辨認球權時看球的顏色，判斷自轉方向時看球旁的弧形箭頭。

## 怎麼得分

你控制**藍方**，AI 控制**紅方**。拍子碰到球就會自動反彈，球的顏色代表最後擊球的一方。把藍球打進紅門可得 1 分，紅球進藍門則由 AI 得分。白球尚未有球權，碰到球門只會反彈。

多球時只計第一顆進球。得分後，場上與洞內的球都會清空，從中央重新發球。左上角的比分跨回合累計，重新載入場景後歸零。

## 操作

| 輸入 | 效果 |
| --- | --- |
| 移動滑鼠 | 拍子沿圓周追向半透明虛影，每秒最多移動 270°。虛影只提示位置，實體拍子才能接球。 |
| 接球時按左鍵 | 強力擊球。可在接觸前後約 0.2 秒內按下。 |
| 接球時按右鍵 | 精準格擋。判定時間為接觸前後約 0.075 秒，成功時球會變成金黃色。 |
| 凍結時按左鍵 | 依拍子朝向與相對位置發射反擊。等待 3 秒也會自動發射。 |
| 滑鼠模式下按 Esc | 解除游標鎖定。 |
| ← 或 → | 切換至方向鍵模式，按畫面左右方向沿圓周移動，速度為每秒 270°。 |
| ↑ 或 ↓ | 在方向鍵模式觸發強擊，或在凍結時發射反擊。 |

**切回滑鼠**時，先放開左右方向鍵，再點滑鼠左鍵或右鍵。只移動滑鼠不會切換模式。精準格擋需使用滑鼠右鍵。

## 怎麼讀場上的提示

| 畫面提示 | 代表的規則 | 可以怎麼打 |
| --- | --- | --- |
| 橙色光圈、向內箭頭 | 黑洞吸引球，越靠近中心吸力越強。 | 擦過外圈打出曲線，或瞄準中心觸發分裂。 |
| 綠色光圈、向外箭頭 | 三角行星把球向外推，正面撞到核心會彈開。 | 從側面切入力場，讓球繞開防守。 |
| 紅藍球門虛影 | 距離換位還有 3 秒。 | 看藍色虛影準備回防。換位前原球門仍可得分。 |

開場是黑洞，第 10 秒首次切換為三角行星，之後每 20 秒輪替。球門則在第 20、40、60 秒依序換位，交換位置時一起隨機偏轉 ±15°。換位的 1.5 秒內球門不碰撞、不計分。得分不會重設兩個計時器。

**強擊與暈眩**　若敵方強擊仍帶有暈眩效果，普通接球會讓拍子移速降到正常的 35%，持續 1.5 秒。精準格擋可以化解效果。AI 也能強擊或格擋。

## 分裂與旋轉

黑洞模式下，有球權的球進入中央洞後會停留 **0.5 秒**。中心球沿入洞方向射出，兩顆側球分別偏轉 14°，三顆球都繼承原球權。子球可以再次進洞，其他球仍繼續飛行。

場上最多 **5 顆球**，等待出洞的球也占用名額。已有 4 顆時，進洞球直行出洞，只多發射 1 顆側球。已有 5 顆時，只有原球出洞。

發球和剛分裂的球第一次飛離光圈前不受力場影響。切換成三角行星時，已經進洞的球仍會完成分裂。

## 開發入口

| 想調整的項目 | 檔案 |
| --- | --- |
| 拍子操作與限速 | [RingPaddle.cs](Assets/Scripts/RingPaddle.cs) |
| 球門交換與預告 | [RingGoalRotator.cs](Assets/Scripts/RingGoalRotator.cs) |
| 力場與場景 | [RingBlackHole.cs](Assets/Scripts/RingBlackHole.cs)、[Orbit.shader](Assets/Court/Orbit.shader) |
| 球權、技能與分裂 | [RingBall.cs](Assets/Scripts/RingBall.cs)、[RingPillar.cs](Assets/Scripts/RingPillar.cs) |
| 琉璃切面、發光球門與尾流 | [Rail.shader](Assets/Court/Rail.shader)、[RingSpinTrail.cs](Assets/Scripts/RingSpinTrail.cs) |
| AI 與計分 | [RingEnemyPaddle.cs](Assets/Scripts/RingEnemyPaddle.cs)、[RingScore.cs](Assets/Scripts/RingScore.cs) |

調整數值時，先查看主場景物件在 Inspector 中的設定。場景已儲存的數值會優先於腳本預設值。歷次改動見 [CHANGELOG.md](CHANGELOG.md)。
