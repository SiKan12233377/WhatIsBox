using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 实体视觉表现控制器，挂载在默认预制体上
/// 根据EntityRoleConfig的内容决定显示精灵或文字
/// 使用SpriteRenderer和TextMesh，适用于世界空间GameObject
/// 
/// TextMesh模糊问题：通过大字号+缩放解决
/// 尺寸问题：根据GridManager.cellWorldSize自动适配
/// </summary>
public class EntityVisual : MonoBehaviour
{
    #region 外部拖拽组件
    [SerializeField, LabelText("精灵渲染器")]
    private SpriteRenderer spriteRenderer;

    [SerializeField, LabelText("文字网格")]
    private TextMesh textMesh;

    [SerializeField, LabelText("移动动画")]
    public EntityMoveAnimator MoveAnimator;
    #endregion

    #region 尺寸配置
    /// <summary>
    /// TextMesh渲染用的大字号，实际显示大小由缩放控制
    /// 字号越大渲染越清晰，但不要超过300以免性能问题
    /// </summary>
    [SerializeField, LabelText("文字渲染字号"), Range(50, 300)]
    private int textRenderFontSize = 150;

    /// <summary>
    /// 实体在格子内的占比，1.0=撑满格子，0.8=留20%边距
    /// </summary>
    [SerializeField, LabelText("格子内占比"), Range(0.3f, 1f)]
    private float cellFillRatio = 0.85f;
    #endregion

    #region 初始化
    /// <summary>
    /// 根据实体配置设置视觉表现
    /// 有Icon时显示精灵，无Icon时显示文字名称
    /// </summary>
    public void Setup(EntityRoleConfig roleConfig)
    {
        if (roleConfig == null) return;

        float cellSize = GetCellWorldSize();
        Color displayColor = roleConfig.DisplayColor;

        if (roleConfig.Icon != null)
        {
            ShowSprite(roleConfig.Icon, cellSize, displayColor);
        }
        else if (roleConfig.AnimatorController != null)
        {
            EnableSpriteRenderer(cellSize, displayColor);
        }
        else
        {
            ShowText(roleConfig.CoreName, cellSize, displayColor);
        }

        SetupAnimator(roleConfig);
    }
    #endregion

    #region 显示控制
    /// <summary>
    /// 显示精灵，隐藏文字，缩放适配格子大小
    /// </summary>
    public void ShowSprite(Sprite sprite, float cellSize, Color color)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.enabled = true;

            float targetSize = cellSize * cellFillRatio;
            float maxSpriteDim = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            if (maxSpriteDim > 0f)
            {
                float scale = targetSize / maxSpriteDim;
                spriteRenderer.transform.localScale = Vector3.one * scale;
            }
        }
        if (textMesh != null)
        {
            textMesh.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 仅启用SpriteRenderer并设置颜色，不设置sprite（由Animator驱动帧切换）
    /// </summary>
    private void EnableSpriteRenderer(float cellSize, Color color)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
            spriteRenderer.enabled = true;

            float targetSize = cellSize * cellFillRatio;
            spriteRenderer.transform.localScale = Vector3.one * targetSize;
        }
        if (textMesh != null)
        {
            textMesh.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 显示文字，隐藏精灵，缩放适配格子大小
    /// 用大字号渲染再缩放，解决TextMesh模糊问题
    /// </summary>
    public void ShowText(string content, float cellSize, Color color)
    {
        if (textMesh != null)
        {
            textMesh.fontSize = textRenderFontSize;
            textMesh.text = content;
            textMesh.color = color;
            textMesh.characterSize = 1;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.gameObject.SetActive(true);

            float targetSize = cellSize * cellFillRatio;
            Renderer textRenderer = textMesh.GetComponent<Renderer>();
            if (textRenderer != null)
            {
                Vector3 boundsSize = textRenderer.bounds.size;
                float maxDim = Mathf.Max(boundsSize.x, boundsSize.y);
                if (maxDim > 0f)
                {
                    float scale = targetSize / maxDim;
                    textMesh.transform.localScale = Vector3.one * scale;
                }
            }
        }
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }
    }
    #endregion

    #region 动画控制
    /// <summary>
    /// 缓存的Animator引用，SetupAnimator时赋值
    /// </summary>
    private Animator cachedAnimator;

    /// <summary>
    /// 根据配置设置Animator，有AnimatorController时自动挂载并播放
    /// </summary>
    private void SetupAnimator(EntityRoleConfig roleConfig)
    {
        if (roleConfig.AnimatorController == null) return;

        var target = spriteRenderer != null ? spriteRenderer.gameObject : gameObject;
        cachedAnimator = target.GetComponent<Animator>();
        if (cachedAnimator == null)
        {
            cachedAnimator = target.AddComponent<Animator>();
        }

        cachedAnimator.runtimeAnimatorController = roleConfig.AnimatorController;
        cachedAnimator.Play(0);
    }

    /// <summary>
    /// 切换到目标方向的动画状态（如BABA移动时切换Right/Up/Left/Down）
    /// 如果Animator中没有对应状态则忽略
    /// </summary>
    public void PlayDirectionAnimation(MoveDirection direction)
    {
        if (cachedAnimator == null) return;

        string stateName = direction.ToString();
        int stateHash = UnityEngine.Animator.StringToHash(stateName);

        if (cachedAnimator.HasState(0, stateHash))
        {
            cachedAnimator.Play(stateHash, 0, 0f);
        }
    }
    #endregion

    #region 辅助
    /// <summary>
    /// 获取当前格子世界大小
    /// </summary>
    private float GetCellWorldSize()
    {
        try
        {
            return GridManager.Instance.CellWorldSize;
        }
        catch
        {
            return 1f;
        }
    }
    #endregion
}
