using UnityEngine;

/// <summary>
/// 右坠特性：每回合自动向右方坠落直至受阻
/// 规则 "X IS FALLRIGHT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_FallRight : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "FALLRIGHT: 每回合向右坠落";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("FallRight", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("FallRight");
        base.DeInitialize();
    }
}
