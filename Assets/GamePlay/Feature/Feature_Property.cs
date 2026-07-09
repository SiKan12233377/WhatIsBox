using UnityEngine;

/// <summary>
/// 属性特性：拥有此特性的实体被视为属性文字块，可参与规则构成
/// 规则 "X IS PROPERTY" 会让X类型的实体获得此特性
/// 使实体在规则中被当作属性使用
/// </summary>
public class Feature_Property : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "PROPERTY: 视为属性文字块";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Property", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Property");
        base.DeInitialize();
    }
    #endregion
}
