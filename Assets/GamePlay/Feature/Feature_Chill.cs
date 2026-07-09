using UnityEngine;

/// <summary>
/// 冰冻特性：拥有此特性的实体会冻结相邻实体，使其无法移动
/// 规则 "X IS CHILL" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Chill : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "CHILL: 冻结相邻实体使其无法移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Chill", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Chill");
        base.DeInitialize();
    }
    #endregion
}
