# What Is Box

一个基于 Unity 的 **Baba Is You** 风格推箱子+规则改写游戏。

## 核心玩法
玩家通过推拉文字方块来改写规则，改变游戏世界的行为。例如：

- `BABA IS YOU` — BABA 受玩家控制
- `WALL IS STOP` — 墙壁阻挡移动
- `WALL IS FLAG` — 所有墙壁变成旗帜
- `WALL AND ROCK IS STOP` — 墙和岩石都阻挡移动

## 架构概览

```
Assets/
├── GamePlay/                # 核心玩法
│   ├── Entity/              # 实体系统（EmptyEntityBase, EntityVisual, EntityRoleConfig）
│   ├── Feature/             # 特性系统（YOU, WIN, PUSH, STOP, MOVE 等）
│   ├── Map/                 # 关卡与地图（LevelConfig, GridManager）
│   ├── Move/                # 移动系统（MoveSystem, 推推链, 交互判定）
│   ├── Rule/                # 规则引擎（RuleEngine, RuleApplier, TextBlockParseTools）
│   └── Undo/                # 撤回系统（UndoManager）
├── Script/                  # 管理器与编辑器工具
│   ├── Editor/              # 编辑器脚本（资产导入, 配置生成）
│   └── Manager/             # 运行时管理器（MainManager, LevelManager, SaveManager）
├── Tools/                   # 通用工具库
│   ├── Event/               # 事件系统（EventCenter）
│   ├── Serialization/       # 序列化框架（ISaveDataSerialization, DataDict, TagManger）
│   └── Addressable/         # Addressable 封装
├── Arts/                    # 美术资源（动画, 音频, 图标, 预制体）
├── Settings/                # ScriptableObject 配置资产
└── Scenes/                  # 场景文件
```

### 管理器初始化顺序

```
GridManager → RuleEngine → RuleApplier → MoveSystem → LevelManager → UndoManager
```

### 规则系统

规则引擎扫描棋盘上的文字链，解析为 `Rule` 结构体：

| 规则类型 | 示例 | 效果 |
|---------|------|------|
| Property | `BABA IS YOU` | 赋予属性 |
| Transform | `WALL IS FLAG` | 变换实体 |
| Has | `BABA HAS ROCK` | 包含关系 |
| Make | `BABA MAKE ROCK` | 生成实体 |
| ConditionalProperty | `BABA ON ROCK IS YOU` | 条件属性 |

连接词分类：

| 类型 | 连接词 | 作用 |
|------|--------|------|
| 谓语 | IS, HAS, MAKE | 构成规则骨架 |
| 条件 | ON, NEAR, FACING, BESIDE, ABOVE, BELOW | 条件限定 |
| 修饰 | AND, NOT | 并列/否定 |

### 特性系统

特性（Feature）通过规则动态挂载到实体上：

| 特性 | 说明 |
|------|------|
| YOU | 玩家控制移动 |
| WIN | 碰触即胜利 |
| STOP | 阻挡移动 |
| PUSH | 可被推动 |
| MOVE | 自动移动（碰墙反弹） |
| LEVEL | 碰触传送关卡 |
| DEFEAT | 碰触消灭 YOU |
| HOT / MELT | 热与熔（碰触销毁 MELT） |
| OPEN / SHUT | 开与关（碰触互销） |
| SINK | 沉没（碰触同归于尽） |
| FLOAT | 漂浮（穿越 STOP，免疫 SINK） |
| WEAK | 脆弱（重叠即销毁） |
| SWAP | 交换（碰触互换位置） |
| PULL | 拉动（跟随 YOU 反方向移动） |
| SHIFT | 自动平移 |
| FALL | 自动下落 |
| IDLE | 静止（不可移动不可推） |
| REVERSE | 反向（移动方向反转） |
| WORD | 可推（非文字实体也可推） |

## 编辑器工具

| 工具 | 菜单路径 | 说明 |
|------|---------|------|
| 关卡编辑器 | `Tools/关卡/关卡编辑器` | 可视化网格编辑、实体放置、规则预览 |
| 实体关卡映射编辑器 | `Tools/关卡/实体关卡映射编辑器` | 配置 LEVEL 实体的目标关卡 |
| 美术资产导入 | `Tools/美术资产导入` | 批量导入精灵资源 |
| 生成实体配置 | `Tools/Baba相关脚本/生成Baba拥有的实体配置` | 自动生成 EntityRoleConfig |
| 生成动画资源 | `Tools/Baba相关脚本/生成Baba动画资源` | 自动生成 AnimatorController |

## 操作方式

| 按键 | 功能 |
|------|------|
| WASD / 方向键 | 移动 |
| Z | 撤回（无限撤回） |
| R 长按 1 秒 | 重置关卡 |

## 数据配置

所有配置数据继承 `ISaveDataSerialization`，以 ScriptableObject 形式存储在 `Assets/Settings/` 下：

| 配置类 | 说明 |
|--------|------|
| EntityRoleConfig | 实体角色（图标、预制体、标签、属性绑定） |
| LevelConfig | 关卡（地图尺寸、格子实体列表） |
| EntityLevelConfig | 实体-关卡映射（LEVEL 特性碰触时跳转的目标关卡） |

实体配置的 Category 标签格式：
- `实体` — 普通对象实体
- `文字/名词/BABA` — 文字方块（名词）
- `文字/连接词/IS` — 文字方块（连接词）
- `文字/属性/YOU` — 文字方块（属性）
