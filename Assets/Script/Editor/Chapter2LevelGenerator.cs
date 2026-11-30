using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 第2章进阶关卡生成器（Editor工具）
/// 一键生成第2章选关枢纽(300020)及6个展示进阶机制的精心设计关卡(300021~300026)，
/// 并自动注册Addressables、更新EntityLevelConfig映射及在第1章选关页放置月亮传送门
/// </summary>
public static class Chapter2LevelGenerator
{
    // 常用实体配置ID常量（与Assets/Settings/EntityRoleConfig/*.asset一致）
    private const int E_BABA = 100003;
    private const int E_KEKE = 100004;
    private const int E_FLAG = 100006;
    private const int E_WALL = 100007;
    private const int E_WATER = 100008;
    private const int E_LAVA = 100009;
    private const int E_GRASS = 100010;
    private const int E_KEY = 100014;
    private const int E_DOOR = 100015;
    private const int E_STAR = 100022;
    private const int E_MOON = 100023;
    private const int E_GHOST = 100026;
    private const int E_RING = 100043;
    private const int E_CROWN = 100058;
    private const int E_ROCK = 100073;
    private const int E_EXIT = 100083;
    private const int E_MENU = 100084;

    private const int T_BABA = 200002;
    private const int T_KEKE = 200003;
    private const int T_ROCK = 200004;
    private const int T_FLAG = 200005;
    private const int T_WALL = 200006;
    private const int T_WATER = 200007;
    private const int T_LAVA = 200008;
    private const int T_GRASS = 200009;
    private const int T_KEY = 200013;
    private const int T_DOOR = 200014;
    private const int T_RING = 200042;
    private const int T_ALL = 200072;
    private const int T_EXIT = 200073;

    private const int O_IS = 300002;
    private const int O_AND = 300003;
    private const int O_ON = 300005;
    private const int O_NOT = 300011;
    private const int O_MAKE = 300012;

    private const int P_YOU = 400002;
    private const int P_WIN = 400003;
    private const int P_STOP = 400004;
    private const int P_PUSH = 400005;
    private const int P_HOT = 400007;
    private const int P_MELT = 400008;
    private const int P_SINK = 400009;
    private const int P_OPEN = 400010;
    private const int P_SHUT = 400011;
    private const int P_FLOAT = 400013;
    private const int P_SWAP = 400016;
    private const int P_PULL = 400017;
    private const int P_TELE = 400020;
    private const int P_WORD = 400026;
    private const int P_LEVEL = 400034;
    private const int P_CLOSE = 400035;

    [MenuItem("Tools/关卡/生成第2章进阶关卡(10-15)")]
    public static void GenerateAll()
    {
        DataDict<EntityRoleConfig>.RenewData();
        DataDict<LevelConfig>.RenewData();
        DataDict<EntityLevelConfig>.RenewData();

        CreateChapter2Hub();
        CreateLevel10_NotAndHotMelt();
        CreateLevel11_PullAndOpenShut();
        CreateLevel12_SwapAndTele();
        CreateLevel13_FloatLayer();
        CreateLevel14_ConditionalOn();
        CreateLevel15_WordAndMake();

        AddChapter2PortalToChapter1Hub();
        UpdateEntityLevelMappings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        DataDict<LevelConfig>.RenewData();
        DataDict<EntityLevelConfig>.RenewData();
        Debug.Log("[Chapter2LevelGenerator] 第2章枢纽(300020)及关卡10~15(300021~300026)全部生成完毕！");
    }

    #region 辅助构建器
    private class LevelBuilder
    {
        private readonly LevelConfig config;
        private readonly Dictionary<Vector2Int, List<int>> cells = new Dictionary<Vector2Int, List<int>>();

        public LevelBuilder(int id, string name, string lore, int width, int height, params int[] prereqs)
        {
            config = new LevelConfig
            {
                ID = id,
                LevelName = name,
                LoreInfo = lore,
                MapWidth = width,
                MapHeight = height,
                PrerequisiteLevelIds = new List<int>(prereqs),
                CellConfigs = new List<MapCellConfig>()
            };
        }

        public LevelBuilder Put(int x, int y, int entityId)
        {
            var pos = new Vector2Int(x, y);
            if (!cells.ContainsKey(pos)) cells[pos] = new List<int>();
            cells[pos].Add(entityId);
            return this;
        }

