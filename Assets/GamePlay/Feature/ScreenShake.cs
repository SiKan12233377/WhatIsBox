using System.Collections;
using UnityEngine;

/// <summary>
/// 屏幕抖动效果：对主相机进行短暂的随机偏移
/// 使用协程驱动，抖动完毕自动恢复原始位置
/// </summary>
public class ScreenShake : MonoBehaviour
{
    #region 配置
    /// <summary>抖动强度（最大偏移量）</summary>
    public float shakeIntensity = 0.05f;
    /// <summary>抖动持续时间（秒）</summary>
    public float shakeDuration = 0.15f;
    #endregion

    #region 运行时
    private Vector3 originalLocalPos;
    private Coroutine shakeCoroutine;
    #endregion

    #region 生命周期
    private void Awake()
    {
        originalLocalPos = transform.localPosition;
    }
    #endregion

    #region 抖动控制
    /// <summary>
    /// 触发屏幕抖动，如果已在抖动则重置
    /// </summary>
    /// <param name="intensity">抖动强度，为0则使用默认值</param>
    /// <param name="duration">抖动时长，为0则使用默认值</param>
    public void Shake(float intensity = 0f, float duration = 0f)
    {
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeCoroutine(
            intensity > 0 ? intensity : shakeIntensity,
            duration > 0 ? duration : shakeDuration
        ));
    }

    private IEnumerator ShakeCoroutine(float intensity, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(elapsed / duration);
            Vector3 offset = Random.insideUnitSphere * intensity * t;
            offset.z = 0f;
            transform.localPosition = originalLocalPos + offset;
            yield return null;
        }
        transform.localPosition = originalLocalPos;
        shakeCoroutine = null;
    }
    #endregion

    #region 静态接口
    private static ScreenShake instance;

    /// <summary>
    /// 获取或创建ScreenShake实例（挂在主相机上）
    /// </summary>
    public static ScreenShake GetOrCreate()
    {
        if (instance != null) return instance;
        var cam = Camera.main;
        if (cam == null) return null;
        instance = cam.gameObject.GetComponent<ScreenShake>();
        if (instance == null) instance = cam.gameObject.AddComponent<ScreenShake>();
        return instance;
    }

    /// <summary>
    /// 静态触发屏幕抖动
    /// </summary>
    public static void Play(float intensity = 0.04f, float duration = 0.12f)
    {
        var shake = GetOrCreate();
        if (shake != null) shake.Shake(intensity, duration);
    }
    #endregion
}
