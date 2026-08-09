# 锻刀大赛 (sts2-swordart)

Slay the Spire 2 mod。统计**储君（Regent）**的锻造与君王之刃战绩，在结算界面给出积分；多人局给出排行榜。

游戏版本：v0.110.1 (`db5d3552`)

---

## 计分规则

### 小局（一场战斗）

只有实际发生战斗的房间计分，普通/精英/Boss 都算。

| 量 | 定义 |
|---|---|
| `F` 最大锻造层数 | 这场战斗里君王之刃伤害值到达过的**峰值**。刃被打出去消失后重新锻造，仍取整场最高点。没锻造过 → 0 |
| `D` 君王之刃伤害 | 这场战斗里君王之刃打出造成的**全部伤害之和**（多段、AOE 全算） |
| `died` | 这场战斗里 HP 归零过。多人下被队友救起来也算 |

```
小局积分 S = (F + D) × (died ? 0.3 : 1)
```

### 全局

```
BestF    = max(所有小局的 F)
BestHit  = max(单次打出君王之刃造成的伤害之和)   ← 一张刃打出去，多段 + AOE 加总算一刀
奖励积分  = (BestF + BestHit) × 10
总积分    = 奖励积分 + ΣS
```

### 口径细节

- **伤害用 `DamageResult.TotalDamage`**（格挡的 + 未格挡的），所以不会因为敌人有护甲就缩水。
  **但 overkill 不计入**：实测中 50 伤害的刃击杀 34 血的敌人，记到的是 34。
  游戏对 `UnblockedDamage` 的注释说不受 HP 影响，实际实现里被 HP 截断了，溢出部分单独记在 `OverkillDamage`。
  想把 overkill 也算进去，在 `BladeDamagePatches.cs` 里改成 `results.TotalDamage + results.OverkillDamage`。
- **小数保留在内部计算**，只在显示时四舍五入到整数。避免每小局取整累积误差。
- **0 分战斗照样计入"战斗场次"**。
- **Replay 之类重复打出**：每次 `CardPlay` 各算一刀。

改数值只需要动 `Code/Scoring/ScoreRules.cs`（`DeathMultiplier` = 0.3、`BonusMultiplier` = 10）。

---

## 生效范围

- **本地玩家是储君**才统计。任何一局（普通/每日/自定义）都自动生效，玩家不用做任何操作。
- **单人**：结算界面显示总分 + 三项纪录。
- **多人**：结算界面显示排行榜，按总分从高到低。只有储君玩家上榜；非储君队友看得到榜，只是榜上没有自己。

---

## 实现要点

```
Code/
├── Scoring/        纯计分逻辑，不依赖游戏 API
│   ├── ScoreRules.cs      计分常量
│   ├── CombatRecord.cs    一场战斗的不可变记录
│   └── RunScore.cs        整局成绩（不可变，每场战斗产生新实例）
├── Tracking/
│   ├── ScoreTracker.cs    运行时状态机
│   └── TrackerRegistry.cs 按 run 绑定 + 读写存档
├── Patches/        Harmony 接入点，全部包了异常护栏
├── Net/            多人成绩交换
├── Persistence/    sidecar 存档
└── Ui/             结算界面的分数行
```

### Harmony 接入点

零侵入：只 Postfix/Prefix 游戏的 `Hook` 静态方法，不往玩家身上塞任何遗物或修正器。

| Patch | 目标 | 作用 |
|---|---|---|
| `BeforeCombatStartPatch` | `Hook.BeforeCombatStart` | 绑定 tracker，开一个新小局 |
| `ForgePatch` | `Hook.AfterForge` | 读君王之刃当前伤害，取峰值 |
| `BladeDamageGivenPatch` | `Hook.AfterDamageGiven` | 累加君王之刃伤害（按 `cardSource` 识别） |
| `BladeCardPlayedPatch` | `Hook.AfterCardPlayed` | 一张刃打完，合成"一刀"并刷新纪录 |
| `PlayerDownedPatch` | `Hook.AfterCurrentHpChanged` | HP 归零 → 本场打三折 |
| `AfterCombatEndPatch` | `Hook.AfterCombatEnd` | 沉淀本场记录并落盘 |
| `GameOverScreenPatch` | `NGameOverScreen.AnimateScoreLines` | 追加分数行 |

结算界面复用游戏自己的 `NScoreLine`，所以样式和动画跟原生一致。

### 存档

成绩写在游戏存档目录的 `swordart/{seed}_{netId}.txt`，**不碰游戏自己的存档**——卸载 mod 后这些文件只是无人读取的垃圾，不会让存档读不出来。断点续局能接着累计。结算完自动删除。

### 多人同步

每个客户端只统计自己（`LocalContext.IsMe`），结算时通过自定义 `SwordArtScoreMessage` 广播，等最多 2 秒收齐队友的成绩再出榜。收不齐不阻塞，有几个算几个。

---

---

## 测试

```bash
dotnet test Tests/SwordArt.Tests.csproj
```

17 个用例覆盖计分口径：峰值锻造、一刀聚合（多段 + AOE）、小局累加、倒地打折、倒地标记不串场、
强行中断兜底、零分战斗计入场次、存档恢复后纪录不丢、总分公式、不可变语义。

测试项目只链接 `Code/Scoring/` 和 `ScoreTracker.cs`，不需要 `sts2.dll`，所以脱离游戏也能跑。

## 验证状态

已验证：
- [x] 编译 0 错误 0 警告
- [x] 游戏能加载，`Harmony.PatchAll()` 未抛异常 —— 说明 7 个 patch 的目标方法签名全部匹配 v0.110.1
- [x] 计分逻辑单测全绿（17/17）

待实机：
- [ ] 单人局结算面板显示正确
- [ ] 多人局排行榜。**风险点**：自定义 `INetMessage` 是否需要额外注册类型 ID，文档没说明，未实机确认。单人不受影响
- [ ] 断点续局后成绩能接上
- [ ] 倒地打折在多人复活场景下的判定

> 注：MCP 自带的 bridge mod（`test_mod`）对 v0.110.1 已过时（`CombatManager.IsPlayPhase`、
> `MerchantRoom.Inventory` 等 17 处 API 已移除），编译不过，所以自动 playtest 暂时不可用。
