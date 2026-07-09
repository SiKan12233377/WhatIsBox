using UnityEngine;

/// <summary>
/// 闪烁粒子特效组件，挂在实体视觉子对象上生成环绕的星星粒子
/// 用于WIN等需要视觉强调的实体，纯代码创建无需额外资源
/// </summary>
public class SparkleEffect : MonoBehaviour
{
    #region 配置
    /// <summary>粒子颜色</summary>
    public Color particleColor = new Color(1f, 0.95f, 0.4f, 1f);
    /// <summary>粒子生成速率</summary>
    public float emissionRate = 8f;
    /// <summary>粒子存活时间</summary>
    public float particleLifetime = 1.2f;
    /// <summary>粒子扩散半径</summary>
    public float spawnRadius = 0.08f;
    /// <summary>粒子最小尺寸</summary>
    public float minSize = 0.02f;
    /// <summary>粒子最大尺寸</summary>
    public float maxSize = 0.06f;
    #endregion

    #region 运行时
    private ParticleSystem ps;
    private static Texture2D sharedCircleTexture;
    private static Sprite sharedCircleSprite;
    #endregion

    #region 生命周期
    private void Start()
    {
        // 创建独立的粒子子对象，挂在视觉子对象下，局部坐标归零
        Transform visualChild = FindVisualChild();
        Transform parent = visualChild != null ? visualChild : transform;

        var particleGo = new GameObject("SparkleParticles");
        particleGo.transform.SetParent(parent, false);
        particleGo.transform.localPosition = Vector3.zero;

        ps = particleGo.AddComponent<ParticleSystem>();
        ConfigureParticleSystem();
    }

    private void OnDestroy()
    {
        // 销毁粒子子对象
        if (ps != null && ps.gameObject != null) Destroy(ps.gameObject);
    }
    #endregion

    #region 查找视觉子对象
    /// <summary>
    /// 找到实体上第一个带SpriteRenderer的子对象，粒子应跟随它
    /// </summary>
    private Transform FindVisualChild()
    {
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) return sr.transform;
        return null;
    }
    #endregion

    #region 圆形贴图生成
    /// <summary>
    /// 生成一个共享的圆形渐变贴图，供所有SparkleEffect复用
    /// 中心亮白，边缘透明，模拟星星光点
    /// </summary>
    private static void EnsureCircleTexture()
    {
        if (sharedCircleTexture != null) return;

        int size = 32;
        sharedCircleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        sharedCircleTexture.name = "SparkleCircle";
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
        sharedCircleSprite = Sprite.Create(sharedCircleTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
    #endregion

    #region 粒子系统配置
    /// <summary>
    /// 纯代码配置ParticleSystem，模拟星星闪烁效果
    /// 粒子从实体周围随机位置生成，向上飘散并逐渐消失
    /// </summary>
    private void ConfigureParticleSystem()
    {
        EnsureCircleTexture();

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        renderer.material.mainTexture = sharedCircleTexture;
        renderer.material.color = Color.white;
        renderer.sortingOrder = 50;

        var main = ps.main;
        main.loop = true;
        main.startLifetime = particleLifetime;
        main.startSpeed = 0.02f;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = particleColor;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 30;

        var emission = ps.emission;
        emission.rateOverTime = emissionRate;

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
                new GradientColorKey(particleColor * 0.8f, 1f),
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.15f),
                new GradientAlphaKey(0.8f, 0.5f),
                new GradientAlphaKey(0f, 1f),
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        var sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0f);
        sizeCurve.AddKey(0.2f, 1f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.03f);
    }
    #endregion
}
