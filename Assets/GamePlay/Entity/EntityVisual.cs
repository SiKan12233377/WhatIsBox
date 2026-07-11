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
            SetupAnimator(roleConfig);
        }
        else if (roleConfig.AnimatorController != null)
        {
            SetupAnimator(roleConfig);
            ScaleSpriteRendererToCell(cellSize, displayColor);
        }
        else
        {
            ShowText(GetDisplayName(roleConfig.CoreName), cellSize, displayColor);
        }
    }
    #endregion

    #region 显示控制
    /// <summary>
    /// 提取显示名：TEXT_BABA → BABA，BABA → BABA
    /// </summary>
    private static string GetDisplayName(string coreName)
    {
        int lastUnderscore = coreName.LastIndexOf('_');
        return lastUnderscore >= 0 ? coreName.Substring(lastUnderscore + 1) : coreName;
    }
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
        }
        if (textMesh != null)
        {
            textMesh.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Animator设置第一帧后，启用SpriteRenderer并设置颜色
    /// </summary>
    private void ScaleSpriteRendererToCell(float cellSize, Color color)
    {
        if (spriteRenderer == null) return;

        spriteRenderer.color = color;
        spriteRenderer.enabled = true;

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

            // 文字需要缩放适配格子，因为TextMesh不像Sprite天然对齐像素
            Renderer textRenderer = textMesh.GetComponent<Renderer>();
            if (textRenderer != null)
            {
                Vector3 boundsSize = textRenderer.bounds.size;
                float maxDim = Mathf.Max(boundsSize.x, boundsSize.y);
                if (maxDim > 0f)
                {
                    float scale = cellSize / maxDim;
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

    #region 颜色控制
    /// <summary>LEVEL实体未解锁时的颜色</summary>
    public static readonly Color LEVEL_LOCKED_COLOR =  new Color(1,0.5f,0);
    /// <summary>LEVEL实体已解锁时的颜色</summary>
    public static readonly Color LEVEL_UNLOCKED_COLOR =new Color(0,1,1);

    /// <summary>
    /// 设置实体视觉颜色（精灵和文字统一设置）
    /// </summary>
    public void SetColor(Color color)
    {
        if (spriteRenderer != null) spriteRenderer.color = color;
        if (textMesh != null) textMesh.color = color;
    }

    /// <summary>
    /// 恢复为配置表中的原始颜色
    /// </summary>
    public void RestoreColor(EmptyEntityBase entity)
    {
        if (entity?.SelfRoleConfig != null) SetColor(entity.SelfRoleConfig.DisplayColor);
    }

    /// <summary>
    /// 应用LEVEL特性的视觉颜色反馈
    /// 仅对非YOU实体生效：YOU实体是玩家操控对象，不应改变颜色
    /// 未解锁→红色，已解锁→蓝色
    /// </summary>
    public void ApplyLevelVisual(EmptyEntityBase entity)
    {
        if (entity.GetFeature<Feature_You>() != null)
        {
            RestoreColor(entity);
            return;
        }
        int targetId = Feature_Level.ParseTargetLevelId(entity);
        if (targetId <= 0)
        {
            RestoreColor(entity);
            return;
        }
        bool unlocked = LevelManager.IsLevelUnlocked(targetId);
        SetColor(unlocked ? LEVEL_UNLOCKED_COLOR : LEVEL_LOCKED_COLOR);
    }
    #endregion

    #region 辅助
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
