using UnityEngine;

/// <summary>
/// 朝右特性：拥有此特性的实体强制面朝右方
/// 影响FACING条件判定以及MOVE/SHIFT的移动方向
/// </summary>
public class Feature_Right : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "RIGHT: 强制朝右移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Right", "1");
        SelfEntity.SetFacingDirection(MoveDirection.Right);
        SelfEntity.SelfVisual?.PlayDirectionAnimation(MoveDirection.Right);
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
}
