using UnityEngine;

/// <summary>
/// 玩家控制特性：拥有此特性的实体由玩家控制移动
/// 规则 "X IS YOU" 会让X类型的实体获得此特性
/// </summary>
public class Feature_You : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "YOU: 玩家控制移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("You", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("You");
        base.DeInitialize();
    }
    #endregion
}
