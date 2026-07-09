using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 移动系统，负责处理实体移动、推推连锁、碰撞检测、交互判定
/// 
/// 核心流程：
/// 1. 玩家输入/自动移动 -> TryMoveEntity
/// 2. 碰撞检测 -> 计算推推链
/// 3. 执行移动 -> 更新GridManager坐标
/// 4. 规则重扫描 -> 检查规则变化
/// 5. 交互判定 -> YOU+WIN、YOU+DEFEAT、HOT+MELT等
/// </summary>
public class MoveSystem : ManagerBaseCore<MoveSystem>
{
    #region 初始化
    public override void Initizlizairon() { }
    #endregion

    #region 移动入口
    /// <summary>
    /// 尝试移动实体到指定方向
    /// 返回是否成功移动
    /// </summary>
    public bool TryMoveEntity(EmptyEntityBase entity, MoveDirection direction)
    {
        if (entity == null || !LevelManager.Instance.IsLevelActive) return false;

        var currentPos = GridManager.Instance.GetEntityPos(entity);
        if (currentPos.x < 0) return false;

        var offset = direction.ToOffset();
        var targetPos = currentPos + offset;

        if (!GridManager.Instance.IsValidPos(targetPos)) return false;

        var pushChain = CalculatePushChain(targetPos, direction);
        if (pushChain == null) return false;

        bool textBlockMoved = IsTextBlock(entity);
        ExecutePushChain(pushChain, offset, ref textBlockMoved);

        GridManager.Instance.MoveEntityTo(entity, targetPos);
        GridManager.Instance.SyncEntityWorldPos(entity);

        // YOU实体移动时切换方向动画
        if (entity.GetFeature<Feature_You>() != null && entity.SelfVisual != null)
        {
            entity.SelfVisual.PlayDirectionAnimation(direction);
        }

        if (textBlockMoved)
        {
            RuleEngine.Instance.RescanRules();
        }

        CheckInteractions();

        return true;
    }

    /// <summary>
    /// 处理玩家输入方向，移动所有YOU实体
    /// </summary>
    public void HandlePlayerInput(MoveDirection direction)
    {
        if (!LevelManager.Instance.IsLevelActive) return;

        var youEntities = GridManager.Instance.GetAllEntitiesWithFeature<Feature_You>();
        foreach (var entity in youEntities)
        {
            TryMoveEntity(entity, direction);
        }
    }
    #endregion

    #region 推推链计算
    /// <summary>
    /// 计算推推链：从目标位置开始，沿推动方向检查连续的可推实体
    /// 返回null表示推动被阻止，返回空列表表示无阻挡
    /// </summary>
    private List<PushInfo> CalculatePushChain(Vector2Int startPos, MoveDirection direction)
    {
        var chain = new List<PushInfo>();
        var offset = direction.ToOffset();
        var checkPos = startPos;

        while (GridManager.Instance.IsValidPos(checkPos))
        {
            var entitiesAtPos = GridManager.Instance.GetEntitiesAtPos(checkPos);
            bool hasStopEntity = false;
            bool hasPushEntity = false;

            foreach (var entity in entitiesAtPos)
            {
                bool isPush = entity.GetFeature<Feature_Push>() != null;
                bool isStop = entity.GetFeature<Feature_Stop>() != null;
                bool isTextBlock = entity.GetFeature<TextBlockFeature>() != null;

                if (isTextBlock) isPush = true;

                if (isStop && !isPush)
                {
                    hasStopEntity = true;
                }
                if (isPush)
                {
                    hasPushEntity = true;
                    chain.Add(new PushInfo
                    {
                        Entity = entity,
                        FromPos = checkPos,
                        ToPos = checkPos + offset
                    });
                }
            }

            if (hasStopEntity) return null;

            if (!hasPushEntity) break;

            checkPos += offset;
        }

        if (!GridManager.Instance.IsValidPos(checkPos) && chain.Count > 0) return null;

        return chain;
    }
    #endregion

    #region 执行移动
    /// <summary>
    /// 执行推推链中所有实体的移动
    /// 从链末端开始移动，避免覆盖
    /// 同时追踪是否有文字块被移动
    /// </summary>
    private void ExecutePushChain(List<PushInfo> chain, Vector2Int offset, ref bool textBlockMoved)
    {
        for (int i = chain.Count - 1; i >= 0; i--)
        {
            var info = chain[i];
            if (GridManager.Instance.IsValidPos(info.ToPos))
            {
                GridManager.Instance.MoveEntityTo(info.Entity, info.ToPos);
                GridManager.Instance.SyncEntityWorldPos(info.Entity);
                if (IsTextBlock(info.Entity)) textBlockMoved = true;
            }
        }
    }

