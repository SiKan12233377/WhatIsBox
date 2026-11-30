using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 全部关卡配置完整性校验 + 第2章全部6个新关卡(level 10~15)真实按键通关验证测试！
/// 确保所有LevelConfig无断链ID、无越界坐标，且每个新谜题均存在经过引擎实际跑通的合法通关路径
/// </summary>
public class LevelIntegrityAndSolvabilityTests
{
    private GameObject hostRoot;
    private bool winTriggered;

    [SetUp]
    public void SetUp()
    {
        SaveManager.SuppressSaveToDisk = true;
        DataDict<EntityRoleConfig>.RenewData();
        DataDict<LevelConfig>.RenewData();
        DataDict<EntityLevelConfig>.RenewData();

        hostRoot = new GameObject("LevelTestHost");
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

    private void LoadLevelHeadless(int levelId)
    {
        Assert.IsTrue(DataDict<LevelConfig>.IdToData.TryGetValue(levelId, out var cfg) && cfg != null,
            $"找不到关卡配置 {levelId}");

        winTriggered = false;
        LevelManager.Instance.ClearLevel();
        LevelManager.Instance.RestoreLevelConfig(cfg);
        LevelManager.Instance.SetLevelActive(true);
        UndoManager.Instance.ClearHistory();
        MoveSystem.Instance.SetStepCount(0);
        GridManager.Instance.InitMap(cfg.MapWidth, cfg.MapHeight);

        foreach (var cell in cfg.CellConfigs)
        {
            if (cell == null) continue;
            foreach (var eid in cell.EntityConfigIds)
            {
                var rc = DataDict<EntityRoleConfig>.IdToData[eid];
                LevelManager.Instance.CreateEntity(rc, new Vector2Int(cell.PosX, cell.PosY));
            }
        }
        RuleEngine.Instance.ScanAndApplyAllRules();
    }

    /// <summary>
    /// 使用紧凑指令字符串执行一串玩家操作：U/D/L/R/W(等待)
    /// </summary>
    private void PlayMoves(string sequence)
    {
        foreach (char c in sequence)
        {
            if (winTriggered) break;
            switch (c)
            {
                case 'U': MoveSystem.Instance.HandlePlayerInput(MoveDirection.Up); break;
                case 'D': MoveSystem.Instance.HandlePlayerInput(MoveDirection.Down); break;
                case 'L': MoveSystem.Instance.HandlePlayerInput(MoveDirection.Left); break;
                case 'R': MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right); break;
                case 'W': MoveSystem.Instance.HandleWaitTurn(); break;
            }
        }
    }

    [Test]
    public void AllLevelsAndMappingsHaveValidReferencesAndBounds()
    {
        var allLevels = DataDict<LevelConfig>.DataList;
        Assert.GreaterOrEqual(allLevels.Count, 20, "项目应包含第1章与第2章全部关卡");

        foreach (var lvl in allLevels)
        {
            Assert.Greater(lvl.MapWidth, 0, $"关卡 {lvl.ID} 宽度无效");
            Assert.Greater(lvl.MapHeight, 0, $"关卡 {lvl.ID} 高度无效");

            foreach (var cell in lvl.CellConfigs)
            {
                Assert.IsNotNull(cell);
                Assert.IsTrue(cell.PosX >= 0 && cell.PosX < lvl.MapWidth && cell.PosY >= 0 && cell.PosY < lvl.MapHeight,
                    $"关卡 {lvl.ID} ({lvl.LevelName}) 存在越界格子 ({cell.PosX},{cell.PosY})");
                foreach (var eid in cell.EntityConfigIds)
                {
                    Assert.IsTrue(DataDict<EntityRoleConfig>.IdToData.ContainsKey(eid),
                        $"关卡 {lvl.ID} 引用了不存在的实体ID {eid}");
                }
            }

            if (lvl.PrerequisiteLevelIds != null)
            {
                foreach (var pid in lvl.PrerequisiteLevelIds)
                {
                    Assert.IsTrue(DataDict<LevelConfig>.IdToData.ContainsKey(pid),
                        $"关卡 {lvl.ID} 引用了不存在的前置关卡 {pid}");
                }
            }
        }

        var mappings = EntityLevelConfig.GetOrCreate();
        foreach (var m in mappings.Mappings)
        {
            Assert.IsTrue(DataDict<LevelConfig>.IdToData.ContainsKey(m.TargetLevelId),
                $"EntityLevelConfig 映射 {m.EntityNoun} -> {m.TargetLevelId} 指向不存在的关卡");
        }
    }

