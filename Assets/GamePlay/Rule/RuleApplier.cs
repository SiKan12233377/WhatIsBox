using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 规则应用器，监听规则变更事件，将规则动态应用到实体
/// 
/// 完整支持的规则类型：
/// - 属性规则（NOUN IS PROPERTY / ALL IS PROPERTY / TEXT IS PROPERTY / NOT 否定覆盖）
/// - 变换规则（NOUN IS NOUN / 自身锁定 X IS X / NOT 否定阻止变换 / 同时多目标变换）
/// - 条件属性规则（NOUN [ON/NEAR/FACING/BESIDE/ABOVE/BELOW] NOUN IS [NOT] PROPERTY）
/// - 条件变换规则（NOUN [ON/NEAR/FACING/BESIDE/ABOVE/BELOW] NOUN IS [NOT] NOUN）
/// - 包含规则（NOUN HAS NOUN：销毁时生成目标）
/// - 生成规则（NOUN MAKE NOUN：回合结束时在所在格生成目标）
/// </summary>
public class RuleApplier : ManagerBase<RuleApplier>
{
    #region 属性名->Feature类型映射
    /// <summary>
    /// 属性名到Feature类型的映射，运行时从所有文字/属性实体的EntityRoleConfig中自动构建
    /// </summary>
    private Dictionary<string, Type> propertyFeatureMap = new Dictionary<string, Type>();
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
        RuleEngine.OnRuleChanged -= OnRuleChanged;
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
                continue;

            var featureType = FindFeatureType(config.FeatureTypeName);
            if (featureType == null)
            {
                Debug.LogWarning($"[RuleApplier] 未找到Feature类: {config.FeatureTypeName}（实体 {config.CoreName}）");
                continue;
            }

