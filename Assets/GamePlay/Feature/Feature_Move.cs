using UnityEngine;

/// <summary>
/// 自动移动特性：拥有此特性的实体会自动沿当前朝向移动
/// 规则 "X IS MOVE" 会让X类型的实体获得此特性
/// 由低速逻辑帧驱动，非每帧Update
/// </summary>
public class Feature_Move : EntityRulePropertyFeature
{
    #region 移动数据
    public override string GetDisplayName() => "MOVE: 自动移动";
    /// <summary>当前移动方向</summary>
    private MoveDirection currentDirection;
    #endregion

    #region 初始化
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        currentDirection = MoveDirection.Right;
        SelfEntity.SelfTagManger.TagSet("Move", "1");
        MainManager_InGameCore.LowUpdateEventHandler += OnLowUpdate;
    }

    public override void DeInitialize()
    {
        MainManager_InGameCore.LowUpdateEventHandler -= OnLowUpdate;
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Move");
        base.DeInitialize();
    }
    #endregion

    #region 低速逻辑帧
    /// <summary>
    /// 由低速逻辑帧驱动自动移动
    /// 碰到障碍时自动反转方向
    /// </summary>
    private void OnLowUpdate(object sender, System.EventArgs e)
    {
        if (SelfEntity == null || !LevelManager.Instance.IsLevelActive) return;
        bool moved = MoveSystem.Instance.TryMoveEntity(SelfEntity, currentDirection);
        if (!moved)
        {
            ReverseDirection();
        }
    }
    #endregion

    #region 方向控制
    /// <summary>
    /// 设置移动方向
    /// </summary>
    public void SetDirection(MoveDirection dir)
    {
        currentDirection = dir;
    }

    /// <summary>
    /// 碰到障碍时反转方向
    /// </summary>
    public void ReverseDirection()
    {
        currentDirection = currentDirection.Opposite();
    }
    #endregion
}
