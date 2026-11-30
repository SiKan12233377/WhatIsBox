using UnityEngine;

/// <summary>
/// 朝上特性：拥有此特性的实体强制面朝上方
/// 影响FACING条件判定以及MOVE/SHIFT的移动方向
/// </summary>
public class Feature_Up : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "UP: 强制朝上移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Up", "1");
        SelfEntity.SetFacingDirection(MoveDirection.Up);
        SelfEntity.SelfVisual?.PlayDirectionAnimation(MoveDirection.Up);
        var moveFeature = SelfEntity.GetFeature<Feature_Move>();
        if (moveFeature != null) moveFeature.SetDirection(MoveDirection.Up);
        var shiftFeature = SelfEntity.GetFeature<Feature_Shift>();
        if (shiftFeature != null) shiftFeature.SetDirection(MoveDirection.Up);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Up");
        base.DeInitialize();
    }
}
