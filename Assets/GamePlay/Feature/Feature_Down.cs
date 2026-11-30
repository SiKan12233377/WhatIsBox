using UnityEngine;

/// <summary>
/// 朝下特性：拥有此特性的实体强制面朝下方
/// 影响FACING条件判定以及MOVE/SHIFT的移动方向
/// </summary>
public class Feature_Down : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "DOWN: 强制朝下移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Down", "1");
        SelfEntity.SetFacingDirection(MoveDirection.Down);
        SelfEntity.SelfVisual?.PlayDirectionAnimation(MoveDirection.Down);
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
}
