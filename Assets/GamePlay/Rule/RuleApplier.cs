using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 规则应用器，监听规则变更事件，将规则动态应用到实体
/// 
/// 核心逻辑：
/// - 属性规则（NOUN IS PROPERTY）：为该名词类型的实体动态挂载/卸载对应Feature
/// - 变换规则（NOUN IS NOUN）：将该名词类型的实体变换为目标名词类型
/// 
/// 实体的"名词类型"由EntityRoleConfig.Category决定
/// 实体的"当前属性"由TagManger中的"RuleProperty"标签追踪
/// </summary>
public class RuleApplier : ManagerBase<RuleApplier>
{
    #region 属性名->Feature类型映射
    /// <summary>
    /// 属性名到Feature类型的映射，运行时从所有文字/属性实体的EntityRoleConfig中自动构建
    /// 策划在EntityRoleConfig上设置FeatureTypeName即可，无需额外配置表
    /// </summary>
    private Dictionary<string, System.Type> propertyFeatureMap = new Dictionary<string, System.Type>();
    #endregion

    #region 调试信息
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("属性映射数")]
    public int DebugPropertyMapCount => propertyFeatureMap.Count;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("属性→Feature映射")]
    public Dictionary<string, string> DebugPropertyFeatureMap
    {
        get
        {
            var dict = new Dictionary<string, string>();
            foreach (var kvp in propertyFeatureMap) dict[kvp.Key] = kvp.Value.Name;
            return dict;
        }
    }
    #endregion

    #region 初始化
    public override void Initizlizairon()
    {
        RuleEngine.OnRuleChanged += OnRuleChanged;
        BuildPropertyFeatureMap();
    }

    private void OnDestroy()
    {
        RuleEngine.OnRuleChanged -= OnRuleChanged;
    }
    #endregion

    #region 属性→Feature映射构建
    /// <summary>
    /// 从所有文字/属性类型的EntityRoleConfig中自动构建属性→Feature映射
    /// 策划在EntityRoleConfig上设置FeatureTypeName字段即可
    /// </summary>
    public void BuildPropertyFeatureMap()
    {
        propertyFeatureMap.Clear();

        var allConfigs = DataDict<EntityRoleConfig>.DataList;
        foreach (var item in allConfigs)
        {
            var config = item as EntityRoleConfig;
            if (config == null) continue;

            var textInfo = TextBlockParseTools.ParseFromCategory(config);
            if (textInfo == null || textInfo.TextType != TextType.Property) continue;

            if (string.IsNullOrEmpty(config.FeatureTypeName) || config.FeatureTypeName == nameof(Feature_None))
            {
                continue;
            }

            var featureType = FindFeatureType(config.FeatureTypeName);
            if (featureType == null)
            {
                Debug.LogWarning($"[RuleApplier] 未找到Feature类: {config.FeatureTypeName}（实体 {config.CoreName}）");
                continue;
            }

            propertyFeatureMap[textInfo.TextValue] = featureType;
            Debug.Log($"[RuleApplier] 属性绑定: {textInfo.TextValue} → {config.FeatureTypeName}");
        }

        if (propertyFeatureMap.Count == 0)
        {
            Debug.LogWarning("[RuleApplier] 未找到任何属性绑定，请在文字/属性实体的EntityRoleConfig中设置FeatureTypeName");
        }
    }

    /// <summary>
    /// 通过类名查找Feature类型（在所有已加载程序集中搜索）
    /// </summary>
    private System.Type FindFeatureType(string typeName)
    {
        foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                var type = assembly.GetType(typeName);
                if (type != null && type.IsSubclassOf(typeof(EntityRulePropertyFeature)) && !type.IsAbstract)
                    return type;

                foreach (var t in assembly.GetTypes())
                {
                    if (t.Name == typeName && t.IsSubclassOf(typeof(EntityRulePropertyFeature)) && !t.IsAbstract)
                        return t;
                }
            }
            catch { }
        }
        return null;
    }
    #endregion

    #region 规则变更处理
    /// <summary>
    /// 规则变更回调，处理新增和移除的规则
    /// </summary>
    private void OnRuleChanged(RuleChangeInfo changeInfo)
    {
        // 先处理属性规则的增删
        foreach (var rule in changeInfo.RemovedRules)
        {
            if (rule.Type == RuleType.Property)
            {
                ApplyRuleRemoved(rule);
                Debug.Log($"[RuleApplier] 规则变更: -{rule}");
            }
        }
        foreach (var rule in changeInfo.AddedRules)
        {
            if (rule.Type == RuleType.Property)
            {
                ApplyRuleAdded(rule);
                Debug.Log($"[RuleApplier] 规则变更: +{rule}");
            }
        }

        // 变换规则需要批量处理：同一名词可能有多个变换目标
        ApplyTransformRulesBatch(changeInfo);
    }
    #endregion

    #region 规则应用
    /// <summary>
    /// 应用新增规则（仅属性规则，变换规则走批量处理）
    /// </summary>
    private void ApplyRuleAdded(Rule rule)
    {
        // 否定规则不直接应用到实体，而是通过HasProperty查询时排除
        if (rule.IsNegated) return;

        // 条件规则暂不直接应用，需要运行时条件检查
        if (rule.Type == RuleType.ConditionalProperty || rule.Type == RuleType.ConditionalTransform)
            return;

        // HAS/MAKE规则暂不直接应用到实体，需要特殊处理
        if (rule.Type == RuleType.Has || rule.Type == RuleType.Make)
            return;

        // 变换规则走批量处理，此处不处理
        if (rule.Type == RuleType.Transform) return;

        var entities = FindEntitiesByNoun(rule.Subject);
        foreach (var entity in entities)
        {
            if (entity == null) continue;
            ApplyRuleToEntity(entity, rule);
        }
    }

    /// <summary>
    /// 应用移除规则（仅属性规则，变换规则走批量处理）
    /// </summary>
    private void ApplyRuleRemoved(Rule rule)
    {
        if (rule.IsNegated) return;
        if (rule.Type == RuleType.ConditionalProperty || rule.Type == RuleType.ConditionalTransform)
            return;
        if (rule.Type == RuleType.Has || rule.Type == RuleType.Make)
            return;
        if (rule.Type == RuleType.Transform) return;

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
    }
    #endregion

    #region 属性规则应用/移除
    /// <summary>
    /// 应用属性规则：为实体挂载对应Feature
    /// </summary>
    private void ApplyPropertyRule(EmptyEntityBase entity, string property)
    {
        if (!propertyFeatureMap.TryGetValue(property, out var featureType)) return;

        var existing = entity.GetFeature(featureType) as Entity_FeatureBase;
        if (existing != null) return;

        var feature = entity.RegisterFeature(featureType);
        if (feature != null)
        {
            entity.SelfTagManger.TagSet($"RuleProp_{property}", "1");
        }
    }

    /// <summary>
    /// 移除属性规则：从实体卸载对应Feature
    /// 需要检查是否还有其他规则赋予同一属性
    /// </summary>
    private void RemovePropertyRule(EmptyEntityBase entity, string property)
    {
        if (!propertyFeatureMap.TryGetValue(property, out var featureType)) return;

        string noun = GetEntityNoun(entity);
        if (RuleEngine.Instance.HasProperty(noun, property)) return;

        entity.UnRegisterFeature(featureType);
        entity.SelfTagManger.TagRemove($"RuleProp_{property}");
    }
    #endregion

    #region 变换规则批量处理
    /// <summary>
    /// 变换规则批量处理入口
    /// 
    /// 变换规则（NOUN IS NOUN）的特殊性：
    /// - 同一名词可能同时有多条变换规则（如 FLAG IS WALL + FLAG IS BABA）
    /// - 此时应在原位置同时生成WALL和BABA，然后销毁原始FLAG
    /// - 因此不能逐条应用，需要批量收集所有变换目标后统一处理
    /// 
    /// 处理流程：
    /// 1. 收集所有当前生效的变换规则，按名词分组
    /// 2. 对每个有变换规则的名词，找到其所有实体
    /// 3. 对每个实体：为每个变换目标在原位置新建实体，然后销毁原始实体
    /// 4. 新建的实体需要应用当前生效的属性规则
    /// </summary>
    private void ApplyTransformRulesBatch(RuleChangeInfo changeInfo)
    {
        var allRules = RuleEngine.Instance.GetActiveRules();

        // 收集所有当前生效的变换规则，按名词分组
        var nounToTargets = new Dictionary<string, List<string>>();
        foreach (var rule in allRules)
        {
            if (rule.Type != RuleType.Transform || rule.IsNegated) continue;
            if (!nounToTargets.ContainsKey(rule.Subject))
                nounToTargets[rule.Subject] = new List<string>();
            nounToTargets[rule.Subject].Add(rule.Complement);
        }

        // 对每个有变换规则的名词，处理其所有实体
        foreach (var kvp in nounToTargets)
        {
            string noun = kvp.Key;
            var targets = kvp.Value;

            var entities = FindEntitiesByNoun(noun);
            foreach (var entity in entities)
            {
                if (entity == null) continue;
                ApplyTransformToEntity(entity, noun, targets);
            }
        }
    }

    /// <summary>
    /// 对单个实体应用所有变换目标
    /// 在实体原位置为每个变换目标新建实体，然后销毁原始实体
    /// </summary>
    private void ApplyTransformToEntity(EmptyEntityBase entity, string originalNoun, List<string> targetNouns)
    {
        var pos = GridManager.Instance.GetEntityPos(entity);
        if (pos.x < 0) return;

        // 为每个变换目标在原位置新建实体
        foreach (var targetNoun in targetNouns)
        {
            var targetConfig = FindEntityRoleConfigByNoun(targetNoun);
            if (targetConfig == null) continue;

            var newEntity = LevelManager.Instance.CreateEntity(targetConfig, pos);
            if (newEntity != null)
            {
                newEntity.SelfTagManger.TagSet("TransformFrom", originalNoun);

                ReapplyAllRulesForEntity(newEntity);
            }
        }

        // 销毁原始实体
        LevelManager.Instance.DestroyEntity(entity);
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
    /// 特殊处理：当noun为ALL时，返回所有非文字块实体
    /// </summary>
    private List<EmptyEntityBase> FindEntitiesByNoun(string noun)
    {
        var result = new List<EmptyEntityBase>();
        foreach (var entity in GridManager.Instance.GetAllEntities())
        {
            if (entity == null) continue;

            if (noun == Rule.NOUN_ALL)
            {
                // ALL匹配所有非文字块实体（文字块自身不参与ALL规则）
                if (entity.GetFeature<TextBlockFeature>() == null)
                    result.Add(entity);
            }
            else if (GetEntityNoun(entity) == noun)
            {
                result.Add(entity);
            }
        }
        return result;
    }

    /// <summary>
    /// 根据名词类型查找EntityRoleConfig
    /// </summary>
    public static EntityRoleConfig FindEntityRoleConfigByNoun(string noun)
    {
        if (!DataDict<EntityRoleConfig>.CategoryToData.TryGetValue(noun, out var list)) return null;
        foreach (var item in list)
        {
            if (item is EntityRoleConfig config) return config;
        }
        return null;
    }

    /// <summary>
    /// 为实体重新应用所有当前生效规则
    /// 同时检查ALL规则：ALL IS X 也会应用到该实体
    /// </summary>
    public static void ReapplyAllRulesForEntity(EmptyEntityBase entity)
    {
        string noun = GetEntityNoun(entity);
        var allRules = RuleEngine.Instance.GetActiveRules();
        var self = Instance;
        foreach (var rule in allRules)
        {
            if (rule.Subject == noun || rule.Subject == Rule.NOUN_ALL)
            {
                self.ApplyRuleToEntity(entity, rule);
            }
        }
    }

    /// <summary>
    /// 静态方法：检查实体是否拥有指定属性Feature
    /// </summary>
    public static bool EntityHasProperty<T>(EmptyEntityBase entity) where T : Entity_FeatureBase
    {
        return entity?.GetFeature<T>() != null;
    }

    /// <summary>
    /// 应用HAS规则：实体被销毁时，在其位置生成HAS补语指定的实体
    /// 例如 BABA HAS ROCK → BABA被销毁时在原位置生成ROCK
    /// 
    /// 此方法属于规则系统的职责，从LevelManager中迁移至此
    /// LevelManager只负责实体的创建/销毁生命周期，HAS规则的业务逻辑应由规则系统驱动
    /// </summary>
    /// <param name="entity">即将被销毁的实体</param>
    /// <param name="levelManager">关卡管理器引用，用于创建补语实体</param>
    public static void ApplyHasRulesOnDestroy(EmptyEntityBase entity, LevelManager levelManager)
    {
        string noun = GetEntityNoun(entity);
        var hasTargets = RuleEngine.Instance.GetHasTargets(noun);
        if (hasTargets == null || hasTargets.Count == 0) return;

        var pos = GridManager.Instance.GetEntityPos(entity);
        if (pos.x < 0) return;

        foreach (var targetNoun in hasTargets)
        {
            var targetConfig = FindEntityRoleConfigByNoun(targetNoun);
            if (targetConfig == null) continue;

            var newEntity = levelManager.CreateEntity(targetConfig, pos);
            if (newEntity != null)
            {
                ReapplyAllRulesForEntity(newEntity);
            }
        }
    }
    #endregion
}
