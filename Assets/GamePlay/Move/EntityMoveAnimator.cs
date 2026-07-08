using System.Collections;
using UnityEngine;

/// <summary>
/// 实体移动动画组件，挂载到实体上实现平滑移动过渡
/// 逻辑坐标由GridManager即时更新，视觉位置通过协程插值过渡
/// 动画中途被打断时，先瞬移到上一段目标格子点再开始新动画，保证始终沿直角移动
/// </summary>
public class EntityMoveAnimator : MonoBehaviour
{
    #region 配置
    /// <summary>移动动画时长（秒）</summary>
    public float moveDuration = 0.08f;

    /// <summary>缓动曲线</summary>
    public AnimationCurve easeCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 1f),
        new Keyframe(1f, 1f, 1f, 0f));
    #endregion

    #region 运行时状态
    private Coroutine currentCoroutine;
    /// <summary>当前动画的目标格子位置，打断时用于瞬移对齐</summary>
    private Vector3 currentTargetPos;
    private bool isMoving;
    #endregion

    #region 公开接口
    /// <summary>
    /// 从当前位置平滑移动到目标位置
    /// 如果正在移动中则先瞬移到当前目标格子点，再开始新动画
    /// 保证每段动画都从合法格子位置出发，不会出现斜向移动
    /// </summary>
    public void MoveTo(Vector3 targetPos)
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            transform.position = currentTargetPos;
        }
        currentTargetPos = targetPos;
        currentCoroutine = StartCoroutine(AnimateMove(targetPos));
    }

    /// <summary>
    /// 立即设置位置（无动画，用于初始化）
    /// </summary>
    public void TeleportTo(Vector3 targetPos)
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            currentCoroutine = null;
        }
        isMoving = false;
        currentTargetPos = targetPos;
        transform.position = targetPos;
    }

    /// <summary>
    /// 是否正在移动中
    /// </summary>
    public bool IsMoving => isMoving;
    #endregion

    #region 动画协程
    private IEnumerator AnimateMove(Vector3 targetPos)
    {
        isMoving = true;
        Vector3 startPos = transform.position;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            float easedT = easeCurve.Evaluate(t);
            transform.position = Vector3.LerpUnclamped(startPos, targetPos, easedT);
            yield return null;
        }

        transform.position = targetPos;
        isMoving = false;
        currentCoroutine = null;
    }
    #endregion
}
