using UnityEngine;

/// <summary>
/// 右移特性：拥有此特性的实体每回合自动向右移动一格
/// 规则 "X IS FALLRIGHT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_FallRight : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "FALLRIGHT: 每回合向右移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("FallRight", "1");
        MainManager_InGameCore.LowUpdateEventHandler += OnLowUpdate;
    }

    public override void DeInitialize()
    {
        MainManager_InGameCore.LowUpdateEventHandler -= OnLowUpdate;
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("FallRight");
        base.DeInitialize();
    }
    #endregion

    #region 低速逻辑帧
    private void OnLowUpdate(object sender, System.EventArgs e)
    {
        if (SelfEntity == null || !LevelManager.Instance.IsLevelActive) return;
        MoveSystem.Instance.TryMoveEntity(SelfEntity, MoveDirection.Right);
    }
    #endregion
}