            propertyFeatureMap[textInfo.TextValue] = featureType;
        }
    }

    /// <summary>
    /// 手动注册属性映射（供单元测试在无Addressables环境下使用）
    /// </summary>
    public void RegisterPropertyMapping(string propertyName, Type featureType)
    {
        if (string.IsNullOrEmpty(propertyName) || featureType == null) return;
        propertyFeatureMap[propertyName.ToUpperInvariant()] = featureType;
    }

    /// <summary>
    /// 通过类名查找Feature类型
    /// </summary>
    private Type FindFeatureType(string typeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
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
    /// 规则变更回调：全量同步所有实体的有效属性（含NOT和条件规则），再批量处理变换规则
    /// </summary>
    private void OnRuleChanged(RuleChangeInfo changeInfo)
    {
        foreach (var rule in changeInfo.RemovedRules)
        {
            Debug.Log($"[RuleApplier] 规则变更: -{rule}");
        }
        foreach (var rule in changeInfo.AddedRules)
        {
            Debug.Log($"[RuleApplier] 规则变更: +{rule}");
        }

        // 1. 同步所有实体的属性（同时正确处理新增、移除、NOT否定、ALL、TEXT及条件属性）
        SyncAllEntityProperties();

        // 2. 批量应用变换规则（含条件变换、自身锁定 X IS X、NOT否定与多目标同时变换）
        ApplyTransformRulesBatch();
    }

    /// <summary>
    /// 移动或回合结束后调用：重新评估所有条件属性与条件变换规则
    /// 即使没有文字块移动，实体位置/朝向变化也可能导致 ON/NEAR/FACING/BESIDE/ABOVE/BELOW 条件翻转
    /// </summary>
    public void EvaluateConditionalRules()
    {
        if (RuleEngine.Instance == null) return;
        var conditionalRules = RuleEngine.Instance.GetConditionalRules();
        if (conditionalRules.Count == 0) return;

        bool hasConditionalTransform = false;
        foreach (var rule in conditionalRules)
        {
            if (rule.Type == RuleType.ConditionalTransform)
            {
                hasConditionalTransform = true;
                break;
            }
        }

        SyncAllEntityProperties();

        if (hasConditionalTransform)
        {
            ApplyTransformRulesBatch();
        }
    }
    #endregion

    #region 属性同步（含NOT与条件属性）
    /// <summary>
    /// 同步地图上所有存活实体的规则属性
    /// 计算公式：Effective = (UnconditionalPositives ∪ SatisfiedConditionalPositives) \ (UnconditionalNegatives ∪ SatisfiedConditionalNegatives)
    /// </summary>
    public void SyncAllEntityProperties()
    {
        if (GridManager.Instance == null || RuleEngine.Instance == null) return;

        var activeRules = RuleEngine.Instance.GetActiveRules();
        var entities = new List<EmptyEntityBase>(GridManager.Instance.GetAllEntities());

        foreach (var entity in entities)
        {
            if (entity == null) continue;
            SyncEntityProperties(entity, activeRules);
        }
    }

    /// <summary>
    /// 同步单个实体的所有规则属性
    /// </summary>
    private void SyncEntityProperties(EmptyEntityBase entity, HashSet<Rule> activeRules)
    {
        string entityNoun = GetEntityRuleNoun(entity);
        var positives = new HashSet<string>();
        var negatives = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type == RuleType.Property)
            {
                if (!RuleEngine.SubjectMatchesNoun(rule.Subject, entityNoun)) continue;
                if (rule.IsNegated)
                    negatives.Add(rule.Complement);
                else
                    positives.Add(rule.Complement);
            }
            else if (rule.Type == RuleType.ConditionalProperty)
            {
                if (!RuleEngine.SubjectMatchesNoun(rule.Subject, entityNoun)) continue;
                if (!EvaluateCondition(entity, rule.ConditionOp, rule.ConditionNoun)) continue;

                if (rule.IsNegated)
                    negatives.Add(rule.Complement);
                else
                    positives.Add(rule.Complement);
            }
        }

        positives.ExceptWith(negatives);

        foreach (var kvp in propertyFeatureMap)
        {
            string propName = kvp.Key;
            Type featureType = kvp.Value;
            bool shouldHave = positives.Contains(propName);
            bool currentlyHas = entity.GetFeature(featureType) != null;

            if (shouldHave && !currentlyHas)
            {
                var feature = entity.RegisterFeature(featureType);
                if (feature != null)
                {
                    entity.SelfTagManger.TagSet($"RuleProp_{propName}", "1");
                }
            }
            else if (!shouldHave && currentlyHas)
            {
                entity.UnRegisterFeature(featureType);
                entity.SelfTagManger.TagRemove($"RuleProp_{propName}");
            }
        }
    }
    #endregion

    #region 条件规则求值
    /// <summary>
    /// 评估实体是否满足条件连接词（支持通过'+'连接的多名词AND条件，如 BABA ON GRASS AND ROCK）
    /// 支持的条件：ON、NEAR、BESIDE、ABOVE、BELOW、FACING
    /// </summary>
    public static bool EvaluateCondition(EmptyEntityBase entity, string conditionOp, string conditionNoun)
    {
        if (entity == null || string.IsNullOrEmpty(conditionOp) || string.IsNullOrEmpty(conditionNoun))
            return false;

        var pos = GridManager.Instance.GetEntityPos(entity);
        if (pos.x < 0) return false;

        var requiredNouns = conditionNoun.Split('+');
        foreach (var reqNoun in requiredNouns)
        {
            if (string.IsNullOrEmpty(reqNoun)) continue;
            if (!EvaluateSingleCondition(entity, pos, conditionOp, reqNoun))
                return false;
        }
        return true;
    }

    private static bool EvaluateSingleCondition(EmptyEntityBase entity, Vector2Int pos, string conditionOp, string targetNoun)
    {
        switch (conditionOp)
        {
            case "ON":
                return HasNounAt(pos, targetNoun, entity);

            case "NEAR":
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (HasNounAt(new Vector2Int(pos.x + dx, pos.y + dy), targetNoun, entity))
                            return true;
                    }
                }
                return false;

            case "BESIDE":
                return HasNounAt(pos + Vector2Int.up, targetNoun, entity)
                    || HasNounAt(pos + Vector2Int.down, targetNoun, entity)
                    || HasNounAt(pos + Vector2Int.left, targetNoun, entity)
                    || HasNounAt(pos + Vector2Int.right, targetNoun, entity);

            case "ABOVE":
                // 主语在条件名词上方 → 条件名词位于主语正下方 (y - 1)
                return HasNounAt(pos + Vector2Int.down, targetNoun, entity);

            case "BELOW":
                // 主语在条件名词下方 → 条件名词位于主语正上方 (y + 1)
                return HasNounAt(pos + Vector2Int.up, targetNoun, entity);

            case "FACING":
                return HasNounAt(pos + entity.FacingDirection.ToOffset(), targetNoun, entity);

            default:
                return false;
        }
    }

    /// <summary>
    /// 检查指定格子上是否存在指定名词的实体（排除自身）
    /// </summary>
    private static bool HasNounAt(Vector2Int checkPos, string targetNoun, EmptyEntityBase excludeSelf)
    {
        if (!GridManager.Instance.IsValidPos(checkPos)) return false;

        var entities = GridManager.Instance.GetEntitiesAtPos(checkPos);
        foreach (var other in entities)
        {
            if (other == null || other == excludeSelf) continue;
            if (EntityMatchesNoun(other, targetNoun)) return true;
        }
        return false;
    }

    /// <summary>
    /// 判断实体是否匹配指定规则名词（支持ALL和TEXT）
    /// </summary>
    public static bool EntityMatchesNoun(EmptyEntityBase entity, string noun)
    {
        if (entity == null || string.IsNullOrEmpty(noun)) return false;
        bool isText = entity.GetFeature<TextBlockFeature>() != null;

        if (noun == Rule.NOUN_TEXT) return isText;
        if (noun == Rule.NOUN_ALL) return !isText;

        string entityNoun = GetEntityNoun(entity);
        return string.Equals(entityNoun, noun, StringComparison.OrdinalIgnoreCase);
    }
    #endregion

    #region 变换规则批量处理
    /// <summary>
    /// 变换规则批量处理入口（同时支持无条件变换与条件变换）
    /// 遵守以下语义：
    /// 1. X IS X（或满足条件的 X [COND] Y IS X）锁定X自身，阻止任何其他变换
    /// 2. X IS NOT Y 阻止 X 变换为 Y（包括来自 ALL IS Y 的变换）
    /// 3. 同一实体有多个目标（如 ROCK IS FLAG + ROCK IS BABA）时，在原位置同时生成全部目标后销毁原实体
    /// 4. 变换不触发 HAS 规则
    /// </summary>
    private void ApplyTransformRulesBatch()
    {
        if (GridManager.Instance == null || RuleEngine.Instance == null) return;

        var allRules = RuleEngine.Instance.GetActiveRules();
        bool hasAnyTransform = false;
        foreach (var r in allRules)
        {
            if ((r.Type == RuleType.Transform || r.Type == RuleType.ConditionalTransform) && !r.IsNegated)
            {
                hasAnyTransform = true;
                break;
            }
        }
        if (!hasAnyTransform) return;

        // 收集所有待变换的实体及其目标列表（先快照收集，避免中途修改网格影响其他实体的条件判定）
        var pendingTransforms = new List<(EmptyEntityBase entity, string originalNoun, List<string> targets)>();
        var entities = new List<EmptyEntityBase>(GridManager.Instance.GetAllEntities());

        foreach (var entity in entities)
        {
            if (entity == null) continue;
            string entityNoun = GetEntityRuleNoun(entity);
            var targets = ComputeEffectiveTransformTargets(entity, entityNoun, allRules);
            if (targets.Count > 0)
            {
                pendingTransforms.Add((entity, entityNoun, targets));
            }
        }

        if (pendingTransforms.Count == 0) return;

        bool textBlockChanged = false;
        foreach (var item in pendingTransforms)
        {
            if (item.entity == null) continue;
            if (item.entity.GetFeature<TextBlockFeature>() != null || item.entity.GetFeature<Feature_Word>() != null)
                textBlockChanged = true;

            ApplyTransformToEntity(item.entity, item.originalNoun, item.targets);
        }

        // 如果文字块或WORD实体因变换发生改变，重新扫描规则
        if (textBlockChanged)
        {
            RuleEngine.Instance.RescanRules();
        }
    }

    /// <summary>
    /// 计算单个实体的有效变换目标列表（考虑自身锁定、NOT否定与条件变换）
    /// </summary>
    private List<string> ComputeEffectiveTransformTargets(EmptyEntityBase entity, string entityNoun, HashSet<Rule> allRules)
    {
        var positives = new List<string>();
        var negatives = new HashSet<string>();
        bool selfLocked = false;

        foreach (var rule in allRules)
        {
            bool isTransform = rule.Type == RuleType.Transform;
            bool isCondTransform = rule.Type == RuleType.ConditionalTransform;
            if (!isTransform && !isCondTransform) continue;

            if (!RuleEngine.SubjectMatchesNoun(rule.Subject, entityNoun)) continue;
            if (isCondTransform && !EvaluateCondition(entity, rule.ConditionOp, rule.ConditionNoun)) continue;

            if (rule.IsNegated)
            {
                negatives.Add(rule.Complement);
            }
            else if (string.Equals(rule.Complement, entityNoun, StringComparison.OrdinalIgnoreCase))
            {
                // X IS X 锁定自身
                selfLocked = true;
            }
            else if (!positives.Contains(rule.Complement))
            {
                positives.Add(rule.Complement);
            }
        }

        if (selfLocked) return new List<string>();

        positives.RemoveAll(t => negatives.Contains(t));
        return positives;
    }

    /// <summary>
    /// 对单个实体应用所有变换目标
    /// 在实体原位置为每个变换目标新建实体，继承朝向，然后销毁原始实体（不触发HAS）
    /// </summary>
    private void ApplyTransformToEntity(EmptyEntityBase entity, string originalNoun, List<string> targetNouns)
    {
        var pos = GridManager.Instance.GetEntityPos(entity);
        if (pos.x < 0) return;

        var savedFacing = entity.FacingDirection;
        bool createdAny = false;

        foreach (var targetNoun in targetNouns)
        {
            var targetConfig = FindEntityRoleConfigByNoun(targetNoun);
            if (targetConfig == null) continue;

            var newEntity = LevelManager.Instance.CreateEntity(targetConfig, pos);
            if (newEntity != null)
            {
                createdAny = true;
                newEntity.SetFacingDirection(savedFacing);
                newEntity.SelfTagManger.TagSet("TransformFrom", originalNoun);
                ReapplyAllRulesForEntity(newEntity);
            }
        }

        if (createdAny)
        {
            // 变换销毁原始实体时不触发HAS规则
            LevelManager.Instance.DestroyEntity(entity, triggerHas: false, playEffect: true);
        }
    }
    #endregion

    #region MAKE 生成规则处理
    /// <summary>
    /// 应用所有当前生效的 MAKE 规则（每回合调用一次）
    /// 例如 BABA MAKE ROCK → 每个BABA所在格子生成一个ROCK（若该格已有同名实体则跳过防止无限堆叠卡顿）
    /// </summary>
    public bool ApplyMakeRules()
    {
        if (GridManager.Instance == null || RuleEngine.Instance == null) return false;

        var activeRules = RuleEngine.Instance.GetActiveRules();
        bool hasAnyMake = false;
        foreach (var r in activeRules)
        {
            if (r.Type == RuleType.Make && !r.IsNegated)
            {
                hasAnyMake = true;
                break;
            }
        }
        if (!hasAnyMake) return false;

        var spawns = new List<(Vector2Int pos, string targetNoun, MoveDirection facing)>();
        var entities = new List<EmptyEntityBase>(GridManager.Instance.GetAllEntities());

        foreach (var entity in entities)
        {
            if (entity == null) continue;
            string entityNoun = GetEntityRuleNoun(entity);
            var makeTargets = RuleEngine.Instance.GetMakeTargets(entityNoun);
            if (makeTargets.Count == 0) continue;

            var pos = GridManager.Instance.GetEntityPos(entity);
            if (pos.x < 0) continue;

            foreach (var targetNoun in makeTargets)
            {
                // 如果同格已经存在目标名词的实体，则不再重复叠放
                if (HasEntityOfNounAt(pos, targetNoun)) continue;
                spawns.Add((pos, targetNoun, entity.FacingDirection));
            }
        }

        bool spawnedAny = false;
        foreach (var spawn in spawns)
        {
            var targetConfig = FindEntityRoleConfigByNoun(spawn.targetNoun);
            if (targetConfig == null) continue;

            var created = LevelManager.Instance.CreateEntity(targetConfig, spawn.pos);
            if (created != null)
            {
                created.SetFacingDirection(spawn.facing);
                ReapplyAllRulesForEntity(created);
                spawnedAny = true;
            }
        }

        return spawnedAny;
    }

    private static bool HasEntityOfNounAt(Vector2Int pos, string noun)
    {
        var entities = GridManager.Instance.GetEntitiesAtPos(pos);
        foreach (var e in entities)
        {
            if (e != null && string.Equals(GetEntityNoun(e), noun, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
    #endregion

    #region 辅助方法
    /// <summary>
    /// 获取实体的名词类型（由EntityType标签决定）
    /// </summary>
    public static string GetEntityNoun(EmptyEntityBase entity)
    {
        if (entity == null) return "未知";
        string noun = entity.SelfTagManger.TagGet("EntityType");
        return noun ?? (entity.SelfRoleConfig?.Category?.Count > 0 ? entity.SelfRoleConfig.Category[0] : "未知");
    }

    /// <summary>
    /// 获取用于规则匹配的名词：文字块实体返回TEXT，普通实体返回其名词类型
    /// </summary>
    public static string GetEntityRuleNoun(EmptyEntityBase entity)
    {
        if (entity == null) return "未知";
        if (entity.GetFeature<TextBlockFeature>() != null) return Rule.NOUN_TEXT;
        return GetEntityNoun(entity);
    }

    /// <summary>
    /// 根据名词类型查找EntityRoleConfig
    /// 优先查找非文字块实体配置（避免匹配到文字块自身）
    /// </summary>
    public static EntityRoleConfig FindEntityRoleConfigByNoun(string noun)
    {
        if (string.IsNullOrEmpty(noun)) return null;

        if (DataDict<EntityRoleConfig>.CategoryToData.TryGetValue(noun, out var list))
        {
            foreach (var item in list)
            {
                if (item is EntityRoleConfig config && !TextBlockParseTools.IsTextBlock(config))
                    return config;
            }
            foreach (var item in list)
            {
                if (item is EntityRoleConfig config) return config;
            }
        }

        // 回退：忽略大小写按CoreName匹配非文字块
        foreach (var config in DataDict<EntityRoleConfig>.DataList)
        {
            if (config == null || TextBlockParseTools.IsTextBlock(config)) continue;
            if (string.Equals(config.CoreName, noun, StringComparison.OrdinalIgnoreCase))
                return config;
        }
        return null;
    }

    /// <summary>
    /// 为单个实体重新同步所有当前生效属性规则
    /// </summary>
    public static void ReapplyAllRulesForEntity(EmptyEntityBase entity)
    {
        if (entity == null || Instance == null || RuleEngine.Instance == null) return;
        var allRules = RuleEngine.Instance.GetActiveRules();
        Instance.SyncEntityProperties(entity, allRules);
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
    /// </summary>
    public static void ApplyHasRulesOnDestroy(EmptyEntityBase entity, LevelManager levelManager)
    {
        if (entity == null || levelManager == null || RuleEngine.Instance == null) return;

        string noun = GetEntityRuleNoun(entity);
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
                newEntity.SetFacingDirection(entity.FacingDirection);
                ReapplyAllRulesForEntity(newEntity);
            }
        }
    }
    #endregion
}
