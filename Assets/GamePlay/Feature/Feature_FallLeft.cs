using UnityEngine;

/// <summary>
/// 左移特性：拥有此特性的实体每回合自动向左移动一格
/// 规则 "X IS FALLLEFT" 会让X类型的实体获得此特性
/// </summary>
public class Feature_FallLeft : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "FALLLEFT: 每回合向左移动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("FallLeft", "1");
        MainManager_InGameCore.LowUpdateEventHandler += OnLowUpdate;
    }

    public override void DeInitialize()
    {
        MainManager_InGameCore.LowUpdateEventHandler -= OnLowUpdate;
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("FallLeft");
        base.DeInitialize();
    }
    #endregion

    #region 低速逻辑帧
    private void OnLowUpdate(object sender, System.EventArgs e)
    {
        if (SelfEntity == null || !LevelManager.Instance.IsLevelActive) return;
        MoveSystem.Instance.TryMoveEntity(SelfEntity, MoveDirection.Left);
    }
    #endregion
}
