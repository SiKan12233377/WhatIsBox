using UnityEngine;

/// <summary>
/// 名词特性：拥有此特性的实体被视为名词文字块，可参与规则构成
/// 规则 "X IS NOUN" 会让X类型的实体获得此特性
/// 使实体在规则中被当作名词使用
/// </summary>
public class Feature_Noun : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "NOUN: 视为名词文字块";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Noun", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Noun");
        base.DeInitialize();
    }
    #endregion
}
