using UnityEngine;

/// <summary>
/// 胜利特性：拥有YOU特性的实体碰到拥有WIN特性的实体时触发胜利
/// 规则 "X IS WIN" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Win : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "WIN: 碰触胜利";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Win", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Win");
        base.DeInitialize();
    }
    #endregion
}
