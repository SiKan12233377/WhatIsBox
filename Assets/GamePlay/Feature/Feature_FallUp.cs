using UnityEngine;

/// <summary>
/// 上浮特性：每回合自动向上方坠落直至受阻
/// 规则 "X IS FALLUP" 会让X类型的实体获得此特性
/// </summary>
public class Feature_FallUp : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "FALLUP: 每回合向上坠落";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("FallUp", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("FallUp");
        base.DeInitialize();
    }
}
