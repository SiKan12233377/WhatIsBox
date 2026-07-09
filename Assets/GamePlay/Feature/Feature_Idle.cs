using UnityEngine;

/// <summary>
/// 静止特性：拥有此特性的实体不参与任何交互，无法被推动也无法推动其他实体
/// 规则 "X IS IDLE" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Idle : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "IDLE: 不参与任何交互";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Idle", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Idle");
        base.DeInitialize();
    }
    #endregion
}
