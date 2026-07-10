using UnityEngine;

/// <summary>
/// 关卡传送特性：拥有YOU特性的实体碰到拥有LEVEL特性的实体时，跳转到EntityLevelConfig中配置的目标关卡
/// 规则 "X IS LEVEL" 会让X类型的实体获得此特性
/// 例如：DOOR IS LEVEL，且EntityLevelConfig中DOOR映射到500002，则YOU碰到DOOR时加载关卡500002
/// 如果目标关卡不存在，则重新加载当前关卡
/// 
/// 视觉反馈：
/// - 目标关卡未解锁（前置条件未满足）→ 实体显示红色
/// - 目标关卡已解锁 → 实体显示蓝色
/// </summary>
public class Feature_Level : EntityRulePropertyFeature
{
    /// <summary>LEVEL实体未解锁时的颜色</summary>
    private static readonly Color LOCKED_COLOR = Color.red;
    /// <summary>LEVEL实体已解锁时的颜色</summary>
    private static readonly Color UNLOCKED_COLOR = Color.blue;

    #region 初始化
    public override string GetDisplayName() => "LEVEL: 碰触传送关卡";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Level", "1");
        UpdateLevelVisual();
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Level");
        base.DeInitialize();
    }
    #endregion

    #region 视觉更新
    /// <summary>
    /// 根据目标关卡的解锁状态更新实体视觉颜色
    /// 未解锁→红色，已解锁→蓝色
    /// </summary>
    private void UpdateLevelVisual()
    {
        int targetId = ParseTargetLevelId(SelfEntity);
        bool unlocked = targetId > 0 && LevelManager.IsLevelUnlocked(targetId);
        if (SelfEntity.SelfVisual != null)
        {
            SelfEntity.SelfVisual.SetColor(unlocked ? UNLOCKED_COLOR : LOCKED_COLOR);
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
