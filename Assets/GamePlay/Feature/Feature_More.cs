using UnityEngine;

/// <summary>
/// 蔓延复制特性：每回合向四周可通行的相邻格子复制自身
/// 规则 "X IS MORE" 会让X类型的实体获得此特性
/// </summary>
public class Feature_More : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "MORE: 每回合向四周扩散复制自身";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("More", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("More");
        base.DeInitialize();
    }
    #endregion
}
