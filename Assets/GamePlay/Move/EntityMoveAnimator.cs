using System.Collections;
using UnityEngine;

/// <summary>
/// 实体移动动画组件，挂载到实体上实现平滑移动过渡、挤压拉伸弹性、撞墙微弹与激活弹跳特效
/// 逻辑坐标由GridManager即时更新，视觉位置通过协程插值过渡
/// </summary>
public class EntityMoveAnimator : MonoBehaviour
{
    #region 配置
    /// <summary>移动动画时长（秒）</summary>
    public float moveDuration = 0.085f;

    /// <summary>缓动曲线</summary>
    public AnimationCurve easeCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 1.4f),
        new Keyframe(1f, 1f, 0.2f, 0f));

    /// <summary>移动时轻微挤压拉伸幅度</summary>
    public float squashAmount = 0.09f;
    #endregion

    #region 运行时状态
    private Coroutine currentCoroutine;
    private Coroutine bumpCoroutine;
    private Coroutine popCoroutine;
    private Vector3 currentTargetPos;
    private Vector3 baseScale = Vector3.one;
    private bool baseScaleRecorded;
    private bool isMoving;
    #endregion

    #region 生命周期
    private void EnsureBaseScale()
    {
        if (!baseScaleRecorded)
        {
            baseScale = transform.localScale;
            baseScaleRecorded = true;
        }
    }
    #endregion

    #region 公开接口
    /// <summary>
    /// 从当前位置平滑移动到目标位置（带轻微弹性挤压拉伸）
    /// </summary>
    public void MoveTo(Vector3 targetPos)
    {
        EnsureBaseScale();
        StopBumpIfRunning();

        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            transform.position = currentTargetPos;
            transform.localScale = baseScale;
        }
        currentTargetPos = targetPos;
        if (!gameObject.activeInHierarchy)
        {
            transform.position = targetPos;
            return;
        }
        currentCoroutine = StartCoroutine(AnimateMove(targetPos));
    }

    /// <summary>
    /// 立即设置位置（无动画，用于初始化或瞬移）
    /// </summary>
    public void TeleportTo(Vector3 targetPos)
    {
        EnsureBaseScale();
        StopBumpIfRunning();

        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            currentCoroutine = null;
        }
        isMoving = false;
        currentTargetPos = targetPos;
        transform.position = targetPos;
        transform.localScale = baseScale;
    }

    /// <summary>
    /// 撞墙微弹动画：朝受阻方向轻推一小段距离后弹回
    /// </summary>
    public void PlayBump(MoveDirection direction, float cellSize = 0.24f)
    {
        if (!gameObject.activeInHierarchy || isMoving) return;
        EnsureBaseScale();
        StopBumpIfRunning();
        bumpCoroutine = StartCoroutine(AnimateBump(direction, cellSize * 0.16f, 0.09f));
    }

    /// <summary>
    /// 弹跳缩放动画（用于规则新激活、传送到达、新实体生成等反馈）
    /// </summary>
    public void PlayPop(float peakScale = 1.18f, float duration = 0.15f)
    {
        if (!gameObject.activeInHierarchy) return;
        EnsureBaseScale();
        if (popCoroutine != null)
        {
            StopCoroutine(popCoroutine);
            transform.localScale = baseScale;
        }
        popCoroutine = StartCoroutine(AnimatePop(peakScale, duration));
    }

    public bool IsMoving => isMoving;
    #endregion

    #region 动画协程
    private void StopBumpIfRunning()
    {
        if (bumpCoroutine != null)
        {
            StopCoroutine(bumpCoroutine);
            bumpCoroutine = null;
            transform.position = currentTargetPos;
        }
    }

    private IEnumerator AnimateMove(Vector3 targetPos)
    {
        isMoving = true;
        Vector3 startPos = transform.position;
        Vector3 delta = targetPos - startPos;
        bool horizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            float easedT = easeCurve.Evaluate(t);
            transform.position = Vector3.LerpUnclamped(startPos, targetPos, easedT);

            // 中段轻微沿运动方向拉伸，落地恢复
            float arc = Mathf.Sin(t * Mathf.PI) * squashAmount;
            if (horizontal)
                transform.localScale = new Vector3(baseScale.x * (1f + arc), baseScale.y * (1f - arc * 0.7f), baseScale.z);
            else
                transform.localScale = new Vector3(baseScale.x * (1f - arc * 0.7f), baseScale.y * (1f + arc), baseScale.z);

            yield return null;
        }

        transform.position = targetPos;
        transform.localScale = baseScale;
        isMoving = false;
        currentCoroutine = null;
    }

    private IEnumerator AnimateBump(MoveDirection direction, float distance, float duration)
    {
        Vector3 origin = currentTargetPos;
        var offset2D = direction.ToOffset();
        Vector3 bumpOffset = new Vector3(offset2D.x, offset2D.y, 0f) * distance;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float wave = Mathf.Sin(t * Mathf.PI);
            transform.position = origin + bumpOffset * wave;
            yield return null;
        }

        transform.position = origin;
        bumpCoroutine = null;
    }

    private IEnumerator AnimatePop(float peakScale, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scaleMul = 1f + Mathf.Sin(t * Mathf.PI) * (peakScale - 1f);
            transform.localScale = baseScale * scaleMul;
            yield return null;
        }

        transform.localScale = baseScale;
        popCoroutine = null;
    }
    #endregion
}
