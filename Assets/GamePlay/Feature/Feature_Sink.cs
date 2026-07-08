using UnityEngine;

/// <summary>
/// 沉没特性：两个拥有SINK特性的实体重叠时，两者都被销毁
/// 规则 "X IS SINK" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Sink : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "SINK: 重叠时双方销毁";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Sink", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Sink");
        base.DeInitialize();
    }
    #endregion
}
