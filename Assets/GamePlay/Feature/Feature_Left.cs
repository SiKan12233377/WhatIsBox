using UnityEngine;

/// <summary>
/// 朝左特性：拥有此特性的实体强制面朝左方
/// 规则 "X IS LEFT" 会让X类型的实体获得此特性
/// 影响MOVE/SHIFT等自动移动的方向
/// </summary>
public class Feature_Left : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "LEFT: 强制朝左移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Left", "1");
        var moveFeature = SelfEntity.GetFeature<Feature_Move>();
        if (moveFeature != null) moveFeature.SetDirection(MoveDirection.Left);
        var shiftFeature = SelfEntity.GetFeature<Feature_Shift>();
        if (shiftFeature != null) shiftFeature.SetDirection(MoveDirection.Left);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Left");
        base.DeInitialize();
    }
    #endregion
}
