using UnityEngine;

/// <summary>
/// 传送带(SHIFT)特性：每回合将位于自身同一格的其他实体沿自身朝向推动一格
/// 规则 "X IS SHIFT" 会让X类型的实体获得此特性
/// 由MoveSystem在回合结束阶段统一驱动
/// </summary>
public class Feature_Shift : EntityRulePropertyFeature
{
    #region 移动数据
    public override string GetDisplayName() => "SHIFT: 传送带，推动同格实体沿朝向移动";
    private MoveDirection currentDirection = MoveDirection.Right;
    public MoveDirection CurrentDirection => currentDirection;
    #endregion

    #region 初始化
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        currentDirection = ResolveInitialDirection(SelfEntity);
        SelfEntity.SetFacingDirection(currentDirection);
        SelfEntity.SelfTagManger.TagSet("Shift", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Shift");
        base.DeInitialize();
    }

    private static MoveDirection ResolveInitialDirection(EmptyEntityBase entity)
    {
        if (entity.GetFeature<Feature_Up>() != null) return MoveDirection.Up;
        if (entity.GetFeature<Feature_Down>() != null) return MoveDirection.Down;
        if (entity.GetFeature<Feature_Left>() != null) return MoveDirection.Left;
        if (entity.GetFeature<Feature_Right>() != null) return MoveDirection.Right;
        return entity.FacingDirection;
    }
    #endregion

    #region 方向控制
    public void SetDirection(MoveDirection dir)
    {
        currentDirection = dir;
        if (SelfEntity != null) SelfEntity.SetFacingDirection(dir);
    }

    public void ReverseDirection()
    {
        currentDirection = currentDirection.Opposite();
        if (SelfEntity != null) SelfEntity.SetFacingDirection(currentDirection);
    }
    #endregion
}
