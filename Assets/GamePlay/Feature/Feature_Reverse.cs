using UnityEngine;

/// <summary>
/// 反转特性：拥有此特性的实体会反转移动方向
/// 规则 "X IS REVERSE" 会让X类型的实体获得此特性
/// 影响YOU实体的输入方向和MOVE/SHIFT等自动移动方向
/// </summary>
public class Feature_Reverse : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "REVERSE: 反转移动方向";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Reverse", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Reverse");
        base.DeInitialize();
    }
    #endregion
}
