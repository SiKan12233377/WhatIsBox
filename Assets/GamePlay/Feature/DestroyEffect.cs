using UnityEngine;

/// <summary>
/// 实体销毁粒子特效：在指定位置播放一次爆散粒子后自动销毁
/// 纯代码创建无需额外资源，模仿SparkleEffect的ParticleSystem配置模式
/// </summary>
public class DestroyEffect : MonoBehaviour
{
    #region 配置
    /// <summary>粒子颜色</summary>
    public Color particleColor = new Color(1f, 0.6f, 0.3f, 1f);
    /// <summary>粒子存活时间</summary>
    public float particleLifetime = 0.8f;
    /// <summary>爆散速度</summary>
    public float burstSpeed = 0.25f;
    /// <summary>粒子扩散半径</summary>
    public float spawnRadius = 0.03f;
    /// <summary>粒子最小尺寸</summary>
    public float minSize = 0.02f;
    /// <summary>粒子最大尺寸</summary>
    public float maxSize = 0.08f;
    /// <summary>爆散粒子数量</summary>
    public int burstCount = 20;
    #endregion

    #region 运行时
    private ParticleSystem ps;
    private static Texture2D sharedCircleTexture;
    #endregion

    #region 圆形贴图生成
    private static void EnsureCircleTexture()
    {
        if (sharedCircleTexture != null) return;

        int size = 32;
        sharedCircleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        sharedCircleTexture.name = "EffectCircle";
        float center = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = Mathf.Pow(alpha, 1.5f);
                sharedCircleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        sharedCircleTexture.Apply();
    }
    #endregion

    #region 粒子系统配置
    private void ConfigureParticleSystem()
    {
        if (ShaderCache.Instance == null || ShaderCache.GetParticlesShader() == null)
        {
            Destroy(gameObject);
            return;
        }
        EnsureCircleTexture();

        ps = gameObject.AddComponent<ParticleSystem>();

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(ShaderCache.GetParticlesShader());
        renderer.material.mainTexture = sharedCircleTexture;
        renderer.material.color = Color.white;
        renderer.sortingOrder = 50;

        var main = ps.main;
        main.loop = false;
        main.startLifetime = particleLifetime;
        main.startSpeed = burstSpeed;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = particleColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = burstCount;
        main.gravityModifier = 0.1f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var burst = new ParticleSystem.Burst(0f, burstCount);
        emission.SetBursts(new ParticleSystem.Burst[] { burst });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = spawnRadius;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(particleColor, 0.3f),
                new GradientColorKey(particleColor * 0.5f, 1f),
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.8f, 0.4f),
                new GradientAlphaKey(0f, 1f),
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        var sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 1f);
        sizeCurve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // 立即播放
        ps.Play();
        // 播放完毕后销毁整个GameObject
        Destroy(gameObject, particleLifetime + 0.1f);
    }
    #endregion

    #region 静态播放接口
    /// <summary>
    /// 在指定位置播放销毁特效，同一帧内完成位置设置和粒子初始化
    /// </summary>
    /// <param name="position">世界坐标位置</param>
    /// <param name="color">粒子颜色，默认橙红色</param>
    public static void Play(Vector3 position, Color? color = null)
    {
        var go = new GameObject("DestroyEffect");
        go.transform.position = position;
        var effect = go.AddComponent<DestroyEffect>();
        if (color.HasValue) effect.particleColor = color.Value;
        // 立即初始化粒子，不依赖Start()延迟
        effect.ConfigureParticleSystem();
    }
    #endregion
}
