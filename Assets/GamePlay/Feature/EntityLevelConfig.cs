using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 实体-关卡映射配置，定义实体名词到目标关卡ID的映射关系
/// 替代旧版Level_xxx标签方式，提供结构化的可视化编辑
/// 例如：DOOR → 500002，表示拥有LEVEL特性的DOOR实体碰触YOU时跳转到关卡500002
/// </summary>
[System.Serializable]
public class EntityLevelConfig : ISaveDataSerialization
{
    /// <summary>全局配置固定ID，使用prefix=6段</summary>
    public const int GLOBAL_CONFIG_ID = 600001;

    /// <summary>
    /// 实体-关卡映射条目列表
    /// </summary>
    [LabelText("映射列表")]
    [ListDrawerSettings(
        DefaultExpandedState = true,
        ShowItemCount = true,
        NumberOfItemsPerPage = 20,
        CustomAddFunction = "CreateNewMapping")]
    public List<EntityLevelMapping> Mappings = new List<EntityLevelMapping>();

    #region ISaveDataSerialization
    public override string GetUrl(long id) => $"Assets/Settings/EntityLevelConfig/EntityLevelConfig_{id}.asset";
    public override long GetId() => GLOBAL_CONFIG_ID;
    public override string GetTag() => this.GetType().ToString();
    public override string ToString() => "实体关卡映射配置";
    public override IEnumerable<string> GetCategoryList() => new List<string>() { "配置" };
    #endregion

    #region 查询
    /// <summary>
    /// 根据实体名词查找目标关卡ID，找不到返回-1
    /// 匹配时统一转大写比较
    /// </summary>
    public int GetTargetLevelId(string entityNoun)
    {
        if (Mappings == null || string.IsNullOrEmpty(entityNoun)) return -1;
        string upperNoun = entityNoun.ToUpperInvariant();
        foreach (var mapping in Mappings)
        {
            if (mapping.EntityNoun.ToUpperInvariant() == upperNoun)
                return mapping.TargetLevelId;
        }
        return -1;
    }

    /// <summary>
    /// 获取或创建全局配置实例
    /// 首次访问时自动创建SO资产
    /// </summary>
    public static EntityLevelConfig GetOrCreate()
    {
        var config = DataDict<EntityLevelConfig>.IdToData.TryGetValue(GLOBAL_CONFIG_ID, out var c) ? c : default;
        if (config != null) return config;

        config = new EntityLevelConfig();
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityLevelConfig>.RenewData();
        Debug.Log("[EntityLevelConfig] 自动创建全局配置");
        return config;
    }
    #endregion

    #region 编辑器辅助
    /// <summary>
    /// ListDrawerSettings的CustomAddFunction，创建新映射条目
    /// </summary>
    private EntityLevelMapping CreateNewMapping()
    {
        return new EntityLevelMapping { EntityNoun = "", TargetLevelId = -1 };
    }
    #endregion
}

/// <summary>
/// 单条实体-关卡映射：实体名词 → 目标关卡ID
/// </summary>
[System.Serializable]
public class EntityLevelMapping
{
    /// <summary>实体名词（如DOOR、KEY），匹配时统一转大写</summary>
    [HorizontalGroup("Row", Width = 0.5f)]
    [LabelText("实体名词")]
    public string EntityNoun = "";

    /// <summary>目标关卡ID，对应LevelConfig的ID</summary>
    [HorizontalGroup("Row")]
    [LabelText("目标关卡ID")]
    public int TargetLevelId = -1;
}
