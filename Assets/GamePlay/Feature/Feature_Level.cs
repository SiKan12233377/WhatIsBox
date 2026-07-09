using UnityEngine;

/// <summary>
/// 关卡传送特性：拥有YOU特性的实体碰到拥有LEVEL特性的实体时，跳转到标签Level_xxx中xxx指定的关卡
/// 规则 "X IS LEVEL" 会让X类型的实体获得此特性
/// 例如：DOOR IS LEVEL，且DOOR的EntityRoleConfig上有标签"Level_500002"，则YOU碰到DOOR时加载关卡500002
/// 如果目标关卡不存在，则重新加载当前关卡
/// </summary>
public class Feature_Level : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "LEVEL: 碰触传送关卡";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Level", "1");
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
            SelfEntity.SelfTagManger.TagRemove("Level");
        base.DeInitialize();
    }
    #endregion

    #region 关卡ID解析
    /// <summary>
    /// 从实体的标签中解析目标关卡ID
    /// 标签格式：Level_xxx，xxx为数字关卡ID
    /// 例如标签"Level_500002" → 返回500002
    /// 如果没有Level_标签或解析失败，返回-1
    /// </summary>
    public static int ParseTargetLevelId(EmptyEntityBase entity)
    {
        if (entity == null || entity.SelfTagManger == null) return -1;

        // 优先从实体自身标签查找Level_xxx
        foreach (var tag in entity.SelfTagManger.getTagList())
        {
            if (tag.StartsWith("Level_") && int.TryParse(tag.Substring(6), out int id))
            {
                return id;
            }
        }

        // 其次从EntityRoleConfig的Category中查找Level_xxx
        if (entity.SelfRoleConfig != null)
        {
            foreach (var cat in entity.SelfRoleConfig.Category)
            {
                if (cat.StartsWith("Level_") && int.TryParse(cat.Substring(6), out int id))
                {
                    return id;
                }
            }
        }

        return -1;
    }
    #endregion
}
