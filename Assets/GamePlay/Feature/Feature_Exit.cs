using UnityEngine;

/// <summary>
/// 退出特性：拥有YOU特性的实体碰到拥有EXIT特性的实体时关闭游戏
/// 规则 "X IS EXIT" 会让X类型的实体获得此特性
/// 用于主界面等场景，以游戏逻辑方式实现退出功能
/// </summary>
public class Feature_Exit : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "EXIT: 碰触退出";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Exit", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Exit");
        base.DeInitialize();
    }
    #endregion
}
