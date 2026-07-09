using UnityEngine;

/// <summary>
/// 瞬移特性：拥有此特性的实体可瞬移到同类实体所在的位置
/// 规则 "X IS TELE" 会让X类型的实体获得此特性
/// 当TELE实体与同类实体存在时，可互相传送
/// </summary>
public class Feature_Tele : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "TELE: 瞬移到同类实体位置";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Tele", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Tele");
        base.DeInitialize();
    }
    #endregion
}
