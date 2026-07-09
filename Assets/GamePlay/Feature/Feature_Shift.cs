using UnityEngine;

/// <summary>
/// 平移特性：拥有此特性的实体每回合沿当前方向自动移动一格
/// 规则 "X IS SHIFT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Shift : EntityRulePropertyFeature
{
    #region 移动数据
    public override string GetDisplayName() => "SHIFT: 沿当前方向自动移动";
    private MoveDirection currentDirection = MoveDirection.Right;
    #endregion

    #region 初始化
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Shift", "1");
        MainManager_InGameCore.LowUpdateEventHandler += OnLowUpdate;
    }

    public override void DeInitialize()
    {
        MainManager_InGameCore.LowUpdateEventHandler -= OnLowUpdate;
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Shift");
        base.DeInitialize();
    }
    #endregion

    #region 低速逻辑帧
    private void OnLowUpdate(object sender, System.EventArgs e)
    {
        if (SelfEntity == null || !LevelManager.Instance.IsLevelActive) return;
        MoveSystem.Instance.TryMoveEntity(SelfEntity, currentDirection);
    }
    #endregion

    #region 方向控制
    public void SetDirection(MoveDirection dir) => currentDirection = dir;
    public void ReverseDirection() => currentDirection = currentDirection.Opposite();
    #endregion
}
