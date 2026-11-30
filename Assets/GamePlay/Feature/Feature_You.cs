using UnityEngine;

/// <summary>
/// 玩家控制特性：拥有此特性的实体由玩家控制移动
/// 规则 "X IS YOU" 会让X类型的实体获得此特性
/// 同时联动LEVEL特性刷新视觉颜色（修复YOU与LEVEL规则生命周期冲突）
/// </summary>
public class Feature_You : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "YOU: 玩家控制移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("You", "1");
        // 若该实体同时带有LEVEL特性，成为YOU后恢复原始外观颜色
        if (SelfEntity.GetFeature<Feature_Level>() != null && SelfEntity.SelfVisual != null)
        {
            SelfEntity.SelfVisual.ApplyLevelVisual(SelfEntity);
        }
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.SelfTagManger.TagRemove("You");
            // 若该实体仍带有LEVEL特性，取消YOU后重新显示LEVEL状态颜色
            if (SelfEntity.GetFeature<Feature_Level>() != null && SelfEntity.SelfVisual != null)
            {
                SelfEntity.SelfVisual.ApplyLevelVisual(SelfEntity);
            }
        }
        base.DeInitialize();
    }
    #endregion
}