        public LevelBuilder Row(int xStart, int xEnd, int y, int entityId)
        {
            for (int x = xStart; x <= xEnd; x++) Put(x, y, entityId);
            return this;
        }

        public LevelBuilder Col(int x, int yStart, int yEnd, int entityId)
        {
            for (int y = yStart; y <= yEnd; y++) Put(x, y, entityId);
            return this;
        }

        public LevelBuilder RuleH(int x, int y, params int[] ids)
        {
            for (int i = 0; i < ids.Length; i++) Put(x + i, y, ids[i]);
            return this;
        }

        public void Save()
        {
            int idx = 0;
            foreach (var kvp in cells)
            {
                config.CellConfigs.Add(new MapCellConfig
                {
                    ID = idx++,
                    PosX = kvp.Key.x,
                    PosY = kvp.Key.y,
                    EntityConfigIds = kvp.Value
                });
            }
            ISaveDataSerialization.CreateOrUpdate(config);
        }
    }
    #endregion

    #region 300020: 第2章 进阶法则枢纽
    private static void CreateChapter2Hub()
    {
        var b = new LevelBuilder(300020, "第2章 - 进阶法则", "探索NOT/PULL/OPEN/SWAP/TELE/FLOAT/ON/WORD/MAKE的全新谜题", 12, 8);
        // 返回第1章(STAR) 与 主菜单(MENU) 与 退出(EXIT)
        b.Put(0, 7, E_STAR);
        b.Put(0, 5, E_MENU);
        b.Put(11, 6, E_EXIT);

        // 6个进阶关卡传送门（按3x2整齐排列）
        b.Put(3, 5, E_LAVA);   // Level 10: 否定的艺术 (NOT + HOT/MELT)
        b.Put(5, 5, E_KEY);    // Level 11: 牵引解锁 (PULL + OPEN/SHUT)
        b.Put(7, 5, E_RING);   // Level 12: 移形换影 (SWAP + TELE)
        b.Put(3, 3, E_GHOST);  // Level 13: 凌波微步 (FLOAT分层)
        b.Put(5, 3, E_GRASS);  // Level 14: 条件法则 (ON条件规则)
        b.Put(7, 3, E_CROWN);  // Level 15: 万物皆言 (WORD + MAKE)

        // 玩家起始位置
        b.Put(5, 1, E_BABA);

        // 枢纽规则
        b.RuleH(9, 7, T_EXIT, O_IS, P_CLOSE);
        b.RuleH(9, 2, T_ALL, O_IS, P_LEVEL);
        b.RuleH(9, 0, T_BABA, O_IS, P_YOU);
        b.Save();
    }
    #endregion

    #region 300021: Level 10 - 否定的艺术 (NOT + HOT/MELT)
    private static void CreateLevel10_NotAndHotMelt()
    {
        var b = new LevelBuilder(300021, "level - 10 否定的艺术", "用NOT覆盖炽热的岩浆规则", 11, 9);
        // 顶部锁定规则栏（被y=7一整排WALL隔绝）
        b.RuleH(0, 8, T_LAVA, O_IS, P_HOT);
        b.RuleH(4, 8, T_BABA, O_IS, P_MELT);
        b.RuleH(8, 8, T_WALL, O_IS, P_STOP);
        b.Row(0, 10, 7, E_WALL);

        // 底部角落规则
        b.RuleH(0, 0, T_BABA, O_IS, P_YOU);
        b.RuleH(8, 0, T_FLAG, O_IS, P_WIN);

        // 岩浆河阻断右侧
        b.Col(7, 1, 6, E_LAVA);
        b.Put(9, 4, E_FLAG);

        // 左侧房间：BABA 与 可推动的 LAVA / IS / NOT / HOT
        b.Put(2, 4, E_BABA);
        b.Put(2, 3, T_LAVA);
        b.Put(4, 4, O_IS);
        b.Put(5, 5, O_NOT);
        b.Put(6, 4, P_HOT);

        b.Save();
    }
    #endregion

