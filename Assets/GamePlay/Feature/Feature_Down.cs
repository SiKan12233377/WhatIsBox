using UnityEngine;

/// <summary>
/// 朝下特性：拥有此特性的实体强制面朝下方
/// 规则 "X IS DOWN" 会让X类型的实体获得此特性
/// 影响MOVE/SHIFT等自动移动的方向
/// </summary>
public class Feature_Down : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "DOWN: 强制朝下移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Down", "1");
        var moveFeature = SelfEntity.GetFeature<Feature_Move>();
        if (moveFeature != null) moveFeature.SetDirection(MoveDirection.Down);
        var shiftFeature = SelfEntity.GetFeature<Feature_Shift>();
        if (shiftFeature != null) shiftFeature.SetDirection(MoveDirection.Down);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Down");
        base.DeInitialize();
    }
    #endregion
}
