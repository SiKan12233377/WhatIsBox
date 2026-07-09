using UnityEngine;

/// <summary>
/// 脆弱特性：拥有此特性的实体被任何推动动作接触时立即销毁
/// 规则 "X IS WEAK" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Weak : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "WEAK: 被推动时销毁";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Weak", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Weak");
        base.DeInitialize();
    }
    #endregion
}
