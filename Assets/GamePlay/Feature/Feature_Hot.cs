using UnityEngine;

/// <summary>
/// 热特性：HOT和MELT配对使用，拥有HOT特性的实体与拥有MELT特性的实体重叠时，MELT实体被销毁
/// 规则 "X IS HOT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Hot : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "HOT: 销毁MELT(与MELT配对)";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Hot", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Hot");
        base.DeInitialize();
    }
    #endregion
}
