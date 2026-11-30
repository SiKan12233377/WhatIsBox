using UnityEngine;

/// <summary>
/// 自动移动特性：拥有此特性的实体每回合自动沿当前朝向移动一格，碰墙自动掉头
/// 规则 "X IS MOVE" 会让X类型的实体获得此特性
/// 由MoveSystem在回合结束阶段统一驱动，保证撤回(Undo)与推推链完全确定性
/// </summary>
public class Feature_Move : EntityRulePropertyFeature
{
    #region 移动数据
    public override string GetDisplayName() => "MOVE: 每回合自动移动并碰墙折返";
    /// <summary>当前移动方向</summary>
    private MoveDirection currentDirection = MoveDirection.Right;
    public MoveDirection CurrentDirection => currentDirection;
    #endregion

    #region 初始化
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        currentDirection = ResolveInitialDirection(SelfEntity);
        SelfEntity.SetFacingDirection(currentDirection);
        SelfEntity.SelfTagManger.TagSet("Move", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Move");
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
    /// <summary>设置移动方向并同步实体朝向</summary>
    public void SetDirection(MoveDirection dir)
    {
        currentDirection = dir;
        if (SelfEntity != null) SelfEntity.SetFacingDirection(dir);
    }

    /// <summary>碰到障碍时反转方向</summary>
    public void ReverseDirection()
    {
        currentDirection = currentDirection.Opposite();
        if (SelfEntity != null) SelfEntity.SetFacingDirection(currentDirection);
    }
    #endregion
}
