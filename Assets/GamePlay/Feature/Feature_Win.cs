using UnityEngine;

/// <summary>
/// 胜利特性：拥有YOU特性的实体碰到拥有WIN特性的实体时触发胜利
/// 规则 "X IS WIN" 会让X类型的实体获得此特性
/// WIN实体会附加闪烁特效，视觉上醒目提示
/// </summary>
public class Feature_Win : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "WIN: 碰触胜利";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Win", "1");
        AddSparkleEffect(SelfEntity);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.SelfTagManger.TagRemove("Win");
            RemoveSparkleEffect(SelfEntity);
        }
        base.DeInitialize();
    }
    #endregion

    #region 闪烁特效
    /// <summary>
    /// 为实体添加闪烁特效组件
    /// </summary>
    private static void AddSparkleEffect(EmptyEntityBase entity)
    {
        if (!Application.isPlaying) return;
        if (entity == null || entity.GetComponent<SparkleEffect>() != null) return;
        entity.gameObject.AddComponent<SparkleEffect>();
    }

    /// <summary>
    /// 移除实体的闪烁特效组件
    /// </summary>
    private static void RemoveSparkleEffect(EmptyEntityBase entity)
    {
        if (entity == null) return;
        var sparkle = entity.GetComponent<SparkleEffect>();
        if (sparkle != null)
        {
            if (Application.isPlaying) Object.Destroy(sparkle);
            else Object.DestroyImmediate(sparkle);
        }
    }
    #endregion
}
