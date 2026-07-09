using UnityEngine;

/// <summary>
/// 交换特性：拥有此特性的实体与进入其格子的实体交换位置
/// 规则 "X IS SWAP" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Swap : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "SWAP: 与接触实体交换位置";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Swap", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Swap");
        base.DeInitialize();
    }
    #endregion
}
