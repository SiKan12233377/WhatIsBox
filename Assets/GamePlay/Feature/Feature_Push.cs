using UnityEngine;

/// <summary>
/// 推动特性：拥有此特性的实体会被其他实体推动
/// 文字块默认拥有此特性（文字块总是可以被推动的）
/// </summary>
public class Feature_Push : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "PUSH: 可被推动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Push", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Push");
        base.DeInitialize();
    }
    #endregion

    /// <summary>
    /// 此实体是否可以被推动
    /// </summary>
    public virtual bool CanBePushed(MoveDirection direction) => true;
}
