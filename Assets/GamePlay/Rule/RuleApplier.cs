using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 规则应用器，监听规则变更事件，将规则动态应用到实体
/// 
/// 核心逻辑：
/// - 属性规则（NOUN IS PROPERTY）：为该名词类型的实体动态挂载/卸载对应Feature
/// - 变换规则（NOUN IS NOUN）：将该名词类型的实体变换为目标名词类型
/// 
/// 实体的"名词类型"由EntityRoleConfig.Category[0]决定
/// 实体的"当前属性"由TagManger中的"RuleProperty"标签追踪
/// </summary>
public class RuleApplier : ManagerBaseCore<RuleApplier>
{
    #region 属性名->Feature类型映射
    /// <summary>
    /// 属性名到Feature类型的映射，规则应用时根据此映射创建/移除Feature
    /// </summary>
    private static readonly Dictionary<string, System.Type> PropertyFeatureMap = new Dictionary<string, System.Type>()
    {
        { "YOU",    typeof(Feature_You) },
        { "STOP",   typeof(Feature_Stop) },
        { "PUSH",   typeof(Feature_Push) },
        { "WIN",    typeof(Feature_Win) },
        { "DEFEAT", typeof(Feature_Defeat) },
        { "HOT",    typeof(Feature_Hot) },
        { "MELT",   typeof(Feature_Melt) },
        { "SINK",   typeof(Feature_Sink) },
        { "OPEN",   typeof(Feature_Open) },
        { "SHUT",   typeof(Feature_Shut) },
        { "MOVE",   typeof(Feature_Move) },
    };
    #endregion

    #region 初始化
    public override void Initizlizairon()
    {
        RuleEngine.OnRuleChanged += OnRuleChanged;
    }
    #endregion

    #region 规则变更处理
    /// <summary>
    /// 规则变更回调，处理新增和移除的规则
    /// </summary>
    private void OnRuleChanged(RuleChangeInfo changeInfo)
    {
        foreach (var rule in changeInfo.RemovedRules)
        {
            ApplyRuleRemoved(rule);
        }
        foreach (var rule in changeInfo.AddedRules)
        {
            ApplyRuleAdded(rule);
        }
    }
    #endregion

    #region 规则应用
    /// <summary>
    /// 应用新增规则
    /// </summary>
    private void ApplyRuleAdded(Rule rule)
    {
        var entities = FindEntitiesByNoun(rule.Subject);
        foreach (var entity in entities)
        {
            if (entity == null) continue;
            ApplyRuleToEntity(entity, rule);
        }
    }

    /// <summary>
    /// 应用移除规则
    /// </summary>
    private void ApplyRuleRemoved(Rule rule)
    {
        var entities = FindEntitiesByNoun(rule.Subject);
        foreach (var entity in entities)
        {
            if (entity == null) continue;
            RemoveRuleFromEntity(entity, rule);
        }
    }

    /// <summary>
    /// 将规则应用到单个实体
    /// </summary>
    private void ApplyRuleToEntity(EmptyEntityBase entity, Rule rule)
    {
        if (rule.Type == RuleType.Property)
        {
            ApplyPropertyRule(entity, rule.Complement);
        }
        else if (rule.Type == RuleType.Transform)
        {
            ApplyTransformRule(entity, rule.Complement);
        }
    }

    /// <summary>
    /// 从单个实体移除规则
    /// </summary>
    private void RemoveRuleFromEntity(EmptyEntityBase entity, Rule rule)
    {
        if (rule.Type == RuleType.Property)
        {
            RemovePropertyRule(entity, rule.Complement);
        }
        else if (rule.Type == RuleType.Transform)
        {
            RemoveTransformRule(entity, rule.Subject);
        }
    }
    #endregion

    #region 属性规则应用/移除
    /// <summary>
    /// 应用属性规则：为实体挂载对应Feature
    /// </summary>
    private void ApplyPropertyRule(EmptyEntityBase entity, string property)
    {
        if (!PropertyFeatureMap.TryGetValue(property, out var featureType)) return;

        var existing = entity.GetFeature(featureType) as Entity_FeatureBase;
        if (existing != null) return;

        var feature = System.Activator.CreateInstance(featureType) as Entity_FeatureBase;
        if (feature != null)
        {
            entity.RegisterFeature(feature);
            entity.SelfTagManger.TagSet($"RuleProp_{property}", "1");
        }
    }

