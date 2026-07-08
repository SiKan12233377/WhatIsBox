using UnityEngine;

/// <summary>
/// 击败特性：拥有YOU特性的实体碰到拥有DEFEAT特性的实体时，YOU实体被销毁
/// 规则 "X IS DEFEAT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Defeat : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "DEFEAT: 碰触销毁YOU";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Defeat", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Defeat");
        base.DeInitialize();
    }
    #endregion
}
