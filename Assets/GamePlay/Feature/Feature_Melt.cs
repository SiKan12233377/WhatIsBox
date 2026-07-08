using UnityEngine;

/// <summary>
/// 融化特性：HOT和MELT配对使用，拥有MELT特性的实体与拥有HOT特性的实体重叠时，MELT实体被销毁
/// 规则 "X IS MELT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Melt : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "MELT: 被HOT销毁(与HOT配对)";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Melt", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Melt");
        base.DeInitialize();
    }
    #endregion
}
