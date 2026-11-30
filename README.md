# WhatIsBox

一款基于 Unity 开发的 **Baba Is You** 风格规则推箱子游戏。棋盘上的文字块组成规则（如 `BABA IS YOU`、`WALL IS STOP`），玩家通过推动文字块改变规则，从而改变游戏世界的行为。

## 目录

- [项目概述](#项目概述)
- [编辑器工具](#编辑器工具)
- [项目结构](#项目结构)
- [核心架构](#核心架构)
- [游戏流程](#游戏流程)
- [系统详解](#系统详解)
  - [规则系统](#规则系统)
  - [移动系统](#移动系统)
  - [实体与特性系统](#实体与特性系统)
  - [撤回系统](#撤回系统)
  - [管理器与基础设施](#管理器与基础设施)

---

## 项目概述

一款基于 Unity 开发的 **Baba Is You** 风格规则推箱子游戏。棋盘上的文字块组成规则（如 `BABA IS YOU`、`WALL IS STOP`），玩家通过推动文字块改变规则，从而改变游戏世界的行为。

**项目定位**：侧重可拓展性，具备完整的数据管理、存档系统、编辑器工具链，而非仅展示核心玩法的 demo。

![image](image.png)

---

## 编辑器工具

本项目配备完整的编辑器工具链，支撑配置驱动的开发流程：

| 编辑器 | 菜单路径 | 功能 | 文档 |
|--------|----------|------|------|
| 美术资产导入 | Tools/美术资产导入 | 外部 PNG 批量导入，自动创建动画/控制器/配置 | [快速上手](https://my.feishu.cn/wiki/WoJZwEpTximW6VkBdTQcuskon7b?from=from_copylink) |
| 物品编辑器 | Tools/物品编辑器 | 树形编辑所有 EntityRoleConfig，按分类浏览与创建 | [快速上手](https://my.feishu.cn/wiki/HW6mwSjPmiynBnkiWpIcGuYWn3b?from=from_copylink) |
| 关卡编辑器 | Tools/关卡/关卡编辑器 | 可视化网格编辑、拖拽绘制、BFS填充、撤回/重做、规则预览、关卡体检与一键试玩 | [使用文档](https://my.feishu.cn/wiki/Si9Vw61gOi1lkRkgoNBczdX0nfg?from=from_copylink) |
| 关卡映射工具 | Tools/关卡/实体关卡映射编辑器 | LEVEL 特性映射 + 关卡前置条件配置 | [使用文档](https://my.feishu.cn/wiki/RRevwiwS9ieEijkqIaFcuvsJnsg?from=from_copylink) |
| 第2章关卡生成器 | Tools/关卡/生成第2章进阶关卡(10-15) | 批量生成第2章选关枢纽(300020)与6个进阶机制谜题(300021~300026) | — |

---

## 操作说明

| 按键 | 功能 |
|------|------|
| `WASD` / `方向键` | 移动（支持长按平滑连发） |
| `Space` | 原地等待一回合（推进 `MOVE` / `SHIFT` / `FALL` / `MORE` / `MAKE`） |
| `Z` | 无限撤回（支持长按连续撤回，且可撤回 `R` 键重置！） |
| `R` | 快速重置当前关卡（自动压入撤回栈，防误触） |
| `Tab` | 展开 / 折叠右上角「当前生效规则」彩色面板 |
| `Esc` | 打开 / 关闭暂停与系统设置菜单（BGM/SFX 音量、网格开关、通关进度、快速回枢纽） |

---

## 关卡内容

- **第1章（枢纽 `300001`）**：`level 1 ~ 9` + `EX-1`、`EX-2` + 感谢游玩关卡，并在右侧新增**月亮传送门（MOON）**直通第2章。
- **第2章 - 进阶法则（枢纽 `300020`）**：6 个展示进阶规则体系的全新谜题（均通过自动化求解脚本实测通关）：
  - `level - 10 否定的艺术`（`NOT` 否定覆盖 + `HOT/MELT`）
  - `level - 11 牵引解锁`（`PULL` 死胡同牵引 + `OPEN/SHUT` 开锁）
  - `level - 12 移形换影`（`TELE` 跨墙传送门 + `SWAP` 互换身位）
  - `level - 13 凌波微步`（`FLOAT` 悬浮分层与 `SINK` 隔离）
  - `level - 14 条件法则`（`ON` 条件规则动态求值）
  - `level - 15 万物皆言`（`MAKE` 生成实体 + `WORD` 自身化身为文字）

---

## 自动化测试

项目内置 Unity EditMode 自动化测试套件（`Assets/Tests/Editor/`），涵盖 24 项规则解析、核心机制模拟、全关卡配置完整性校验以及第2章全部 6 个新关卡的真实按键通关验证：
- 在 Unity 中打开 `Window -> General -> Test Runner -> EditMode -> Run All` 即可一键运行。

---

## 项目结构

```
Assets/
├── Arts/                              # 美术资源（动画、音频、图标、预制体）
├── GamePlay/                          # 游戏玩法逻辑
│   ├── Entity/                        # 实体系统（EmptyEntityBase、EntityRoleConfig、EntityVisual）
│   ├── Feature/                       # 特性系统（Feature_You、Feature_Win、Feature_Stop ...）
│   ├── Map/                           # 地图/关卡（LevelConfig、MapCellConfig）
│   ├── Move/                          # 移动系统（MoveSystem、MoveDirection、EntityMoveAnimator）
│   ├── Rule/                          # 规则系统（Rule、RuleEngine、RuleApplier、TextBlockParseTools）
│   └── Undo/                          # 撤回系统（UndoManager）
├── Scenes/                            # 场景（awake、GameScene、MainScene）
├── Script/                            # 管理器与编辑器
│   ├── Manager/                       # 管理器（MainManager、GridManager、LevelManager、SaveManager ...）
│   └── Editor/                        # 编辑器工具（资产导入器、配置生成器）
├── Settings/                          # 配置数据 SO（EntityRoleConfig、LevelConfig、EntityLevelConfig）
├── Tools/                             # 工具（序列化、事件、Addressable、字符串）
└── Shaders/                           # Shader（CircleWipe 过场擦除）
```

---

## 核心架构

```
┌──────────────────────────────────────────────────────────────┐
│                     MainManager (Mono)                        │
│   MainManagerCore (纯逻辑) → 读取SO → 加载存档 → 跳转场景    │
└──────────────────────────┬───────────────────────────────────┘
                           │
                           ▼
┌──────────────────────────────────────────────────────────────┐
│                MainManager_InGame (游戏内核心)                 │
│   玩家输入 (WASD/Z/R) → 分发至 MoveSystem                    │
└──────────────────────────┬───────────────────────────────────┘
                           │ HandlePlayerInput
                           ▼
┌──────────────────────────────────────────────────────────────┐
│                    MoveSystem (移动核心)                       │
│   推推链计算 → SWAP交换 → PULL跟随 → 交互判定                 │
│   STOP/PUSH/FLOAT  |  WIN/DEFEAT  |  HOT+MELT  |  SINK      │
└──────────────────────────┬───────────────────────────────────┘
                           │ 文字块移动时触发
                           ▼
┌──────────────────────────────────────────────────────────────┐
│                   RuleEngine (规则引擎)                        │
│   文字链扫描(横+纵) → 规则Diff比对 → 规则查询                 │
└──────────────────────────┬───────────────────────────────────┘
                           │ OnRuleChanged
                           ▼
┌──────────────────────────────────────────────────────────────┐
│                 RuleApplier (规则应用器)                       │
│   属性规则 → 挂载/卸载 Feature  |  变换规则 → 新建+销毁实体   │
└──────────────────────────┬───────────────────────────────────┘
                           │
                           ▼
┌──────────────────────────────────────────────────────────────┐
│           EmptyEntityBase (实体壳) + Feature 系统              │
│   SelfRoleConfig | SelfTagManager | SelfVisual | SelfEventCenter│
│   Feature_You | Feature_Win | Feature_Stop | Feature_Push ... │
└────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│            GridManager (格子地图) + LevelManager (关卡)        │
│   坐标-实体映射 | 碰撞查询 | 相机适配 | 关卡生命周期           │
└──────────────────────────────────────────────────────────────┘
```

> **说明**：`GridManager` + `LevelManager` 为游戏逻辑提供底层支撑（空间查询、实体生命周期），不参与单向数据流。

---

## 游戏流程

### 启动

1. `MainManager.Awake()` 初始化 → `MainManagerCore` 读取全局配置 SO → 加载存档 → 跳转 GameScene
2. `MainManager_InGame.OnSceneEntered()` → 自动加载配置中指定的关卡

### 关卡加载

1. 过场动画遮罩 → 清空旧关卡与撤回历史 → 按配置创建实体 → `RuleEngine.ScanAndApplyAllRules()` 扫描应用规则 → 适配相机 → 过场动画揭示

### 游戏循环

1. 玩家按 WASD/方向键 → `MainManager_InGame.HandlePlayerInput()`
2. `MoveSystem.HandlePlayerInput()`：拍摄快照 → 遍历所有 YOU 实体执行 `TryMoveEntity()`
3. `TryMoveEntity()` 核心流程：推推链计算 → 执行移动 → 文字块移动时重扫描规则 → PULL/WEAK → 交互判定
4. 规则变更 → `RuleApplier.OnRuleChanged()` → 动态挂载/卸载 Feature、变换实体

### 通关

YOU 实体碰触 WIN 实体 → 标记完成 → 存档 → 加载下一关

---

## 系统详解

### 规则系统

规则系统是游戏的核心，由四个部分组成：

#### Rule

规则对象，表示一条完整的 Baba Is You 规则：

| 字段 | 说明 |
|------|------|
| `Subject` | 主语（名词） |
| `Complement` | 补语（名词或属性） |
| `Type` | 规则类型 |
| `IsNegated` | 是否否定（NOT 修饰） |
| `ConditionOp` | 条件连接词（ON/NEAR/FACING 等） |
| `ConditionNoun` | 条件名词 |

**规则类型**：`Property`（BABA IS YOU）、`Transform`（BABA IS ROCK）、`Has`（BABA HAS FLAG）、`Make`（BABA MAKE FLAG）、`ConditionalProperty`（BABA ON FLAG IS WIN）、`ConditionalTransform`（BABA NEAR ROCK IS FLAG）

#### RuleEngine

规则引擎，扫描棋盘上的文字链、解析规则、增量比对、规则变更通知。

**扫描方式**：横向从左到右、纵向从下到上，连续的文字链构成规则。

**核心流程**：
1. `ScanAndApplyAllRules()` — 全量扫描 + Diff
2. 横向/纵向扫描连续文字块 → `TextBlockParseTools` 解析为规则
3. 与当前规则集 Diff，计算新增/移除 → 触发 `OnRuleChanged`

#### TextBlockParseTools

文字链解析核心：找到谓语位置（IS/HAS/MAKE）→ 收集左侧名词段（含 AND/条件连接词）→ 收集右侧补语段（含 NOT/AND）→ 笛卡尔展开所有组合。

#### RuleApplier

规则应用器，监听规则变更事件：
- **属性规则**（NOUN IS PROPERTY）：为实体挂载/卸载对应 Feature
- **变换规则**（NOUN IS NOUN）：在原位置生成新实体后销毁旧实体（批量处理，处理多生成的情况）

### 移动系统

#### MoveSystem

移动核心系统，处理推推链、碰撞检测、交互判定。

**`TryMoveEntity()` 核心流程**：

```
1. IDLE 检查 → 不可移动则返回
2. REVERSE 方向反转
3. SWAP 优先交换
4. 推推链计算：沿移动方向逐格扫描
   STOP → 阻挡  |  PUSH → 加入链  |  FLOAT → 穿越忽略  
5. 逆序执行推推链（从最远端开始推）→ 发起者移动
6. 文字块移动时重扫描规则
7. PULL 跟随 / WEAK 销毁
8. 交互判定：
   YOU+WIN → 通关  |  YOU+DEFEAT → 销毁  |  HOT+MELT → MELT销毁
   OPEN+SHUT → 互销  |  SINK → 同归于尽
```

**移动动画**：逻辑坐标即时更新，视觉位置通过协程插值过渡，打断时先瞬移到上一段目标再开始新动画。

### 实体与特性系统

#### EmptyEntityBase

最纯粹的实体壳，不包含业务逻辑，只负责特性管理、生命周期信号、引用缓存：

- `SelfRoleConfig` — 配置引用
- `SelfEventCenter` — 事件中心
- `SelfTagManger` — 标签管理
- `SelfVisual` — 视觉缓存

特性通过 `RegisterFeature<T>()` / `UnRegisterFeature<T>()` / `GetFeature<T>()` 动态挂载/卸载/查询。

#### Feature 系统

> **说明**：全套核心与进阶特性（`NOT`、`MAKE`、`WORD`、`TEXT`、`ON/NEAR/FACING/BESIDE/ABOVE/BELOW`、`PULL`、`SWAP`、`TELE`、`FLOAT` 分层、`CHILL`、`MORE`、`SHIFT`、`FALL`、`OPEN+SHUT`、`HOT+MELT`、`MOVE` 回合制）均已完成实装，并通过 Unity EditMode 自动化测试验证。

| Feature | 显示名 | 功能 |
|---------|--------|------|
| `Feature_You` | YOU | 玩家控制移动 |
| `Feature_Win` | WIN | 碰触胜利 + 闪烁特效 |
| `Feature_Stop` | STOP | 阻挡进入 |
| `Feature_Push` | PUSH | 可被推动 |
| `Feature_Defeat` | DEFEAT | 碰触销毁 YOU |
| `Feature_Hot` | HOT | 销毁 MELT |
| `Feature_Melt` | MELT | 被 HOT 销毁 |
| `Feature_Sink` | SINK | 同归于尽（FLOAT 免疫） |
| `Feature_Open` | OPEN | 与 SHUT 互销 |
| `Feature_Shut` | SHUT | 与 OPEN 互销 |
| `Feature_Move` | MOVE | 低速帧驱动自动移动 |
| `Feature_Float` | FLOAT | 穿越 STOP / 免疫 SINK |
| `Feature_Fall` | FALL | 向下坠落 |
| `Feature_Shift` | SHIFT | 随 YOU 方向移动 |
| `Feature_Swap` | SWAP | 交换位置 |
| `Feature_Pull` | PULL | 跟随 YOU 移动（拉动） |
| `Feature_Weak` | WEAK | 重叠即销毁 |
| `Feature_More` | MORE | 复制自身 |
| `Feature_Tele` | TELE | 瞬移到同类 |
| `Feature_Chill` | CHILL | 冻结 |
| `Feature_Idle` | IDLE | 不参与移动 |
| `Feature_Word` | WORD | 视为文字块 |
| `Feature_Reverse` | REVERSE | 反转移动方向 |
| `Feature_Level` | LEVEL | 碰触传送关卡 + 颜色反馈 |
| `Feature_Save` | SAVE | 存档提示 |
| `Feature_Exit` | EXIT | 碰触退出游戏 |
| `Feature_Noun` | NOUN | 视为名词 |
| `Feature_Property` | PROPERTY | 视为属性 |
| `Feature_Up/Down/Left/Right` | 方向移动 | 指定方向自动移动 |
| `Feature_FallUp/FallLeft/FallRight` | 方向坠落 | 指定方向坠落 |
| `Feature_None` | 无 | 占位，不绑定任何特性 |

### 撤回系统

Z 键撤回，每次操作前拍摄完整快照，撤回时清空场景并按快照重建。快照只存 `ConfigId` + 坐标 + 标签字典。

### 管理器与基础设施

#### 管理器架构

采用双层管理器架构：

| 基类 | 类型 | 说明 |
|------|------|------|
| `ManagerBaseCore<T>` | 非 MonoBehaviour | 懒加载单例，纯数据驱动 |
| `ManagerBase<T>` | MonoBehaviour | 自动绑定初始化事件，需要在前期加载或面板观察数据的管理器 |
| `ManagerBase_Save<TManager, TSaveData>` | 继承 ManagerBaseCore | 带存档功能，自动注册到 SaveManager |

#### 核心管理器

| 主要核心管理器 | 职责 |
|--------|------|
| `MainManager` / `MainManagerCore` | 游戏总入口，启动流程控制 |
| `MainManager_InGame` / `MainManager_InGameCore` | 游戏内主控制器，玩家输入分发 |
| `GridManager` | 格子地图核心，坐标-实体映射、碰撞查询 |
| `LevelManager` | 关卡生命周期，实体创建/销毁、过场动画 |
| `SaveManager` | 存档系统，文件 IO、管理器存档注册/分发 |

#### 配置数据

所有配置数据继承自 `ISaveDataSerialization`，通过 `FeatureSO`（ScriptableObject）持久化，通过 `DataDict<T>` 提供运行时查询索引。

- **EntityRoleConfig** — 实体角色配置（名称、图标、预制体、颜色、动画控制器、标签分类、属性绑定）
- **LevelConfig** — 关卡配置（关卡名、地图尺寸、前置关卡、格子实体列表）
- **EntityLevelConfig** — 实体关卡映射配置（LEVEL 特性对应的目标关卡）

#### 事件系统

基于 `EventCenter`，Enum 索引，支持对象池和脏数据清理，提供 0~4 参数泛型。
