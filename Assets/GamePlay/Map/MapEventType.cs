/// <summary>
/// 地图相关事件类型，供EventCenter使用
/// </summary>
public enum MapEventType
{
    /// <summary>实体移动前（参数：EntityMoveInfo）</summary>
    BeforeMove,
    /// <summary>实体移动后（参数：EntityMoveInfo）</summary>
    AfterMove,
    /// <summary>规则变更（参数：RuleChangeInfo）</summary>
    RuleChanged,
    /// <summary>实体被销毁（参数：EmptyEntityBase）</summary>
    EntityDestroyed,
    /// <summary>实体被创建（参数：EmptyEntityBase）</summary>
    EntityCreated,
    /// <summary>关卡开始</summary>
    LevelStart,
    /// <summary>关卡胜利</summary>
    LevelWin,
    /// <summary>推推连锁开始</summary>
    PushChainStart,
    /// <summary>推推连锁结束</summary>
    PushChainEnd,
}

/// <summary>
/// 移动方向
/// </summary>
public enum MoveDirection
{
    Up,
    Down,
    Left,
    Right,
}
