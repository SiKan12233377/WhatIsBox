using UnityEngine;

/// <summary>
/// 左坠特性：每回合自动向左方坠落直至受阻
/// 规则 "X IS FALLLEFT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_FallLeft : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "FALLLEFT: 每回合向左坠落";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("FallLeft", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("FallLeft");
        base.DeInitialize();
    }
}
