using UnityEngine;

/// <summary>
/// 朝右特性：拥有此特性的实体强制面朝右方
/// 规则 "X IS RIGHT" 会让X类型的实体获得此特性
/// 影响MOVE/SHIFT等自动移动的方向
/// </summary>
public class Feature_Right : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "RIGHT: 强制朝右移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Right", "1");
        var moveFeature = SelfEntity.GetFeature<Feature_Move>();
        if (moveFeature != null) moveFeature.SetDirection(MoveDirection.Right);
        var shiftFeature = SelfEntity.GetFeature<Feature_Shift>();
        if (shiftFeature != null) shiftFeature.SetDirection(MoveDirection.Right);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Right");
        base.DeInitialize();
    }
    #endregion
}
