# WhatIsBox

一款基于 Unity 开发的 **Baba Is You** 风格规则推箱子游戏。棋盘上的文字块组成规则（如 `BABA IS YOU`、`WALL IS STOP`），玩家通过推动文字块改变规则，从而改变游戏世界的行为。

## 目录

- [编辑器工具](#编辑器工具)
- [项目概述](#项目概述)
- [环境与依赖](#环境与依赖)
- [项目结构](#项目结构)
- [核心架构](#核心架构)
- [游戏流程](#游戏流程)
- [系统详解](#系统详解)
  - [管理器系统](#管理器系统)
  - [实体系统](#实体系统)
  - [规则系统](#规则系统)
  - [移动系统](#移动系统)
  - [撤回系统](#撤回系统)
  - [特性系统](#特性系统)
  - [地图与关卡系统](#地图与关卡系统)
  - [存档系统](#存档系统)
  - [事件系统](#事件系统)
- [配置数据体系](#配置数据体系)
- [编辑器工具](#编辑器工具)
- [设计模式与原则](#设计模式与原则)

---

## 编辑器工具

> 本项目配备了完整的编辑器工具链，以下文档包含各编辑器的详细使用说明与演示：

| 编辑器 | 说明 | 文档链接 |
|--------|------|----------|
| 美术资产导入 | 外部 PNG 批量导入，自动创建动画/控制器/配置 | [快速上手](https://my.feishu.cn/wiki/WoJZwEpTximW6VkBdTQcuskon7b?from=from_copylink) |
| 物品编辑器 | Odin 树形编辑所有 EntityRoleConfig，按分类浏览与创建 | [快速上手](https://my.feishu.cn/wiki/HW6mwSjPmiynBnkiWpIcGuYWn3b?from=from_copylink) |
| 关卡编辑器 | 可视化网格编辑，实体放置/擦除，规则实时预览 | [使用文档](https://my.feishu.cn/wiki/Si9Vw61gOi1lkRkgoNBczdX0nfg?from=from_copylink) |
| 关卡映射工具 | LEVEL 特性映射 + 关卡前置条件配置 | [使用文档](https://my.feishu.cn/wiki/RRevwiwS9ieEijkqIaFcuvsJnsg?from=from_copylink) |

---

## 项目概述

**核心玩法**：玩家在网格棋盘上控制带有 `YOU` 属性的实体移动，通过推动文字块来改变规则。文字块按 `名词 + 连接词 + 补语` 的语法排列，形成如 `BABA IS YOU`、`WALL IS STOP`、`FLAG IS WIN` 等规则。推动文字块可以打破旧规则、建立新规则，从而改变实体的行为和属性。

**项目定位**：侧重可拓展性展示，具备产品级框架，包括完整的数据管理、存档系统、编辑器工具链，而非仅展示核心玩法的 demo。

## 环境与依赖

| 项目 | 说明 |
|------|------|
| 引擎 | Unity |
| 插件 | Odin Inspector (Sirenix) |
| 资源管理 | Addressables |
| 序列化 | ScriptableObject + JSON 混合方案 |

## 项目结构

```
Assets/
├── Arts/                              # 美术资源
│   ├── Animation/                     # 动画与控制器
│   ├── Audio/BGM/                     # 背景音乐
│   ├── Icon/                          # 图标图集
│   └── Parefab/                       # 预制体
│       ├── P_Entity/EntityMono.prefab # 实体通用预制体
│       └── P_Manager/                 # 管理器预制体
├── GamePlay/                          # 游戏玩法逻辑
│   ├── Entity/                        # 实体系统
│   │   ├── EmptyEntityBase.cs         # 实体基类
│   │   ├── EntityRoleConfig.cs        # 实体配置数据
│   │   └── EntityVisual.cs            # 实体视觉表现
│   ├── Feature/                       # 特性系统
│   │   ├── EntityRulePropertyFeature.cs  # 规则属性特性基类
│   │   ├── TextBlockFeature.cs        # 文字块特性
│   │   ├── Feature_You.cs             # YOU: 玩家控制
│   │   ├── Feature_Win.cs             # WIN: 碰触胜利
│   │   ├── Feature_Stop.cs            # STOP: 阻挡进入
│   │   ├── Feature_Push.cs            # PUSH: 可被推动
│   │   └── ...                        # 其他 Feature
│   ├── Map/                           # 地图/关卡系统
│   │   ├── LevelConfig.cs             # 关卡配置
│   │   ├── MapCellConfig.cs           # 格子配置
│   │   └── MapEventType.cs            # 地图事件枚举
│   ├── Move/                          # 移动系统
│   │   ├── MoveSystem.cs              # 移动核心
│   │   ├── MoveDirection.cs           # 方向工具
│   │   └── EntityMoveAnimator.cs      # 移动动画
│   ├── Rule/                          # 规则系统
│   │   ├── Rule.cs                    # 规则值对象
│   │   ├── RuleEngine.cs              # 规则引擎
│   │   ├── RuleApplier.cs             # 规则应用器
│   │   └── TextBlockParseTools.cs     # 文字链解析工具
│   └── Undo/                          # 撤回系统
│       └── UndoManager.cs             # 撤回管理器
├── Scenes/                            # 场景
│   ├── awake.unity                    # 常驻启动场景
│   ├── GameScene.unity                # 游戏主场景
│   └── MainScene.unity                # 主界面场景
├── Script/                            # 管理器与编辑器
│   ├── Manager/                       # 管理器
│   │   ├── MainManager.cs             # 主管理器
│   │   ├── ManagerBaseCore.cs         # 管理器基类 + 服务定位器
│   │   ├── SceneManager.cs            # 场景管理器
│   │   ├── Audio/BgmManager.cs        # BGM 管理器
│   │   ├── Map/GridManager.cs         # 格子地图管理器
│   │   ├── Map/LevelManager.cs        # 关卡管理器
│   │   ├── Save/SaveManager.cs        # 存档管理器
│   │   └── ...                        # 其他管理器
│   └── Editor/                        # 编辑器工具
│       ├── AssetImporterWindow.cs     # 美术资产导入器
│       ├── BabaAnimationGenerator.cs  # Baba 动画生成器（美术资产导入器的功能已经包含这个）
│       └── BabaEntityConfigGenerator.cs # Baba 实体配置生成器
├── Settings/                          # 配置数据 (SO 资产)
│   ├── EntityRoleConfig/              # 实体角色配置
│   ├── LevelConfig/                   # 关卡配置
│   ├── EntityLevelConfig/             # 实体关卡映射配置
│   └── Manager/                       # 管理器配置
├── Tools/                             # 工具
│   ├── Serialization/                 # 序列化基础设施
│   ├── Event/                         # 事件系统
│   ├── Addressable/                   # Addressable 工具
│   └── StringTools/                   # 字符串工具
└── Shaders/
    └── CircleWipe.shader              # 过场圆形擦除 Shader
```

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
│   玩家输入 (WASD/Z/R) → UI管理 → 低速逻辑帧驱动              │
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
└──────────────────────────┬───────────────────────────────────┘
                           │
                           ▼
┌──────────────────────────────────────────────────────────────┐
│            GridManager (格子地图) + LevelManager (关卡)        │
│   坐标-实体映射 | 碰撞查询 | 相机适配 | 关卡生命周期           │
└──────────────────────────────────────────────────────────────┘
```

## 游戏流程

### 启动流程

1. **awake 场景**加载 → `MainManager.Awake()` 初始化 ShaderCache、FileLogger
2. `MainManagerCore.Initizlizairon()` 读取全局配置 SO → 加载存档 → 触发管理器加载事件 → 跳转 GameScene
3. GameScene 加载完成 → `MainManager_InGame.OnSceneEntered()` → 自动加载配置中指定的关卡
4. `LevelManager.LoadLevel()` 带过场动画（CircleWipe Shader）加载关卡

### 跳转关卡加载流程

1. 过场动画：黑圆扩大 → 屏幕全黑
2. `LoadLevelImmediate()`：
   - 清空旧关卡 → 清空撤回历史 → 初始化地图尺寸
   - 遍历 `LevelConfig.CellConfigs` 创建实体
   - `RuleEngine.ScanAndApplyAllRules()` 扫描并应用规则
   - 适配相机 → 触发 LevelStart 事件
3. 过场动画：黑圆缩小 → 揭示新关卡
4. BGM 随机播放、关卡名称 UI 淡入淡出

### 游戏循环

1. 玩家按 WASD/方向键 → `MainManager_InGame.HandlePlayerInput()`
2. `MoveSystem.HandlePlayerInput()`：
   - `UndoManager.PushSnapshot()` 拍摄快照
   - 遍历所有 YOU 实体，逐一执行 `TryMoveEntity()`
3. `TryMoveEntity()` 核心流程：
   - 发起者移动 + YOU 方向动画
   - 文字块移动时重扫描规则
   - 交互判定（YOU+WIN/DEFEAT/LEVEL/EXIT, HOT+MELT, OPEN+SHUT, SINK）
4. 规则变更 → `RuleApplier.OnRuleChanged()` → 动态挂载/卸载 Feature、变换实体

### 通关流程

1. YOU 实体碰触 WIN 实体 → `LevelManager.TriggerWin()`
2. 标记关卡完成 → 存档 → 触发 LevelWin 事件
3. 显示"通关！"UI → 加载下一关

## 系统详解

### 管理器系统

采用双层管理器架构，定义于 `Assets/Script/Manager/ManagerBaseCore.cs`：

| 基类 | 类型 | 说明 |
|------|------|------|
| `ManagerBaseCore<T>` | 非 MonoBehaviour | 懒加载单例，纯数据驱动，不依赖 Unity 生命周期 |
| `ManagerBase<T>` | MonoBehaviour | 自动绑定初始化事件，需要在前期加载或是想在面板上观察数据的管理器 |
| `ManagerBase_Save<TManager, TSaveData>` | 继承 ManagerBaseCore | 带存档功能，自动注册到 SaveManager |

`ServiceLocator` 提供全局服务定位器，没用上。

#### 核心管理器

| 管理器 | 文件 | 职责 |
|--------|------|------|
| `MainManager` / `MainManagerCore` | `Script/Manager/MainManager.cs` | 游戏总入口，启动流程控制 |
| `MainManager_InGame` / `MainManager_InGameCore` | `Script/Manager/InGame/MainManager_InGame.cs` | 游戏内主控制器，玩家输入、UI、低速逻辑帧 |
| `SceneManager` | `Script/Manager/SceneManager.cs` | 场景切换管理，当unity的关卡切换时使用（但是这个项目中没有使用，在底层逻辑完全相同的关卡时用不上这个，清理数据然后重新加载更快）|
| `GridManager` | `Script/Manager/Map/GridManager.cs` | 格子地图核心，坐标-实体映射、碰撞查询 |
| `LevelManager` | `Script/Manager/Map/LevelManager.cs` | 关卡生命周期，实体创建/销毁、过场动画 |
| `SaveManager` | `Script/Manager/Save/SaveManager.cs` | 存档系统，文件 IO、全局标签数据、管理器存档注册/分发 |
| `BgmManager` | `Script/Manager/Audio/BgmManager.cs` | BGM 播放，随机选择 |

### 实体系统

#### EmptyEntityBase (`GamePlay/Entity/EmptyEntityBase.cs`)

最纯粹的实体壳，不包含业务逻辑，只负责特性管理、生命周期信号、引用缓存：

- `SelfRoleConfig` — 配置引用
- `SelfEventCenter` — 事件中心
- `SelfTagManger` — 标签管理
- `SelfVisual` — 视觉缓存

特性系统通过 `RegisterFeature<T>()` / `UnRegisterFeature<T>()` / `GetFeature<T>()` 动态挂载/卸载/查询 Feature。

生命周期：`OnCreateEntityRole()` (创建) → `OnDelEntityRole()` (销毁)

#### EntityRoleConfig (`GamePlay/Entity/EntityRoleConfig.cs`)

实体配置数据 (SO)，定义实体的名称、描述、图标、预制体、颜色、动画控制器、标签分类、属性绑定。

**ID 分段规则**：`prefix * 100000`

| Prefix | 类型 | 示例 ID |
|--------|------|---------|
| 1 | 实体对象 | 100003 ~ 100085 |
| 2 | 文字名词 | 200002 ~ 200079 |
| 3 | 文字连接词 | 300002 ~ 300012 |
| 4 | 文字属性 | 400002 ~ 400036 |

**Category 格式**（用于规则解析）：
- `"实体"` — 实体对象
- `"文字/名词/BABA"` — 文字名词，指向 BABA
- `"文字/连接词/IS"` — 文字连接词
- `"文字/属性/YOU"` — 文字属性

#### EntityVisual (`GamePlay/Entity/EntityVisual.cs`)

实体视觉表现控制器，根据配置决定显示精灵或文字。处理 TextMesh 模糊问题（大字号 + 缩放方案）、动画控制、颜色管理。文字显示为黄色，对象显示为绿色，用于区分文字和对象实体。

### 规则系统

规则系统是游戏的核心，由四个部分组成：

#### Rule (`GamePlay/Rule/Rule.cs`)

规则值对象（struct），表示一条完整的 Baba Is You 规则：

| 字段 | 说明 |
|------|------|
| `Subject` | 主语（名词） |
| `Complement` | 补语（名词或属性） |
| `Type` | 规则类型 |
| `IsNegated` | 是否否定（NOT 修饰） |
| `ConditionOp` | 条件连接词（ON/NEAR/FACING 等） |
| `ConditionNoun` | 条件名词 |

**规则类型枚举**：

| 类型 | 说明 | 示例 |
|------|------|------|
| `Property` | 属性规则 | BABA IS YOU |
| `Transform` | 变换规则 | BABA IS ROCK |
| `Has` | 包含规则 | BABA HAS FLAG |
| `Make` | 生成规则 | BABA MAKE FLAG |
| `ConditionalProperty` | 条件属性 | BABA ON FLAG IS WIN |
| `ConditionalTransform` | 条件变换 | BABA NEAR ROCK IS FLAG |

#### RuleEngine (`GamePlay/Rule/RuleEngine.cs`)

规则引擎，扫描棋盘上的文字链、解析规则、增量比对、规则变更通知。

**扫描方式**：横向从左到右、纵向从下到上，连续的文字链构成规则。

**核心流程**：
1. `ScanAndApplyAllRules()` — 全量扫描 + Diff
2. 横向扫描：每行从左到右，找连续文字块
3. 纵向扫描：每列从下到上，找连续文字块
4. 通过 `TextBlockParseTools` 解析文字链为规则
5. 与当前规则集 Diff，计算新增/移除
6. 触发 `OnRuleChanged` 事件

**查询接口**：
- `HasProperty(noun, property)` — 查询某名词是否具有某属性
- `GetHasTargets(noun)` — 查询 HAS 规则的目标

#### TextBlockParseTools (`GamePlay/Rule/TextBlockParseTools.cs`)

文字链解析核心工具：

**解析策略**：
1. 找到谓语位置（IS/HAS/MAKE）
2. 收集左侧名词段（含 AND/条件连接词）
3. 收集右侧补语段（含 NOT/AND）
4. 笛卡尔展开所有组合

**连接词分类**：
- 谓语：IS、HAS、MAKE
- 条件：ON、NEAR、FACING、BESIDE、ABOVE、BELOW
- 修饰：AND、NOT

#### RuleApplier (`GamePlay/Rule/RuleApplier.cs`)

规则应用器，监听规则变更事件，将规则动态应用到实体：

- **属性规则**（NOUN IS PROPERTY）：为实体挂载/卸载对应 Feature
- **变换规则**（NOUN IS NOUN）：在原位置生成新实体后销毁旧实体（批量处理）
- **属性映射**：运行时从 `EntityRoleConfig.FeatureTypeName` 自动构建 `propertyFeatureMap`

### 移动系统

#### MoveSystem (`GamePlay/Move/MoveSystem.cs`)

移动核心系统，处理推推链、碰撞检测、交互判定。

**`TryMoveEntity()` 核心流程**：

```
1. IDLE 检查 → 不可移动则返回
2. REVERSE 方向反转
3. SWAP 优先交换（目标格有 SWAP 实体时直接交换位置）
4. 推推链计算：
   a. 从目标格开始，沿移动方向逐格扫描
   b. 遇到 STOP → 推推链被阻挡，移动失败
   c. 遇到 PUSH → 加入推推链
   d. 遇到 FLOAT → 忽略（可穿越）
   e. 遇到空格 → 推推链完成
5. 逆序执行推推链（从最远端开始推）
6. 发起者移动到目标格
7. 文字块移动时重扫描规则
8. PULL 跟随（YOU 移动时，反方向相邻的 PULL 实体跟随移动）
9. WEAK 销毁（重叠的 WEAK 实体互相销毁）
10. 交互判定：
    - YOU + WIN → 通关
    - YOU + DEFEAT → YOU 被销毁
    - YOU + LEVEL → 传送到对应关卡
    - YOU + EXIT → 退出游戏
    - HOT + MELT → MELT 被销毁
    - OPEN + SHUT → 互销
    - SINK → 同归于尽（FLOAT 免疫）
```

#### EntityMoveAnimator (`GamePlay/Move/EntityMoveAnimator.cs`)

实体平滑移动动画。逻辑坐标即时更新，视觉位置通过协程插值过渡。打断时先瞬移到上一段目标再开始新动画。

#### MoveDirection (`GamePlay/Move/MoveDirection.cs`)

方向枚举工具，`ToOffset()` 转换为格子偏移，`Opposite()` 获取反方向。

### 撤回系统

#### UndoManager (`GamePlay/Undo/UndoManager.cs`)

无限撤回（Z 键），每次操作前拍摄完整快照，撤回时清空场景并按快照重建。

**快照数据**：`EntitySnapshot` 只存 `ConfigId` + 坐标 + 标签字典，不持有 GameObject 引用。

**关键方法**：
- `PushSnapshot()` — 拍摄快照
- `Undo()` — 撤回
- `RestoreFromSnapshot()` — 从快照恢复（清空场景 → 按快照重建实体）

### 特性系统

特性系统是实体行为的核心机制。实体通过动态挂载 Feature 获得行为，规则变更时动态增删 Feature。

#### 基类

| 基类 | 文件 | 说明 |
|------|------|------|
| `Entity_FeatureBase` | `Tools/Serialization/FeatureBase.cs` | 特性基类，MonoBehaviour，管理生命周期、标签、存档、全局实例追踪 |
| `EntityRulePropertyFeature` | `GamePlay/Feature/EntityRulePropertyFeature.cs` | 规则属性特性基类，要求实现 `GetDisplayName()` |
| `TextBlockFeature` | `GamePlay/Feature/TextBlockFeature.cs` | 文字块特性，标识实体是规则文字块 |

#### Feature 列表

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

#### 特效组件

| 组件 | 文件 | 功能 |
|------|------|------|
| `DestroyEffect` | `GamePlay/Feature/DestroyEffect.cs` | 销毁粒子特效（纯代码创建，圆形贴图 + 爆散粒子） |
| `ScreenShake` | `GamePlay/Feature/ScreenShake.cs` | 屏幕抖动（挂在主相机上） |
| `SparkleEffect` | `GamePlay/Feature/SparkleEffect.cs` | 闪烁粒子特效（WIN 实体用） |

### 地图与关卡系统

#### GridManager (`Script/Manager/Map/GridManager.cs`)

格子地图核心管理器：

- **数据结构**：
  - `cellToEntities` — 坐标 → 实体列表映射（支持同格多实体）
  - `entityToPos` — 实体 → 坐标反向映射
- **核心方法**：
  - `InitMap()` — 初始化地图
  - `PlaceEntity()` / `RemoveEntity()` — 实体注册/注销
  - `MoveEntityTo()` — 实体移动
  - `GetEntitiesAtPos()` — 坐标查询
  - `FitCameraToMap()` — 相机适配
  - `DrawGameGrid()` — GL 绘制网格线

#### LevelManager (`Script/Manager/Map/LevelManager.cs`)

关卡生命周期管理：

- `LoadLevel()` — 带过场动画加载（CircleWipe Shader，SmoothStep 缓入缓出）
- `LoadLevelImmediate()` — 实际加载逻辑
- `CreateEntity()` — 创建实体
- `DestroyEntity()` — 销毁实体 + 特效 + HAS 规则处理
- `TriggerWin()` — 触发胜利
- `ApplyHasRules()` — HAS 规则生成补语实体

### 存档系统

#### SaveManager (`Script/Manager/Save/SaveManager.cs`)

存档系统，文件 IO、全局标签数据、管理器存档注册/分发：

- `SaveGlobalData()` — 全局存档
- `LoadGlobalSave()` — 全局读档
- `Register_ManagerSave()` — 管理器注册
- `SaveModManager_All()` — 所有管理器存档序列化

**存档结构**：TagManager 嵌套存储 GlobalTag + ModSave，文件路径为 `PlayerSave/GlData.txt`

### 事件系统

项目包含两套事件系统：

| 系统 | 文件 | 特点 |
|------|------|------|
| `EventCenter` | `Tools/Event/` | 基于 Enum 的高性能事件系统，对象池 + 脏数据清理，0~4 参数泛型 |
| `EasyCoreEventManager` | `Script/Manager/EasyCoreEventManager.cs` | 基于字符串的通用事件系统 |

此外还有 C# 原生 event 用于特定场景（如 `RuleEngine.OnRuleChanged`、`MainManagerCore.LevelLoadEndEventHandler`）。

## 配置数据体系

### 数据驱动架构

所有配置数据继承自 `ISaveDataSerialization`（`Tools/Serialization/ISaveDataSerialization.cs`），通过 `FeatureSO`（ScriptableObject）持久化，通过 `DataDict<T>` 提供运行时查询索引。

### 配置类型

| 配置类 | 路径 | ID 段 | 说明 |
|--------|------|-------|------|
| `EntityRoleConfig` | `Settings/EntityRoleConfig/` | 1xxxxx/2xxxxx/3xxxxx/4xxxxx | 实体角色配置（200+） |
| `LevelConfig` | `Settings/LevelConfig/` | 300xxx | 关卡配置（14） |
| `EntityLevelConfig` | `Settings/EntityLevelConfig/` | 600001 | 实体关卡映射配置 |
| `MainManagerCore+Data` | `Settings/Manager/` | 0 | 主管理器配置 |
| `MainManager_InGameCore+Data` | `Settings/Manager/` | 0 | 游戏内管理器配置 |

### LevelConfig 结构

```
LevelConfig
├── LevelName: 关卡名
├── MapWidth / MapHeight: 地图尺寸
├── PrerequisiteLevelIds: 前置关卡 ID 列表
└── CellConfigs: List<MapCellConfig>  (内嵌，非独立 SO)
    └── MapCellConfig
        ├── PosX / PosY: 格子坐标
        └── EntityConfigIds: List<int> (该格子的实体配置 ID 列表)
```

### EntityRoleConfig 结构

```
EntityRoleConfig
├── CoreName: 核心名
├── Icon: 图标精灵
├── EntityRoleParefab: 预制体
├── DisplayColor: 显示颜色 (实体=绿色, 文字=黄色)
├── AnimatorController: 动画控制器
├── Category: List<string> 标签分类
│   ├── "实体" / "文字" / "文字/名词" / "文字/连接词" / "文字/属性"
│   └── "文字/名词/BABA" / "文字/属性/YOU" 等
├── FeatureTypeName: 属性绑定的 Feature 类名 (仅文字/属性有效)
└── 编辑器辅助: SelectedTextBlocks, LinkedEntities (NonSerialized)
```

### 工具类

| 工具 | 文件 | 功能 |
|------|------|------|
| `ISaveDataSerialization` | `Tools/Serialization/ISaveDataSerialization.cs` | 序列化基类，JSON 序列化/反序列化、SO 路径生成、ID/Tag 管理 |
| `FeatureSO` / `SoManagerTools` | `Tools/Serialization/FeatureSO.cs` | SO 包装器 + 运行时加载(带缓存)、编辑器创建/更新 |
| `DataDict<TData>` | `Tools/Serialization/DataDict.cs` | 泛型数据字典，按 ID/分类查询的缓存层 |
| `TagManger` | `Tools/Serialization/TagManger.cs` | 键值标签管理器，JSON 序列化 |
| `AddressableTools` | `Tools/Addressable/AddressableTools.cs` | Addressable 加载缓存 |
| `StringTools` | `Tools/StringTools/StringTools.cs` | 字符串工具 |

## 编辑器工具

| 工具 | 菜单路径 | 功能 |
|------|----------|------|
| 物品编辑器 | Tools/物品编辑器 | Odin 树形编辑所有 EntityRoleConfig，按分类浏览，创建新物品 |
| 关卡编辑器 | Tools/关卡/关卡编辑器 | 可视化网格编辑，实体放置/擦除，规则实时预览 |
| 实体关卡映射编辑器 | Tools/关卡/实体关卡映射编辑器 | LEVEL 特性映射 + 关卡前置条件配置 |
| 美术资产导入 | Tools/美术资产导入 | 外部 PNG 批量导入，自动创建动画/控制器/配置 |
| Baba 动画生成 | Tools/Baba相关脚本/生成Baba动画资源 | 从图集自动生成动画 |
| Baba 配置生成 | Tools/Baba相关脚本/生成Baba拥有的实体配置 | 批量生成 70+ 实体配置 |
| 清除存档 | 存档/清除存档 | 删除 PlayerSave 目录 |

### 关卡编辑器详解 (`LevelEditorWindow`)

- **左侧**：实体调色板（分类 + 搜索 + 画笔选择）
- **中央**：网格编辑区（左键放置 / 中键吸取 / 右键擦除）
- **右侧**：规则预览（实时扫描当前网格的文字链规则）
- **顶部**：工具栏（关卡加载/保存/地图尺寸调整）

### 美术资产导入器详解 (`AssetImporterWindow`)

**命名规范**：
- `{Name}.png` — 单帧精灵
- `{Name}_{N}.png` — idle 帧动画
- `{Name}_{dir}_{N}.png` — 方向帧动画

**导入流程**：扫描外部 PNG → 选择类型 → 复制到项目 → 配置精灵设置 → 创建动画/控制器 → 生成 EntityRoleConfig

## 设计模式与原则

| 模式 | 说明 |
|------|------|
| **管理器模式** | 双层架构：`ManagerBaseCore<T>`（纯逻辑）+ `ManagerBase<T>`（MonoBehaviour） |
| **特性/组件模式** | 实体通过动态挂载 Feature 获得行为，规则变更时动态增删 Feature |
| **数据驱动** | 所有配置通过 SO + Addressable 管理，运行时通过 DataDict 查询 |
| **事件驱动** | Enum 高性能事件 + 字符串通用事件 + C# 原生 event 三套并存 |
| **快照撤回** | 每次操作前拍摄完整状态快照，撤回时重建场景 |
| **服务定位器** | `ServiceLocator` 静态类，支持接口注册、MonoBehaviour 自动清理 |
| **规则引擎** | 扫描 → 解析 → Diff → 应用 四阶段流水线，增量更新避免全量重建 |
| **ID 分段策略** | EntityRoleConfig 的 ID 按 prefix 分段（prefix * 100000），便于分类创建和查询 |
| **标签系统** | `TagManger` 键值对标签，用于实体分类、规则属性追踪、存档数据组织 |
| **SO + Addressable 统一管理** | 所有配置数据通过 FeatureSO 包装，Addressable 按 Tag 分组加载 |
