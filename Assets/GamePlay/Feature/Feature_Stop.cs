using UnityEngine;

/// <summary>
/// 阻挡特性：拥有此特性的实体会阻止其他实体进入其所在格子
/// 规则 "X IS STOP" 会让X类型的实体获得此特性
/// 注意：PUSH特性隐含STOP效果（推不动就挡住）
/// </summary>
public class Feature_Stop : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "STOP: 阻挡进入";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Stop", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Stop");
        base.DeInitialize();
    }
    #endregion
}
