using UnityEngine;

/// <summary>
/// 关卡传送特性：拥有YOU特性的实体碰到拥有LEVEL特性的实体时，跳转到EntityLevelConfig中配置的目标关卡
/// 规则 "X IS LEVEL" 会让X类型的实体获得此特性
/// 例如：DOOR IS LEVEL，且EntityLevelConfig中DOOR映射到500002，则YOU碰到DOOR时加载关卡500002
/// 如果目标关卡不存在，则重新加载当前关卡
/// 
/// 视觉反馈由EmptyEntityBase.ApplyLevelVisual()处理：
/// - 非YOU实体：未解锁→红色，已解锁→蓝色
/// - YOU实体：恢复原始颜色
/// </summary>
public class Feature_Level : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "LEVEL: 碰触传送关卡";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Level", "1");
        SelfEntity.OnFeatureRegistered += OnEntityFeatureRegistered;
        if (SelfEntity.SelfVisual != null) SelfEntity.SelfVisual.ApplyLevelVisual(SelfEntity);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.OnFeatureRegistered -= OnEntityFeatureRegistered;
            SelfEntity.SelfTagManger.TagRemove("Level");
        }
        base.DeInitialize();
    }
    #endregion

    #region 特性注册回调
    /// <summary>
    /// 监听实体上新特性注册事件
    /// 当Feature_You被添加时，重新评估LEVEL视觉（YOU实体不应显示LEVEL颜色）
    /// </summary>
    private void OnEntityFeatureRegistered(Entity_FeatureBase newFeature)
    {
        if (newFeature is Feature_You && SelfEntity.SelfVisual != null)
        {
            SelfEntity.SelfVisual.ApplyLevelVisual(SelfEntity);
        }
    }
    #endregion

    #region 关卡ID解析
    /// <summary>
    /// 从EntityLevelConfig中查找实体对应的目标关卡ID
    /// 匹配优先级：EntityType标签 > CoreName名称
    /// </summary>
    public static int ParseTargetLevelId(EmptyEntityBase entity)
    {
        if (entity == null) return -1;

        var levelConfig = EntityLevelConfig.GetOrCreate();

        // 优先按EntityType标签匹配
        string noun = RuleApplier.GetEntityNoun(entity);
        if (!string.IsNullOrEmpty(noun))
        {
            int targetId = levelConfig.GetTargetLevelId(noun);
            if (targetId > 0) return targetId;
        }

        // 标签未命中时，按CoreName名称匹配
        string coreName = entity.SelfRoleConfig?.CoreName;
        if (!string.IsNullOrEmpty(coreName))
        {
            int targetId = levelConfig.GetTargetLevelId(coreName);
            if (targetId > 0) return targetId;
        }

        return -1;
    }
    #endregion
}
