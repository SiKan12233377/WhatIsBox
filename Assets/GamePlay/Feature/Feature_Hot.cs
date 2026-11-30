using UnityEngine;

/// <summary>
/// 炽热特性：碰触拥有MELT特性的实体时将其融化销毁
/// 附加炽热火星粒子特效
/// </summary>
public class Feature_Hot : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "HOT: 销毁MELT实体";
    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("Hot", "1");
        if (Application.isPlaying && SelfEntity.GetComponent<SparkleEffect>() == null)
        {
            var sp = SelfEntity.gameObject.AddComponent<SparkleEffect>();
            sp.particleColor = new Color(1f, 0.42f, 0.15f, 1f);
            sp.emissionRate = 5f;
        }
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.SelfTagManger.TagRemove("Hot");
            if (SelfEntity.GetFeature<Feature_Win>() == null && SelfEntity.GetFeature<Feature_Tele>() == null)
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