    /// <summary>
    /// 移除属性规则：从实体卸载对应Feature
    /// 需要检查是否还有其他规则赋予同一属性
    /// </summary>
    private void RemovePropertyRule(EmptyEntityBase entity, string property)
    {
        if (!PropertyFeatureMap.TryGetValue(property, out var featureType)) return;

        string noun = GetEntityNoun(entity);
        if (RuleEngine.Instance.HasProperty(noun, property)) return;

        entity.UnRegisterFeature(featureType);
        entity.SelfTagManger.TagRemove($"RuleProp_{property}");
    }
    #endregion

    #region 变换规则应用/移除
    /// <summary>
    /// 应用变换规则：将实体变换为目标名词类型
    /// </summary>
    private void ApplyTransformRule(EmptyEntityBase entity, string targetNoun)
    {
        var targetConfig = FindEntityRoleConfigByNoun(targetNoun);
        if (targetConfig == null) return;

        string oldNoun = GetEntityNoun(entity);
        entity.SelfTagManger.TagSet("TransformFrom", oldNoun);
        entity.SelfTagManger.TagSet("EntityType", targetNoun);

        entity.OnDelEntityRole();
        entity.OnCreateEntityRole(targetConfig);

        ReapplyAllRulesForEntity(entity);
    }

    /// <summary>
    /// 移除变换规则：恢复实体原始类型
    /// </summary>
    private void RemoveTransformRule(EmptyEntityBase entity, string noun)
    {
        string originalNoun = entity.SelfTagManger.TagGet("TransformFrom");
        if (string.IsNullOrEmpty(originalNoun)) return;

        var originalConfig = FindEntityRoleConfigByNoun(originalNoun);
        if (originalConfig == null) return;

        entity.SelfTagManger.TagRemove("TransformFrom");
        entity.SelfTagManger.TagSet("EntityType", originalNoun);

        entity.OnDelEntityRole();
        entity.OnCreateEntityRole(originalConfig);

        ReapplyAllRulesForEntity(entity);
    }
    #endregion

    #region 辅助方法
    /// <summary>
    /// 获取实体的名词类型（由EntityType标签决定）
    /// </summary>
    public static string GetEntityNoun(EmptyEntityBase entity)
    {
        string noun = entity.SelfTagManger.TagGet("EntityType");
        return noun ?? (entity.SelfRoleConfig?.Category?.Count > 0 ? entity.SelfRoleConfig.Category[0] : "未知");
    }

    /// <summary>
    /// 查找地图上所有指定名词类型的实体
    /// </summary>
    private List<EmptyEntityBase> FindEntitiesByNoun(string noun)
    {
        var result = new List<EmptyEntityBase>();
        foreach (var entity in GridManager.Instance.GetAllEntities())
        {
            if (GetEntityNoun(entity) == noun) result.Add(entity);
        }
        return result;
    }

    /// <summary>
    /// 根据名词类型查找EntityRoleConfig
    /// </summary>
    private EntityRoleConfig FindEntityRoleConfigByNoun(string noun)
    {
        var dict = InfoDicManager.GetDic<EntityRoleConfig>();
        if (dict == null) return null;
        foreach (var kvp in dict)
        {
            var config = kvp.Value as EntityRoleConfig;
            if (config?.Category?.Count > 0 && config.Category[0] == noun)
                return config;
        }
        return null;
    }

    /// <summary>
    /// 为实体重新应用所有当前生效规则
    /// </summary>
    private void ReapplyAllRulesForEntity(EmptyEntityBase entity)
    {
        string noun = GetEntityNoun(entity);
        var allRules = RuleEngine.Instance.GetActiveRules();
        foreach (var rule in allRules)
        {
            if (rule.Subject == noun)
            {
                ApplyRuleToEntity(entity, rule);
            }
        }
    }

    /// <summary>
    /// 静态方法：检查实体是否拥有指定属性Feature
    /// </summary>
    public static bool EntityHasProperty<T>(EmptyEntityBase entity) where T : Entity_FeatureBase, new()
    {
        return entity?.GetFeature<T>() != null;
    }
    #endregion
}
