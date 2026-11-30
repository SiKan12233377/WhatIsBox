using UnityEngine;

/// <summary>
/// 悬浮特性：拥有此特性的实体处于独立的悬浮高度层（不受非FLOAT的SINK/DEFEAT/HOT/STOP影响）
/// 同时激活上下轻柔悬浮视觉动画，让玩家一眼识别悬浮状态
/// </summary>
public class Feature_Float : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "FLOAT: 悬浮分层，免疫地面障碍与SINK";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Float", "1");
        SelfEntity.SelfVisual?.SetFloating(true);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.SelfTagManger.TagRemove("Float");
            SelfEntity.SelfVisual?.SetFloating(false);
        }
        base.DeInitialize();
    }
}
