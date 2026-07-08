using UnityEngine;

/// <summary>
/// 开启特性：OPEN和SHUT配对使用，拥有OPEN特性的实体与拥有SHUT特性的实体重叠时，两者都被销毁
/// 规则 "X IS OPEN" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Open : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "OPEN: 与SHUT互销(与SHUT配对)";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Open", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Open");
        base.DeInitialize();
    }
    #endregion
}
