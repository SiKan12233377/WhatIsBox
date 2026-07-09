using UnityEngine;

/// <summary>
/// 拉动特性：拥有此特性的实体会被相邻的YOU实体拉动
/// 规则 "X IS PULL" 会让X类型的实体获得此特性
/// YOU实体移动时，相邻的PULL实体跟随移动到YOU实体原来的位置
/// </summary>
public class Feature_Pull : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "PULL: 被YOU实体拉动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Pull", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Pull");
        base.DeInitialize();
    }
    #endregion
}
