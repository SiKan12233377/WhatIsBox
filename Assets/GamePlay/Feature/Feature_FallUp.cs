using UnityEngine;

/// <summary>
/// 上浮特性：拥有此特性的实体每回合自动向上移动一格
/// 规则 "X IS FALLUP" 会让X类型的实体获得此特性
/// </summary>
public class Feature_FallUp : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "FALLUP: 每回合向上移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("FallUp", "1");
        MainManager_InGameCore.LowUpdateEventHandler += OnLowUpdate;
    }

    public override void DeInitialize()
    {
        MainManager_InGameCore.LowUpdateEventHandler -= OnLowUpdate;
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("FallUp");
        base.DeInitialize();
    }
    #endregion

    #region 低速逻辑帧
    private void OnLowUpdate(object sender, System.EventArgs e)
    {
        if (SelfEntity == null || !LevelManager.Instance.IsLevelActive) return;
        MoveSystem.Instance.TryMoveEntity(SelfEntity, MoveDirection.Up);
    }
    #endregion
}