    [Test]
    public void Level10_NotAndHotMelt_IsSolvable()
    {
        LoadLevelHeadless(300021);
        // 1. BABA(2,4) 走到 (5,6) 向下推 TEXT_NOT(5,5)->(5,4)
        // 2. 绕到 (2,2) 向上推 TEXT_LAVA(2,3)->(2,4)，再从(1,4)向右推至(3,4) → 拼出 LAVA IS NOT HOT
        // 3. 穿过岩浆(7,2)走到 FLAG(9,4)
        PlayMoves("UURRRD" + "ULLLLDDDRU" + "LDDRU" + "RR");
        // 先重新从头走一遍清晰无歧义路径：
        // BABA(2,4) -> U(2,5) -> U(2,6) -> R(3,6) -> R(4,6) -> R(5,6) -> D(5,5) [NOT->(5,4)]
        // -> L(4,5) -> L(3,5) -> L(2,5) -> L(1,5) -> D(1,4) -> D(1,3) -> D(1,2) -> R(2,2) -> U(2,3) [LAVA->(2,4)]
        // -> L(1,3) -> U(1,4) -> R(2,4) [LAVA->(3,4) => LAVA IS NOT HOT!]
        // -> D(2,3) -> R(3,3) -> R(4,3) -> R(5,3) -> R(6,3) -> R(7,3) -> R(8,3) -> R(9,3) -> U(9,4=FLAG!)
        LoadLevelHeadless(300021);
        PlayMoves("UURRRD" + "LLLLDDDRU" + "LUR" + "DRRRRRRRU");
        Assert.IsTrue(winTriggered, "Level 10 (NOT + HOT/MELT) 应可顺利通关");
    }

    [Test]
    public void Level11_PullAndOpenShut_IsSolvable()
    {
        LoadLevelHeadless(300022);
        // BABA(4,4) -> LL到(2,4)贴着KEY(1,4) -> RRR拉出KEY到(4,4), BABA在(5,4)
        // 换规则 KEY IS PULL -> KEY IS PUSH:
        // BABA(5,4) -> D(5,3) -> L(4,3) -> D(4,2)? 不碰TEXT_IS(4,2)!
        // 绕去把TEXT_PULL(5,2)向右推到(6,2): BABA(5,4)->R(6,4)->D(6,3)->L(5,3)... 直接从(5,1)往上推TEXT_PUSH(5,1)把TEXT_PULL顶到(5,3)！
        // 路径：BABA(5,4) -> R(6,4) -> D(6,3) -> D(6,2) -> D(6,1) -> D(6,0) -> L(5,0) -> U(5,1) [PUSH->(5,2), PULL->(5,3)! => KEY IS PUSH!]
        // 绕回KEY(4,4)左侧(3,4)推KEY向右进DOOR(7,4):
        // BABA(5,1) -> L(4,1) -> L(3,1) -> U(3,2)? (3,2)是TEXT_KEY! 改为 L(4,1)->L(3,1)->L(2,1)->U(2,2)->U(2,3)? (2,3)是WALL!
        // 换路线：BABA(5,1) -> R(6,1) -> U(6,2) -> U(6,3) -> U(6,4) -> U(6,5) -> L(5,5) -> L(4,5) -> L(3,5) -> D(3,4)
        // -> R(4,4)[KEY->(5,4)] -> R(5,4)[KEY->(6,4)] -> R(6,4)[KEY->(7,4) 与 DOOR(7,4) 互销!] -> R(7,4) -> R(8,4) -> R(9,4=FLAG!)
        PlayMoves("LLRRR" + "RDDDDLU" + "RUUUULLLD" + "RRRRRR");
        Assert.IsTrue(winTriggered, "Level 11 (PULL + OPEN/SHUT) 应可顺利通关");
    }

    [Test]
    public void Level12_SwapAndTele_IsSolvable()
    {
        LoadLevelHeadless(300023);
        // BABA(1,3):
        // 1. 走到(3,3)向上推TEXT_SWAP(3,4)->(3,5)，把TEXT_STOP顶到(3,6) => ROCK IS SWAP!
        //    BABA(1,3) -> R(2,3) -> R(3,3) -> U(3,4) [SWAP->(3,5), STOP->(3,6)]
        // 2. 绕到(3,0)向上推TEXT_TELE(3,1)->(3,2) => RING IS TELE!
        //    BABA(3,4) -> R(4,4)? 下去: L(2,4)? 直接 R(4,4) -> D(4,3)踩到RING(此时未激活TELE) -> D(4,2) -> D(4,1) -> D(4,0) -> L(3,0) -> U(3,1) [TELE->(3,2)!]
        // 3. 踩RING#1(4,3)传送到RING#2(7,3):
        //    BABA(3,1) -> R(4,1) -> U(4,2) -> U(4,3 => 传送至(7,3)!)
        // 4. 向右走与ROCK(8,3)互换，继续向右走到FLAG(10,3):
        //    -> R(8,3, SWAP!) -> R(9,3) -> R(10,3=FLAG!)
        PlayMoves("RRU" + "RDDDDLU" + "RUU" + "RRR");
        Assert.IsTrue(winTriggered, "Level 12 (SWAP + TELE) 应可顺利通关");
    }

