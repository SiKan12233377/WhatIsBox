using UnityEngine;

/// <summary>
/// 瞬移特性：同名词的多个TELE实体构成循环传送门，非TELE实体踩上去时瞬移至下一个同类TELE处
/// 附加青蓝色传送门粒子特效
/// </summary>
public class Feature_Tele : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "TELE: 同类循环传送门";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Tele", "1");
        if (Application.isPlaying && SelfEntity.GetComponent<SparkleEffect>() == null)
        {
            var sp = SelfEntity.gameObject.AddComponent<SparkleEffect>();
            sp.particleColor = new Color(0.35f, 0.85f, 1f, 1f);
            sp.emissionRate = 6f;
        }
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.SelfTagManger.TagRemove("Tele");
            if (SelfEntity.GetFeature<Feature_Win>() == null && SelfEntity.GetFeature<Feature_Hot>() == null)
            {
                var sp = SelfEntity.GetComponent<SparkleEffect>();
                if (sp != null)
                {
                    if (Application.isPlaying) Object.Destroy(sp);
                    else Object.DestroyImmediate(sp);
                }
            }
        }
        base.DeInitialize();
    }
}
