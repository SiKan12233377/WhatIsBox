using UnityEngine;

/// <summary>
/// 复制特性：拥有此特性的实体被推动时，在原位置生成一个自身的副本
/// 规则 "X IS MORE" 会让X类型的实体获得此特性
/// </summary>
public class Feature_More : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "MORE: 被推动时复制自身";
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
