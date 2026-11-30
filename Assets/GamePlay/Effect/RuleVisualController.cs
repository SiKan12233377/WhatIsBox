using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 规则与交互视觉表现控制器：
/// 1. 活跃规则文字块保持100%亮度并在新激活时弹跳反馈，未参与规则的文字块自动柔和变暗（经典Baba Is You核心可读性）
/// 2. 监听撞墙事件播放微弹动画
/// 3. 监听传送事件播放传送粒子与落地弹跳
/// 4. 规则变更后自动刷新全图同格渲染层级
/// </summary>
public class RuleVisualController : MonoBehaviour
{
    public static RuleVisualController Instance { get; private set; }

    private const float ACTIVE_TEXT_BRIGHTNESS = 1.0f;
    private const float INACTIVE_TEXT_BRIGHTNESS = 0.52f;

    private readonly HashSet<EmptyEntityBase> previouslyActiveBlocks = new HashSet<EmptyEntityBase>();
    private float suppressPopUntil;

    public static RuleVisualController EnsureInstance(Transform parent = null)
    {
        if (Instance != null) return Instance;
        var go = new GameObject("RuleVisualController");
        if (parent != null) go.transform.SetParent(parent, false);
        return go.AddComponent<RuleVisualController>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        RuleEngine.OnActiveRulePositionsUpdated += OnActiveRulePositionsUpdated;
        RuleEngine.OnRuleChanged += OnRuleChanged;
        MoveSystem.OnBlockedBump += OnBlockedBump;
        MoveSystem.OnTeleportExecuted += OnTeleportExecuted;
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelStart, OnLevelStart);
    }

    private void OnDestroy()
    {
        RuleEngine.OnActiveRulePositionsUpdated -= OnActiveRulePositionsUpdated;
        RuleEngine.OnRuleChanged -= OnRuleChanged;
        MoveSystem.OnBlockedBump -= OnBlockedBump;
        MoveSystem.OnTeleportExecuted -= OnTeleportExecuted;
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelStart, OnLevelStart);
        if (Instance == this) Instance = null;
    }

    private void OnLevelStart()
    {
        previouslyActiveBlocks.Clear();
        suppressPopUntil = Time.unscaledTime + 0.25f;
    }

    private void OnRuleChanged(RuleChangeInfo info)
    {
        if (GridManager.Instance != null)
        {
            GridManager.Instance.RefreshAllSortingOrders();
        }
    }

    private void OnActiveRulePositionsUpdated(HashSet<Vector2Int> activePositions)
    {
        if (GridManager.Instance == null) return;

        var newlyActive = new HashSet<EmptyEntityBase>();
        bool canPop = Application.isPlaying && Time.unscaledTime >= suppressPopUntil;

        foreach (var entity in GridManager.Instance.GetAllEntities())
        {
            if (entity == null || entity.SelfVisual == null) continue;

            bool isText = entity.GetFeature<TextBlockFeature>() != null;
            bool isWord = entity.GetFeature<Feature_Word>() != null;
            if (!isText && !isWord)
            {
                // 普通非文字实体恢复正常亮度
                entity.SelfVisual.SetBrightness(ACTIVE_TEXT_BRIGHTNESS);
                continue;
            }

            var pos = GridManager.Instance.GetEntityPos(entity);
            bool inActiveRule = activePositions != null && activePositions.Contains(pos);

            if (isText)
            {
                entity.SelfVisual.SetBrightness(inActiveRule ? ACTIVE_TEXT_BRIGHTNESS : INACTIVE_TEXT_BRIGHTNESS);
            }
            else
            {
                // WORD普通实体始终保持清晰可见
                entity.SelfVisual.SetBrightness(ACTIVE_TEXT_BRIGHTNESS);
            }

            if (inActiveRule)
            {
                newlyActive.Add(entity);
                if (canPop && !previouslyActiveBlocks.Contains(entity))
                {
                    entity.SelfVisual.MoveAnimator?.PlayPop(1.2f, 0.16f);
                }
            }
        }

        previouslyActiveBlocks.Clear();
        foreach (var e in newlyActive) previouslyActiveBlocks.Add(e);
    }

    private void OnBlockedBump(EmptyEntityBase entity, MoveDirection direction)
    {
        if (entity?.SelfVisual?.MoveAnimator == null) return;
        float cellSize = GridManager.Instance != null ? GridManager.Instance.CellWorldSize : 0.24f;
        entity.SelfVisual.MoveAnimator.PlayBump(direction, cellSize);
    }

    private void OnTeleportExecuted(EmptyEntityBase entity, Vector2Int fromPos, Vector2Int toPos)
    {
        if (!Application.isPlaying || GridManager.Instance == null) return;

        Vector3 fromWorld = GridManager.Instance.GridToWorldPos(fromPos);
        Vector3 toWorld = GridManager.Instance.GridToWorldPos(toPos);
        Color warpColor = new Color(0.35f, 0.9f, 1f, 1f);

        DestroyEffect.Play(fromWorld, warpColor);
        DestroyEffect.Play(toWorld, warpColor);
        entity?.SelfVisual?.MoveAnimator?.PlayPop(1.25f, 0.18f);
    }
}
