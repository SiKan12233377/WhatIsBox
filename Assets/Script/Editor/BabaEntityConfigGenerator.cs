using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BabaEntityConfigGenerator
{
    private const string SpriteBase = "Assets/Arts/Icon/Baba is you/";

    [MenuItem("Tools/Baba相关脚本/生成Baba拥有的实体配置")]
    public static void GenerateAll()
    {
        int count = 0;

        #region 实体对象 (prefix 1)
        string[] entities = new[]
        {
            "BABA", "KEKE", "ROCK", "FLAG", "WALL",
            "WATER", "LAVA", "GRASS", "SKULL", "FLOWER",
            "HEDGE", "KEY", "DOOR", "ALGAE", "DUST",
            "ASH", "CLIFF", "CRAB", "JELLY", "STAR",
            "MOON", "SUN", "BUBBLE", "GHOST", "IT",
            "ME", "MIKE", "FUNGUS", "TREE", "STUMP",
            "BOLT", "DRUM", "FENCE", "FRUIT", "HOUSE",
            "LEAF", "LINE", "LOVE", "MONSTER", "PIPE",
            "RING", "ROBOT", "ROPE", "TILE", "TRAIN",
            "UFO", "VINE", "BELT", "CUP", "DOT",
            "BIRD", "BUG", "CAKE", "CASH", "COG",
            "CROWN", "EAR", "EYE", "FIST", "FOOT",
            "HAND", "HEAD", "LEG", "LIP", "NECK",
            "NOSE", "PAW", "PEAK", "SHOE", "TOOTH"
        };
        foreach (var name in entities)
            count += CreateEntity(name, null, new List<string> { "实体", name }, Color.green);
        #endregion

        #region 文字名词 (prefix 2)
        foreach (var name in entities)
            count += CreateTextNoun(name, null);

        // 特殊名词：ALL没有对应的实体对象，只有文字块
        // ALL IS X 表示地图上所有非文字块实体都获得属性X
        count += CreateTextNoun(Rule.NOUN_ALL, null);
        #endregion

        #region 文字连接词 (prefix 3)
        string[] operators = new[]
        {
            "IS", "AND", "HAS", "ON", "NEAR",
            "FACING", "BESIDE", "ABOVE", "BELOW",
            "NOT", "MAKE"
        };
        foreach (var op in operators)
            count += CreateTextOperator(op, null);
        #endregion

        #region 文字属性 (prefix 4)
        var properties = new (string name, string feature)[]
        {
            ("YOU", "Feature_You"),
            ("WIN", "Feature_Win"),
            ("STOP", "Feature_Stop"),
            ("PUSH", "Feature_Push"),
            ("DEFEAT", "Feature_Defeat"),
            ("HOT", "Feature_Hot"),
            ("MELT", "Feature_Melt"),
            ("SINK", "Feature_Sink"),
            ("OPEN", "Feature_Open"),
            ("SHUT", "Feature_Shut"),
            ("MOVE", "Feature_Move"),
            ("FLOAT", "Feature_Float"),
            ("FALL", "Feature_Fall"),
            ("SHIFT", "Feature_Shift"),
            ("SWAP", "Feature_Swap"),
            ("PULL", "Feature_Pull"),
            ("WEAK", "Feature_Weak"),
            ("MORE", "Feature_More"),
            ("TELE", "Feature_Tele"),
            ("CHILL", "Feature_Chill"),
            ("IDLE", "Feature_Idle"),
            ("FALLUP", "Feature_FallUp"),
            ("FALLRIGHT", "Feature_FallRight"),
            ("FALLLEFT", "Feature_FallLeft"),
            ("WORD", "Feature_Word"),
            ("REVERSE", "Feature_Reverse"),
            ("UP", "Feature_Up"),
            ("DOWN", "Feature_Down"),
            ("LEFT", "Feature_Left"),
            ("RIGHT", "Feature_Right"),
            ("NOUN", "Feature_Noun"),
            ("PROPERTY", "Feature_Property")
        };
        foreach (var prop in properties)
            count += CreateTextProperty(prop.name, null, prop.feature);
        #endregion

        DataDict<EntityRoleConfig>.RenewData();
        Debug.Log($"[BabaConfigGenerator] 完成，共生成 {count} 个配置");
    }

    private static bool Exists(string coreName)
    {
        foreach (var c in DataDict<EntityRoleConfig>.DataList)
            if (c.CoreName == coreName) return true;
        return false;
    }

    private static int CreateEntity(string name, string spriteFile, List<string> categories, Color color)
    {
        if (Exists(name)) return 0;
        int id = MainEditor.GetNextIdInSegment<EntityRoleConfig>(1);
        var config = new EntityRoleConfig
        {
            ID = id,
            CoreName = name,
            LoreInfo = $"{name}实体",
            Category = categories,
            DisplayColor = color,
            Icon = LoadSprite(spriteFile)
        };
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityRoleConfig>.RenewData();
        return 1;
    }

    private static int CreateTextNoun(string nounValue, string spriteFile)
    {
        string coreName = $"TEXT_{nounValue}";
        if (Exists(coreName)) return 0;
        int id = MainEditor.GetNextIdInSegment<EntityRoleConfig>(2);
        var config = new EntityRoleConfig
        {
            ID = id,
            CoreName = $"TEXT_{nounValue}",
            LoreInfo = $"文字块-名词-{nounValue}",
            Category = new List<string> { "文字", "文字/名词", $"文字/名词/{nounValue}" },
            DisplayColor = Color.yellow,
            Icon = LoadSprite(spriteFile)
        };
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityRoleConfig>.RenewData();
        return 1;
    }

    private static int CreateTextOperator(string opValue, string spriteFile)
    {
        string coreName = $"TEXT_{opValue}";
        if (Exists(coreName)) return 0;
        int id = MainEditor.GetNextIdInSegment<EntityRoleConfig>(3);
        var config = new EntityRoleConfig
        {
            ID = id,
            CoreName = $"TEXT_{opValue}",
            LoreInfo = $"文字块-连接词-{opValue}",
            Category = new List<string> { "文字", "文字/连接词", $"文字/连接词/{opValue}" },
            DisplayColor = Color.yellow,
            Icon = LoadSprite(spriteFile)
        };
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityRoleConfig>.RenewData();
        return 1;
    }

    private static int CreateTextProperty(string propValue, string spriteFile, string featureTypeName)
    {
        string coreName = $"TEXT_{propValue}";
        if (Exists(coreName)) return 0;
        int id = MainEditor.GetNextIdInSegment<EntityRoleConfig>(4);
        var config = new EntityRoleConfig
        {
            ID = id,
            CoreName = $"TEXT_{propValue}",
            LoreInfo = $"文字块-属性-{propValue}",
            Category = new List<string> { "文字", "文字/属性", $"文字/属性/{propValue}" },
            DisplayColor = Color.yellow,
            FeatureTypeName = featureTypeName,
            Icon = LoadSprite(spriteFile)
        };
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityRoleConfig>.RenewData();
        return 1;
    }

    private static Sprite LoadSprite(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteBase}{fileName}.png");
    }
}
