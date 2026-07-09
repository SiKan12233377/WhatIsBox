using UnityEngine;

/// <summary>
/// 朝上特性：拥有此特性的实体强制面朝上方
/// 规则 "X IS UP" 会让X类型的实体获得此特性
/// 影响MOVE/SHIFT等自动移动的方向
/// </summary>
public class Feature_Up : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "UP: 强制朝上移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Up", "1");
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
    #endregion
}
