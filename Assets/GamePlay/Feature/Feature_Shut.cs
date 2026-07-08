using UnityEngine;

/// <summary>
/// 关闭特性：OPEN和SHUT配对使用，拥有SHUT特性的实体与拥有OPEN特性的实体重叠时，两者都被销毁
/// 规则 "X IS SHUT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Shut : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "SHUT: 与OPEN互销(与OPEN配对)";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Shut", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Shut");
        base.DeInitialize();
    }
    #endregion
}