    [Test]
    public void Level13_FloatLayer_IsSolvable()
    {
        LoadLevelHeadless(300024);
        // BABA(1,4):
        // 1. 先把TEXT_FLOAT(4,3)向右推到(5,3)，再从(5,2)向上推到(5,5) => BABA AND FLAG IS FLOAT!
        //    BABA(1,4) -> D(1,3) -> R(2,3) -> R(3,3) -> R(4,3) [FLOAT->(5,3)]
        //    -> D(4,2) -> R(5,2) -> U(5,3) [FLOAT->(5,4)] -> U(5,4) [FLOAT->(5,5) => BABA AND FLAG IS FLOAT!]
        // 2. 悬浮穿越WATER(6,4)和WALL(7,4)直达FLAG(9,4):
        //    -> R(6,4) -> R(7,4) -> R(8,4) -> R(9,4=FLAG!)
        PlayMoves("DRRR" + "DRUU" + "RRRR");
        Assert.IsTrue(winTriggered, "Level 13 (FLOAT分层) 应可顺利通关");
    }

    [Test]
    public void Level14_ConditionalOn_IsSolvable()
    {
        LoadLevelHeadless(300025);
        // BABA(2,4), ROCK(4,4), GRASS(7,4), ROCK IS PUSH在(4,6)(5,6)(6,6)
        // 1. 先把ROCK从(4,4)一路推到GRASS(7,4):
        //    BABA(2,4) -> R(3,4) -> R(4,4)[ROCK->5,4] -> R(5,4)[ROCK->6,4] -> R(6,4)[ROCK->7,4 on GRASS!]
        // 2. 破坏ROCK IS PUSH（把(5,6)=TEXT_IS往上推到(5,7)）:
        //    BABA(6,4) -> L(5,4) -> U(5,5) -> U(5,6) [TEXT_IS->(5,7), ROCK不再是PUSH!]
        // 3. 回到(7,4)踏上坐在草地上的ROCK → WIN!
        //    BABA(5,6) -> R(6,6)? (6,6)是TEXT_PUSH! 改为 D(5,5) -> D(5,4) -> R(6,4) -> R(7,4=ROCK on GRASS!)
        PlayMoves("RRRR" + "LUU" + "DDRR");
        Assert.IsTrue(winTriggered, "Level 14 (ON条件规则) 应可顺利通关");
    }

    [Test]
    public void Level15_WordAndMake_IsSolvable()
    {
        LoadLevelHeadless(300026);
        // 左室：BABA(1,5), KEKE(3,5), TEXT_KEKE(1,2), TEXT_MAKE(2,2), TEXT_ROCK(3,3)
        // 1. 走到(3,4)向下推TEXT_ROCK(3,3)->(3,2) => KEKE MAKE ROCK 激活！(同时回合末KEKE在(3,5)生成ROCK!)
        //    BABA(1,5) -> D(1,4) -> R(2,4) -> R(3,4) -> D(3,3) [TEXT_ROCK->(3,2), KEKE MAKE ROCK生效并生成ROCK@(3,5)!]
        // 2. 绕到(2,5)把ROCK(3,5)向右一路推进WATER(6,5)填平河流:
        //    BABA(3,3) -> L(2,3) -> U(2,4) -> U(2,5) -> R(3,5)[ROCK->4,5] -> R(4,5)[ROCK->5,5] -> R(5,5)[ROCK->6,5 SINK开桥!]
        // 3. 穿过(6,5)进入右室，从(9,5)向上推TEXT_WORD(9,6)->(9,7) 拼出 BABA IS WORD:
        //    BABA(5,5) -> R(6,5) -> R(7,5) -> R(8,5) -> R(9,5) -> U(9,6) [TEXT_WORD->(9,7) => BABA IS WORD!]
        // 4. BABA走到(9,3)紧邻(10,3)=IS (11,3)=WIN → 物理BABA拼出 BABA IS WIN → 通关!
        //    BABA(9,6) -> D(9,5) -> D(9,4) -> D(9,3 => BABA IS WIN!)
        PlayMoves("DRRD" + "LUURRR" + "RRRRU" + "DDD");
        Assert.IsTrue(winTriggered, "Level 15 (WORD + MAKE 终极谜题) 应可顺利通关");
    }
}
