using UnityEngine;

/// <summary>
/// 文字特性：拥有此特性的实体被视为文字块，可被推动且参与规则构成
/// 规则 "X IS WORD" 会让X类型的实体获得此特性
/// 使非文字实体也能像文字块一样被推动并参与规则
/// </summary>
public class Feature_Word : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "WORD: 视为文字块可被推动";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Word", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Word");
        base.DeInitialize();
    }
    #endregion
}
