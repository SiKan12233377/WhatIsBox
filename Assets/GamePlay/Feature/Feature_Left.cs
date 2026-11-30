using UnityEngine;

/// <summary>
/// 朝左特性：拥有此特性的实体强制面朝左方
/// 影响FACING条件判定以及MOVE/SHIFT的移动方向
/// </summary>
public class Feature_Left : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "LEFT: 强制朝左移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Left", "1");
        SelfEntity.SetFacingDirection(MoveDirection.Left);
        SelfEntity.SelfVisual?.PlayDirectionAnimation(MoveDirection.Left);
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
}