    #region 300022: Level 11 - 牵引解锁 (PULL + OPEN/SHUT)
    private static void CreateLevel11_PullAndOpenShut()
    {
        var b = new LevelBuilder(300022, "level - 11 牵引解锁", "利用PULL将困在死胡同里的钥匙拉出，再改为PUSH开启大门", 11, 9, 300021);
        // 顶部锁定规则栏
        b.RuleH(0, 8, T_WALL, O_IS, P_STOP);
        b.RuleH(4, 8, T_DOOR, O_IS, P_SHUT);
        b.RuleH(8, 8, T_KEY, O_IS, P_OPEN);
        b.Row(0, 10, 7, E_WALL);

        // 底部锁定规则
        b.RuleH(0, 0, T_DOOR, O_IS, P_STOP);
        b.RuleH(8, 0, T_FLAG, O_IS, P_WIN);

        // 右侧墙与锁门
        b.Col(7, 1, 3, E_WALL);
        b.Put(7, 4, E_DOOR);
        b.Col(7, 5, 6, E_WALL);
        b.Put(9, 4, E_FLAG);

        // 左侧死胡同口袋（仅向右开口），KEY困在(1,4)
        b.Put(0, 3, E_WALL); b.Put(1, 3, E_WALL); b.Put(2, 3, E_WALL);
        b.Put(0, 4, E_WALL);
        b.Put(0, 5, E_WALL); b.Put(1, 5, E_WALL); b.Put(2, 5, E_WALL);
        b.Put(1, 4, E_KEY);

        // 主房间：BABA + BABA IS YOU + KEY IS PULL + 备用PUSH
        b.Put(4, 4, E_BABA);
        b.RuleH(3, 6, T_BABA, O_IS, P_YOU);
        b.RuleH(3, 2, T_KEY, O_IS, P_PULL);
        b.Put(5, 1, P_PUSH);

        b.Save();
    }
    #endregion

    #region 300023: Level 12 - 移形换影 (SWAP + TELE)
    private static void CreateLevel12_SwapAndTele()
    {
        var b = new LevelBuilder(300023, "level - 12 移形换影", "激活TELE传送门跨越绝壁，再用SWAP与巨石互换身位", 11, 9, 300022);
        // 顶部锁定规则栏
        b.RuleH(0, 8, T_WALL, O_IS, P_STOP);
        b.RuleH(4, 8, T_FLAG, O_IS, P_WIN);
        b.RuleH(8, 8, T_BABA, O_IS, P_YOU);
        b.Row(0, 10, 7, E_WALL);

        // 中央实心绝壁
        b.Col(5, 0, 6, E_WALL);

        // 左侧区域：BABA + RING#1 + ROCK IS STOP (可改为SWAP) + RING IS [TELE]
        b.Put(1, 3, E_BABA);
        b.Put(4, 3, E_RING);
        b.RuleH(1, 5, T_ROCK, O_IS, P_STOP);
        b.Put(3, 4, P_SWAP);
        b.RuleH(1, 2, T_RING, O_IS);
        b.Put(3, 1, P_TELE);

        // 右侧区域：RING#2 + ROCK整列屏障 + FLAG
        b.Put(7, 3, E_RING);
        b.Col(8, 0, 6, E_ROCK);
        b.Put(10, 3, E_FLAG);

        b.Save();
    }
    #endregion

    #region 300024: Level 13 - 凌波微步 (FLOAT分层)
    private static void CreateLevel13_FloatLayer()
    {
        var b = new LevelBuilder(300024, "level - 13 凌波微步", "悬浮实体免疫水面与地面障碍，但也只能与同层物体碰触！", 11, 9, 300023);
        // 底部角落锁定规则
        b.RuleH(0, 0, T_WATER, O_IS, P_SINK);
        b.RuleH(4, 0, T_BABA, O_IS, P_YOU);
        b.RuleH(8, 0, T_WALL, O_IS, P_STOP);

        // 右上角锁定FLAG IS WIN
        b.RuleH(8, 8, T_FLAG, O_IS, P_WIN);

        // 护城河与高墙封锁右侧
        b.Col(6, 1, 8, E_WATER);
        b.Col(7, 1, 8, E_WALL);
        b.Put(9, 4, E_FLAG);

        // 左侧区域：BABA + (BABA AND FLAG IS) + 待推入的FLOAT
        b.Put(1, 4, E_BABA);
        b.RuleH(1, 5, T_BABA, O_AND, T_FLAG, O_IS);
        b.Put(4, 3, P_FLOAT);

        b.Save();
    }
    #endregion