    /// <summary>
    /// 判断实体是否为文字块（规则变化只在文字块移动时才可能发生）
    /// </summary>
    private bool IsTextBlock(EmptyEntityBase entity)
    {
        return entity?.GetFeature<TextBlockFeature>() != null;
    }
    #endregion

    #region 交互判定
    /// <summary>
    /// 检查所有格子上的实体交互
    /// 处理：YOU+WIN、YOU+DEFEAT、HOT+MELT、OPEN+SHUT、SINK等
    /// </summary>
    private void CheckInteractions()
    {
        var entitiesToDestroy = new HashSet<EmptyEntityBase>();
        bool hasWin = false;

        foreach (var entity in GridManager.Instance.GetAllEntities())
        {
            var pos = GridManager.Instance.GetEntityPos(entity);
            var sameCellEntities = GridManager.Instance.GetEntitiesAtPos(pos);

            CheckYouWinInteraction(sameCellEntities, ref hasWin);
            CheckYouDefeatInteraction(sameCellEntities, entitiesToDestroy);
            CheckHotMeltInteraction(sameCellEntities, entitiesToDestroy);
            CheckOpenShutInteraction(sameCellEntities, entitiesToDestroy);
            CheckSinkInteraction(sameCellEntities, entitiesToDestroy);
        }

        foreach (var entity in entitiesToDestroy)
        {
            LevelManager.Instance.DestroyEntity(entity);
        }

        if (hasWin)
        {
            LevelManager.Instance.TriggerWin();
        }
    }

    /// <summary>
    /// YOU + WIN 交互判定
    /// </summary>
    private void CheckYouWinInteraction(List<EmptyEntityBase> entities, ref bool hasWin)
    {
        bool hasYou = false;
        bool hasWinLocal = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_You>() != null) hasYou = true;
            if (e.GetFeature<Feature_Win>() != null) hasWinLocal = true;
        }
        if (hasYou && hasWinLocal) hasWin = true;
    }

    /// <summary>
    /// YOU + DEFEAT 交互判定：YOU实体被销毁
    /// </summary>
    private void CheckYouDefeatInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool hasDefeat = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Defeat>() != null) hasDefeat = true;
        }
        if (!hasDefeat) return;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_You>() != null) toDestroy.Add(e);
        }
    }

    /// <summary>
    /// HOT + MELT 交互判定：MELT实体被销毁
    /// </summary>
    private void CheckHotMeltInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool hasHot = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Hot>() != null) hasHot = true;
        }
        if (!hasHot) return;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Melt>() != null) toDestroy.Add(e);
        }
    }

    /// <summary>
    /// OPEN + SHUT 交互判定：两者都被销毁
    /// </summary>
    private void CheckOpenShutInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool hasOpen = false;
        bool hasShut = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Open>() != null) hasOpen = true;
            if (e.GetFeature<Feature_Shut>() != null) hasShut = true;
        }
        if (!hasOpen || !hasShut) return;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Open>() != null || e.GetFeature<Feature_Shut>() != null)
                toDestroy.Add(e);
        }
    }

    /// <summary>
    /// SINK 交互判定：任何实体与SINK实体重叠时，两者都被销毁
    /// </summary>
    private void CheckSinkInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        EmptyEntityBase sinkEntity = null;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Sink>() != null) { sinkEntity = e; break; }
        }
        if (sinkEntity == null) return;
        if (entities.Count <= 1) return;

        toDestroy.Add(sinkEntity);
        foreach (var e in entities)
        {
            if (e != sinkEntity) toDestroy.Add(e);
        }
    }
    #endregion
}

#region 推推链数据
/// <summary>
/// 推推链中的单个推动信息
/// </summary>
public struct PushInfo
{
    /// <summary>被推的实体</summary>
    public EmptyEntityBase Entity;
    /// <summary>原始坐标</summary>
    public Vector2Int FromPos;
    /// <summary>目标坐标</summary>
    public Vector2Int ToPos;
}
#endregion
