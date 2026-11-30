using UnityEngine;

/// <summary>
/// 下落特性：每回合自动沿重力方向（下方）下落直至受阻
/// 规则 "X IS FALL" 会让X类型的实体获得此特性
/// 由MoveSystem在回合结束阶段统一驱动
/// </summary>
public class Feature_Fall : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "FALL: 每回合向下坠落";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Fall", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Fall");
        base.DeInitialize();
    }
}
