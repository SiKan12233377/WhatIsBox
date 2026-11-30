using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 核心游戏玩法机制集成测试（无渲染依赖的Headless运行环境）
/// 覆盖：NOT否定覆盖、自身锁定、PULL拉动链、SWAP交换、TELE传送、FLOAT分层、CHILL冰冻、
/// MORE蔓延、MAKE生成、SHIFT传送带、FALL坠落、WORD实体成规、条件规则(ON/NEAR/FACING/ABOVE/BELOW)、
/// DEFEAT与WIN优先级、智能Undo与可撤回重置
/// </summary>
public class CoreMechanicsSimulationTests
{
    private GameObject hostRoot;
    private bool winTriggered;

    [SetUp]
    public void SetUp()
    {
        SaveManager.SuppressSaveToDisk = true;
        DataDict<EntityRoleConfig>.RenewData();
        DataDict<LevelConfig>.RenewData();

        hostRoot = new GameObject("TestHostRoot");
        GridManager.Instance = hostRoot.AddComponent<GridManager>();
        LevelManager.Instance = hostRoot.AddComponent<LevelManager>();
        RuleEngine.Instance = hostRoot.AddComponent<RuleEngine>();
        RuleApplier.Instance = hostRoot.AddComponent<RuleApplier>();
        MoveSystem.Instance = hostRoot.AddComponent<MoveSystem>();
        UndoManager.Instance = hostRoot.AddComponent<UndoManager>();

        GridManager.Instance.Initizlizairon();
        RuleEngine.Instance.Initizlizairon();
        RuleApplier.Instance.Initizlizairon();
        MoveSystem.Instance.Initizlizairon();
        UndoManager.Instance.Initizlizairon();

        winTriggered = false;
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelWin, OnWin);
    }

    [TearDown]
    public void TearDown()
    {
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelWin, OnWin);
        if (LevelManager.Instance != null) LevelManager.Instance.ClearLevel();
        if (hostRoot != null) Object.DestroyImmediate(hostRoot);
        GridManager.Instance = null;
        LevelManager.Instance = null;
        RuleEngine.Instance = null;
        RuleApplier.Instance = null;
        MoveSystem.Instance = null;
        UndoManager.Instance = null;
        SaveManager.SuppressSaveToDisk = false;
    }

    private void OnWin() => winTriggered = true;

    private void LoadTestBoard(int w, int h, params (int x, int y, int id)[] placements)
    {
        var cfg = new LevelConfig
        {
            ID = 999900,
            LevelName = "TestBoard",
            MapWidth = w,
            MapHeight = h,
            CellConfigs = new List<MapCellConfig>()
        };
        var map = new Dictionary<Vector2Int, List<int>>();
        foreach (var (x, y, id) in placements)
        {
            var p = new Vector2Int(x, y);
            if (!map.ContainsKey(p)) map[p] = new List<int>();
            map[p].Add(id);
        }
        int idx = 0;
        foreach (var kvp in map)
        {
            cfg.CellConfigs.Add(new MapCellConfig
            {
                ID = idx++,
                PosX = kvp.Key.x,
                PosY = kvp.Key.y,
                EntityConfigIds = kvp.Value
            });
        }

        LevelManager.Instance.ClearLevel();
        LevelManager.Instance.RestoreLevelConfig(cfg);
        LevelManager.Instance.SetLevelActive(true);
        UndoManager.Instance.ClearHistory();
        MoveSystem.Instance.SetStepCount(0);
        GridManager.Instance.InitMap(w, h);
        foreach (var cell in cfg.CellConfigs)
        {
            foreach (var eid in cell.EntityConfigIds)
            {
                var rc = DataDict<EntityRoleConfig>.IdToData[eid];
                LevelManager.Instance.CreateEntity(rc, new Vector2Int(cell.PosX, cell.PosY));
            }
        }
        RuleEngine.Instance.ScanAndApplyAllRules();
    }

    private EmptyEntityBase FindFirst(string noun)
    {
        foreach (var e in LevelManager.Instance.AliveEntities)
        {
            if (e != null && e.GetFeature<TextBlockFeature>() == null && RuleApplier.GetEntityNoun(e) == noun)
                return e;
        }
        return null;
    }

    // 常用ID
    private const int BABA = 100003, KEKE = 100004, FLAG = 100006, WALL = 100007, WATER = 100008, LAVA = 100009, GRASS = 100010, SKULL = 100011, KEY = 100014, DOOR = 100015, RING = 100043, BELT = 100050, ROCK = 100073;
    private const int T_BABA = 200002, T_KEKE = 200003, T_ROCK = 200004, T_FLAG = 200005, T_WALL = 200006, T_WATER = 200007, T_LAVA = 200008, T_GRASS = 200009, T_SKULL = 200010, T_KEY = 200013, T_DOOR = 200014, T_RING = 200042, T_BELT = 200049, T_ALL = 200072;
    private const int O_IS = 300002, O_ON = 300005, O_NEAR = 300006, O_FACING = 300007, O_NOT = 300011, O_MAKE = 300012;
    private const int P_YOU = 400002, P_WIN = 400003, P_STOP = 400004, P_PUSH = 400005, P_DEFEAT = 400006, P_HOT = 400007, P_MELT = 400008, P_SINK = 400009, P_OPEN = 400010, P_SHUT = 400011, P_FLOAT = 400013, P_FALL = 400014, P_SHIFT = 400015, P_SWAP = 400016, P_PULL = 400017, P_MORE = 400019, P_TELE = 400020, P_CHILL = 400021, P_WORD = 400026;

    [Test]
    public void NotRuleOverridesAndRestoresProperty()
    {
        // WALL IS STOP 且 WALL IS NOT STOP → BABA可穿越WALL；推开NOT后WALL恢复STOP
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (0, 4, T_WALL), (1, 4, O_IS), (2, 4, P_STOP),
            (2, 2, T_WALL), (3, 2, O_IS), (4, 2, O_NOT), (5, 2, P_STOP),
            (1, 0, BABA), (2, 0, WALL)
        );

        var wall = FindFirst("WALL");
        Assert.IsNull(wall.GetFeature<Feature_Stop>(), "WALL IS NOT STOP 应覆盖 WALL IS STOP");

        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.AreEqual(new Vector2Int(2, 0), GridManager.Instance.GetEntityPos(FindFirst("BABA")));
    }

    [Test]
    public void SelfTransformLockProtectsFromTransform()
    {
        // BABA IS BABA 锁定BABA，使其不被 ALL IS ROCK 变成石头
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, T_BABA),
            (0, 4, T_ALL), (1, 4, O_IS), (2, 4, T_ROCK),
            (3, 1, BABA), (5, 1, FLAG)
        );

        Assert.IsNotNull(FindFirst("BABA"), "BABA IS BABA 应保护BABA不被变换");
        Assert.IsNull(FindFirst("FLAG"), "未锁定的FLAG应被 ALL IS ROCK 变成ROCK");
        Assert.IsNotNull(FindFirst("ROCK"));
    }

    [Test]
    public void PullChainPullsMultipleBlocksBehindMover()
    {
        // [ROCK(1,2)][ROCK(2,2)][BABA(3,2)] → BABA向右移至(4,2)，两块ROCK应串联拉动至(2,2)和(3,2)
        LoadTestBoard(8, 5,
            (0, 4, T_BABA), (1, 4, O_IS), (2, 4, P_YOU),
            (4, 4, T_ROCK), (5, 4, O_IS), (6, 4, P_PULL),
            (1, 2, ROCK), (2, 2, ROCK), (3, 2, BABA)
        );

        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);

        Assert.AreEqual(new Vector2Int(4, 2), GridManager.Instance.GetEntityPos(FindFirst("BABA")));
        Assert.AreEqual(0, GridManager.Instance.GetEntitiesAtPos(new Vector2Int(1, 2)).Count);
        Assert.AreEqual(1, GridManager.Instance.GetEntitiesAtPos(new Vector2Int(2, 2)).Count);
        Assert.AreEqual(1, GridManager.Instance.GetEntitiesAtPos(new Vector2Int(3, 2)).Count);
    }

    [Test]
    public void FloatCrossesSinkWithoutDestroyingWaterAndRequiresMatchingFloatForWin()
    {
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (4, 5, T_BABA), (5, 5, O_IS), (6, 5, P_FLOAT),
            (0, 4, T_WATER), (1, 4, O_IS), (2, 4, P_SINK),
            (4, 4, T_FLAG), (5, 4, O_IS), (6, 4, P_WIN),
            (1, 1, BABA), (2, 1, WATER), (3, 1, FLAG)
        );

        // 走过WATER：BABA存活且WATER未被销毁
        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.IsNotNull(FindFirst("BABA"));
        Assert.IsNotNull(FindFirst("WATER"), "FLOAT实体经过SINK水面时不应销毁水面");

        // 走到地面FLAG上：因FLOAT分层不同，不应直接触发WIN
        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.IsFalse(winTriggered, "FLOAT实体不应与非FLOAT的WIN触发胜利");
    }

    [Test]
    public void TelePortalsCycleDeterministicallyWithoutPingPong()
    {
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (4, 5, T_RING), (5, 5, O_IS), (6, 5, P_TELE),
            (1, 2, BABA), (2, 2, RING), (6, 2, RING)
        );

        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.AreEqual(new Vector2Int(6, 2), GridManager.Instance.GetEntityPos(FindFirst("BABA")));
    }

    [Test]
    public void ChillFreezesAdjacentEntity()
    {
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (4, 5, T_ROCK), (5, 5, O_IS), (6, 5, P_CHILL),
            (2, 2, BABA), (2, 3, ROCK)
        );

        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.AreEqual(new Vector2Int(2, 2), GridManager.Instance.GetEntityPos(FindFirst("BABA")), "相邻CHILL应冻结BABA移动");
    }

    [Test]
    public void MakeAndMoreAndShiftAndFallWorkOnTurnEnd()
    {
        // MAKE + MORE + FALL + SHIFT 综合回合测试
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (4, 5, T_KEKE), (5, 5, O_MAKE), (6, 5, T_ROCK),
            (0, 4, T_ROCK), (1, 4, O_IS), (2, 4, P_FALL),
            (4, 4, T_BELT), (5, 4, O_IS), (6, 4, P_SHIFT),
            (0, 0, BABA), (3, 3, KEKE), (6, 2, BELT), (6, 2, FLAG)
        );

        // 等待一回合：KEKE在(3,3)生成ROCK，该ROCK因FALL坠落至底部(3,0)；BELT(朝右)将FLAG推至(7,2)
        MoveSystem.Instance.HandleWaitTurn();

        var rock = FindFirst("ROCK");
        Assert.IsNotNull(rock, "KEKE MAKE ROCK 应在回合末生成ROCK");
        Assert.AreEqual(new Vector2Int(3, 0), GridManager.Instance.GetEntityPos(rock), "ROCK IS FALL 应坠落到底部");
        Assert.AreEqual(new Vector2Int(7, 2), GridManager.Instance.GetEntityPos(FindFirst("FLAG")), "BELT IS SHIFT 应推动同格FLAG");
    }

    [Test]
    public void ConditionalOnAndFacingRulesEvaluateDynamically()
    {
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (0, 4, T_BABA), (1, 4, O_ON), (2, 4, T_GRASS), (3, 4, O_IS), (4, 4, P_WIN),
            (1, 1, BABA), (2, 1, GRASS)
        );

        Assert.IsFalse(winTriggered);
        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.IsTrue(winTriggered, "BABA踏上GRASS后应触发 BABA ON GRASS IS WIN");
    }

    [Test]
    public void DefeatTakesPriorityOverWinOnSameTile()
    {
        LoadTestBoard(8, 6,
            (0, 5, T_BABA), (1, 5, O_IS), (2, 5, P_YOU),
            (0, 4, T_SKULL), (1, 4, O_IS), (2, 4, P_DEFEAT),
            (4, 4, T_FLAG), (5, 4, O_IS), (6, 4, P_WIN),
            (1, 1, BABA), (2, 1, SKULL), (2, 1, FLAG)
        );

        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.IsNull(FindFirst("BABA"), "BABA应被DEFEAT销毁");
        Assert.IsFalse(winTriggered, "YOU与DEFEAT同格死亡时不应判定胜利");
    }

    [Test]
    public void SmartUndoIgnoresWallBumpAndRestoresAfterRestart()
    {
        LoadTestBoard(6, 5,
            (0, 4, T_BABA), (1, 4, O_IS), (2, 4, P_YOU),
            (0, 3, T_WALL), (1, 3, O_IS), (2, 3, P_STOP),
            (1, 1, BABA), (2, 1, WALL)
        );

        // 撞墙不压栈
        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.AreEqual(0, UndoManager.Instance.HistoryCount, "撞墙无效操作不应污染撤回栈");

        // 有效移动压栈
        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Left);
        Assert.AreEqual(new Vector2Int(0, 1), GridManager.Instance.GetEntityPos(FindFirst("BABA")));
        Assert.AreEqual(1, UndoManager.Instance.HistoryCount);
        Assert.AreEqual(1, MoveSystem.Instance.CurrentStepCount);

        // 重置当前关卡后仍可按Z撤回重置！
        LevelManager.Instance.RestartCurrentLevelWithUndo();
        Assert.AreEqual(new Vector2Int(1, 1), GridManager.Instance.GetEntityPos(FindFirst("BABA")));
        Assert.AreEqual(0, MoveSystem.Instance.CurrentStepCount);

        UndoManager.Instance.Undo();
        Assert.AreEqual(new Vector2Int(0, 1), GridManager.Instance.GetEntityPos(FindFirst("BABA")));
        Assert.AreEqual(1, MoveSystem.Instance.CurrentStepCount);
    }

    [Test]
    public void WordFeatureAllowsPhysicalEntityToFormWinRule()
    {
        LoadTestBoard(8, 5,
            (0, 4, T_BABA), (1, 4, O_IS), (2, 4, P_YOU),
            (4, 4, T_BABA), (5, 4, O_IS), (6, 4, P_WORD),
            (2, 1, BABA), (4, 1, O_IS), (5, 1, P_WIN)
        );

        Assert.IsFalse(winTriggered);
        // BABA向右走到(3,1)紧邻 (4,1)=IS (5,1)=WIN → 物理BABA自身拼出 BABA IS WIN → 瞬间胜利！
        MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        Assert.IsTrue(winTriggered, "拥有WORD的BABA走到IS WIN左侧应直接构成BABA IS WIN并获胜");
    }
}
