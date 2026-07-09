using UnityEngine;

/// <summary>
/// 悬浮特性：拥有此特性的实体不受SINK影响，可穿越STOP实体
/// 规则 "X IS FLOAT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Float : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "FLOAT: 悬浮穿越STOP和SINK";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Float", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Float");
        base.DeInitialize();
    }
    #endregion
}
