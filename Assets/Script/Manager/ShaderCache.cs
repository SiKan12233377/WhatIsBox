using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 全局Shader缓存，解决Shader.Find在打包后返回null的问题
/// 在MainManager所在GameObject的Inspector上拖入所有需要的Shader引用
/// 其他代码通过ShaderCache.GetXxxShader()获取Shader，不使用Shader.Find
/// 所有Shader引用必须拖入，缺失时直接报错，不使用任何fallback
/// </summary>
public class ShaderCache : MonoBehaviour
{
    public static ShaderCache Instance { get; private set; }

    [Header("粒子特效Shader (Particles/Standard Unlit)"), Required]
    public Shader particlesStandardUnlit;

    [Header("网格线Shader (Hidden/Internal-Colored)"), Required]
    public Shader internalColored;

    [Header("过场动画Shader (Hidden/CircleWipe)"), Required]
    public Shader circleWipe;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(Instance);
        }
        Instance = this;
    }

    /// <summary>
    /// 获取粒子特效用的Shader
    /// </summary>
    public static Shader GetParticlesShader()
    {
        return Instance.particlesStandardUnlit;
    }

    /// <summary>
    /// 获取网格线用的Shader
    /// </summary>
    public static Shader GetInternalColoredShader()
    {
        return Instance.internalColored;
    }

    /// <summary>
    /// 获取过场动画用的CircleWipe Shader
    /// </summary>
    public static Shader GetCircleWipeShader()
    {
        return Instance.circleWipe;
    }
}