    #region 300025: Level 14 - 条件法则 (ON条件规则)
    private static void CreateLevel14_ConditionalOn()
    {
        var b = new LevelBuilder(300025, "level - 14 条件法则", "石头落在草地上才成为终点——但你得想办法别把它推走", 11, 9, 300024);
        // 底部锁定条件规则与YOU
        b.RuleH(0, 0, T_ROCK, O_ON, T_GRASS, O_IS, P_WIN);
        b.RuleH(8, 0, T_BABA, O_IS, P_YOU);

        // 顶部锁定WALL IS STOP
        b.RuleH(0, 8, T_WALL, O_IS, P_STOP);

        // 中央可破坏的 ROCK IS PUSH
        b.RuleH(4, 6, T_ROCK, O_IS, P_PUSH);

        // 实体布局
        b.Put(2, 4, E_BABA);
        b.Put(4, 4, E_ROCK);
        b.Put(7, 4, E_GRASS);

        b.Save();
    }
    #endregion

    #region 300026: Level 15 - 万物皆言 (WORD + MAKE 终极谜题)
    private static void CreateLevel15_WordAndMake()
    {
        var b = new LevelBuilder(300026, "level - 15 万物皆言", "先让KEKE制造石头填平河流，再让自己化身为文字亲手拼出胜利！", 13, 9, 300025);
        // 顶部边界：左侧锁定规则，右侧墙体封顶防止TEXT_BABA被推下去
        b.RuleH(0, 8, T_WATER, O_IS, P_SINK);
        b.RuleH(3, 8, T_ROCK, O_IS, P_PUSH);
        b.Row(6, 12, 8, E_WALL);

        // 底部锁定规则
        b.RuleH(0, 0, T_BABA, O_IS, P_YOU);
        b.RuleH(10, 0, T_WALL, O_IS, P_STOP);

        // 中央水河（x=6, y=1..7）隔开左右两室
        b.Col(6, 1, 7, E_WATER);

        // 左室：BABA + KEKE + KEKE MAKE [ROCK]
        b.Put(1, 5, E_BABA);
        b.Put(3, 5, E_KEKE);
        b.RuleH(1, 2, T_KEKE, O_MAKE);
        b.Put(3, 3, T_ROCK);

        // 右室：紧贴顶部WALL的 BABA IS [WORD]，以及独立等待主语的 IS WIN
        b.RuleH(7, 7, T_BABA, O_IS);
        b.Put(9, 6, P_WORD);
        b.RuleH(10, 3, O_IS, P_WIN);

        b.Save();
    }
    #endregion

    #region 第1章枢纽入口 & EntityLevelConfig映射
    private static void AddChapter2PortalToChapter1Hub()
    {
        var hub = DataDict<LevelConfig>.IdToData.TryGetValue(300001, out var cfg) ? cfg : null;
        if (hub == null) return;

        // 检查是否已放置MOON传送门
        foreach (var cell in hub.CellConfigs)
        {
            if (cell != null && cell.EntityConfigIds != null && cell.EntityConfigIds.Contains(E_MOON))
                return;
        }

        hub.CellConfigs.Add(new MapCellConfig
        {
            ID = hub.CellConfigs.Count,
            PosX = 8,
            PosY = 4,
            EntityConfigIds = new List<int> { E_MOON }
        });
        ISaveDataSerialization.CreateOrUpdate(hub);
    }

    private static void UpdateEntityLevelMappings()
    {
        var mappingConfig = EntityLevelConfig.GetOrCreate();
        var pairs = new (string noun, int levelId)[]
        {
            ("MOON", 300020),
            ("LAVA", 300021),
            ("KEY", 300022),
            ("RING", 300023),
            ("GHOST", 300024),
            ("GRASS", 300025),
            ("CROWN", 300026),
        };

        foreach (var (noun, levelId) in pairs)
        {
            bool found = false;
            foreach (var m in mappingConfig.Mappings)
            {
                if (string.Equals(m.EntityNoun, noun, System.StringComparison.OrdinalIgnoreCase))
                {
                    m.TargetLevelId = levelId;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                mappingConfig.Mappings.Add(new EntityLevelMapping
                {
                    EntityNoun = noun,
                    TargetLevelId = levelId
                });
            }
        }

        mappingConfig.Mappings.Sort((a, b) =>
            string.Compare(a.EntityNoun, b.EntityNoun, System.StringComparison.OrdinalIgnoreCase));
        ISaveDataSerialization.CreateOrUpdate(mappingConfig);
    }
    #endregion
}
