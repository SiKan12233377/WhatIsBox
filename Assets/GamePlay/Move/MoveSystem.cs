using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 移动系统，负责处理玩家回合、实体移动、推推连锁、拉动、交换、传送、蔓延、自动移动与交互判定
/// 
/// 完整回合流程（HandlePlayerInput / HandleWaitTurn）：
/// 1. 拍摄操作前快照（仅当本回合确实产生状态变化时压入撤回栈）
/// 2. 玩家移动：按移动方向由前向后排序所有YOU实体，依次执行移动（含CHILL冰冻/IDLE/REVERSE/SWAP/推推链/PULL拉动）
/// 3. 规则刷新：若文字块或WORD实体发生位移则重扫描规则，并重新评估条件规则
/// 4. 回合末自动行为：MOVE自动移动与折返 → SHIFT传送带 → FALL四向坠落 → TELE同类传送 → MORE蔓延 → MAKE生成
/// 5. 交互判定：WEAK销毁 + DEFEAT + HOT/MELT + OPEN/SHUT + SINK（全面遵循FLOAT分层隔离）
/// 6. 先执行销毁（触发HAS），再重扫文字/条件规则，最后在存活实体上判定 EXIT / WIN / LEVEL
/// </summary>
public class MoveSystem : ManagerBase<MoveSystem>
{
    #region 常量
    /// <summary>MORE蔓延与MAKE生成的地图实体总数安全上限，防止指数爆炸卡顿</summary>
    public const int MAX_ENTITY_SAFETY_CAP = 200;
    #endregion

    #region 事件（供音效、视觉反馈与HUD监听）
    /// <summary>回合结束且步数+1时触发，参数为当前总步数</summary>
    public static event Action<int> OnTurnCompleted;
    /// <summary>普通移动成功时触发</summary>
    public static event Action OnMoveExecuted;
    /// <summary>推动至少一个实体时触发</summary>
    public static event Action OnPushExecuted;
    /// <summary>实体移动受阻时触发（用于撞墙微弹动画与音效）</summary>
    public static event Action<EmptyEntityBase, MoveDirection> OnBlockedBump;
    /// <summary>实体触发TELE瞬移时触发（实体、起点、终点）</summary>
    public static event Action<EmptyEntityBase, Vector2Int, Vector2Int> OnTeleportExecuted;
    /// <summary>OPEN+SHUT互销解锁时触发</summary>
    public static event Action OnOpenShutTriggered;
    /// <summary>实体因DEFEAT/SINK/MELT/WEAK销毁时触发</summary>
    public static event Action OnEntityHazardDestroyed;
    #endregion

    #region 步数统计
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("当前关卡步数")]
    public int CurrentStepCount { get; private set; }

    /// <summary>设置步数（由LevelManager加载关卡或UndoManager回滚时调用）</summary>
    public void SetStepCount(int count)
    {
        CurrentStepCount = Mathf.Max(0, count);
        OnTurnCompleted?.Invoke(CurrentStepCount);
    }
    #endregion

    #region 初始化
    public override void Initizlizairon() { }
    #endregion

    #region 玩家回合入口
    /// <summary>
    /// 处理玩家输入方向：移动所有拥有YOU特性的实体，随后推进回合末自动行为与交互判定
    /// </summary>
    public void HandlePlayerInput(MoveDirection direction)
    {
        if (!LevelManager.Instance.IsLevelActive) return;

        var preSnapshot = UndoManager.Instance != null ? UndoManager.Instance.CaptureSnapshot() : null;

        // 按移动方向由前向后排序YOU实体，防止相邻多个YOU互相挡路
        var youEntities = GridManager.Instance.GetAllEntitiesWithFeature<Feature_You>();
        SortEntitiesAlongDirection(youEntities, direction);

        bool anyChanged = false;
        bool anyMoved = false;
        bool anyPushed = false;
        bool textBlockMoved = false;

        foreach (var entity in youEntities)
        {
            if (entity == null || GridManager.Instance.GetEntityPos(entity).x < 0) continue;

            var effectiveDir = entity.GetFeature<Feature_Reverse>() != null ? direction.Opposite() : direction;
            var prevFacing = entity.FacingDirection;

            bool moved = TryMoveSingleEntityCore(entity, direction, isPlayerControlled: true,
                ref textBlockMoved, ref anyPushed);

            if (moved)
            {
                anyMoved = true;
                anyChanged = true;
            }
            else
            {
                // 即使受阻，YOU仍转向对应方向（影响FACING条件规则和视觉朝向）
                if (entity.GetFeature<Feature_Idle>() == null && !IsFrozenByChill(entity))
                {
                    if (prevFacing != effectiveDir)
                    {
                        entity.SetFacingDirection(effectiveDir);
                        entity.SelfVisual?.PlayDirectionAnimation(effectiveDir);
                        // 若存在FACING条件规则，原地转向本身也是有效状态变化
                        if (HasActiveFacingCondition()) anyChanged = true;
                    }
                    OnBlockedBump?.Invoke(entity, effectiveDir);
                }
            }
        }

        CompleteTurn(preSnapshot, anyChanged, anyMoved, anyPushed, textBlockMoved);
    }

    /// <summary>
    /// 玩家按空格原地等待一回合：不移动YOU，但推进MOVE/SHIFT/FALL/TELE/MORE/MAKE与交互判定
    /// </summary>
    public void HandleWaitTurn()
    {
        if (!LevelManager.Instance.IsLevelActive) return;

        var preSnapshot = UndoManager.Instance != null ? UndoManager.Instance.CaptureSnapshot() : null;
        CompleteTurn(preSnapshot, anyChanged: false, anyMoved: false, anyPushed: false, textBlockMoved: false, isWaitTurn: true);
    }

    /// <summary>
    /// 单实体移动公共接口（供外部调用或测试直接驱动单个实体移动）
    /// </summary>
    public bool TryMoveEntity(EmptyEntityBase entity, MoveDirection direction)
    {
        if (entity == null || !LevelManager.Instance.IsLevelActive) return false;

        bool textBlockMoved = false;
        bool anyPushed = false;
        bool moved = TryMoveSingleEntityCore(entity, direction, isPlayerControlled: false,
            ref textBlockMoved, ref anyPushed);

        if (!moved) return false;

        if (textBlockMoved)
        {
            RuleEngine.Instance.RescanRules();
        }
        RuleApplier.Instance?.EvaluateConditionalRules();
        ResolveAllInteractionsAndWin();
        return true;
    }
    #endregion

    #region 回合结算管线
    /// <summary>
    /// 回合结算统一管线：重扫规则 → 条件求值 → 自动移动/传送/蔓延/生成 → 交互销毁 → 胜负判定 → 智能压入撤回栈
    /// </summary>
    private void CompleteTurn(UndoManager.GameStateSnapshot preSnapshot,
        bool anyChanged, bool anyMoved, bool anyPushed, bool textBlockMoved, bool isWaitTurn = false)
    {
        // 1. 若文字块或WORD实体移动过，先刷新规则
        if (textBlockMoved)
        {
            RuleEngine.Instance.RescanRules();
            textBlockMoved = false;
        }

        // 2. 评估条件规则（玩家刚走到ON/NEAR/FACING格子时立即生效）
        RuleApplier.Instance?.EvaluateConditionalRules();

        // 3. 回合末自动行为（MOVE → SHIFT → FALL → TELE → MORE → MAKE）
        if (LevelManager.Instance.IsLevelActive)
        {
            bool autoChanged = ProcessTurnEndAutoBehaviors(ref textBlockMoved);
            if (autoChanged) anyChanged = true;

            if (textBlockMoved)
            {
                RuleEngine.Instance.RescanRules();
                textBlockMoved = false;
            }
            RuleApplier.Instance?.EvaluateConditionalRules();
        }

        // 4. 交互与胜负判定
        if (LevelManager.Instance.IsLevelActive)
        {
            bool interactionChanged = ResolveAllInteractionsAndWin();
            if (interactionChanged) anyChanged = true;
        }

        // 5. 智能撤回与步数统计：仅在状态确实变化时压入撤回栈并递增步数
        if (anyChanged || (isWaitTurn && anyChanged))
        {
            if (preSnapshot != null && UndoManager.Instance != null)
            {
                UndoManager.Instance.PushSnapshot(preSnapshot);
            }
            CurrentStepCount++;
            OnTurnCompleted?.Invoke(CurrentStepCount);

            if (anyPushed) OnPushExecuted?.Invoke();
            else if (anyMoved) OnMoveExecuted?.Invoke();
        }
    }
    #endregion

    #region 单实体移动核心（含CHILL/IDLE/REVERSE/SWAP/推推链/PULL）
    private bool TryMoveSingleEntityCore(EmptyEntityBase entity, MoveDirection direction, bool isPlayerControlled,
        ref bool textBlockMoved, ref bool anyPushed)
    {
        if (entity == null || !LevelManager.Instance.IsLevelActive) return false;

        // IDLE实体完全不参与移动
        if (entity.GetFeature<Feature_Idle>() != null) return false;

        // CHILL冰冻检查：与CHILL实体正交相邻（同FLOAT层）时无法移动
        if (IsFrozenByChill(entity)) return false;

        // REVERSE特性：反转移动方向
        if (entity.GetFeature<Feature_Reverse>() != null)
            direction = direction.Opposite();

        var oldPos = GridManager.Instance.GetEntityPos(entity);
        if (oldPos.x < 0) return false;

        var offset = direction.ToOffset();
        var targetPos = oldPos + offset;

        if (!GridManager.Instance.IsValidPos(targetPos)) return false;

        // ===== SWAP优先处理 =====
        // 目标位置有SWAP实体，或移动发起者自身拥有SWAP且目标格有其他非IDLE实体时互换位置
        var swapEntity = FindSwapPartner(targetPos, entity);
        if (swapEntity != null)
        {
            var swapPos = GridManager.Instance.GetEntityPos(swapEntity);
            GridManager.Instance.MoveEntityTo(entity, swapPos);
            GridManager.Instance.MoveEntityTo(swapEntity, oldPos);
            GridManager.Instance.SyncEntityWorldPos(entity);
            GridManager.Instance.SyncEntityWorldPos(swapEntity);

            entity.SetFacingDirection(direction);
            entity.SelfVisual?.PlayDirectionAnimation(direction);

            if (IsRuleParticipant(entity) || IsRuleParticipant(swapEntity))
                textBlockMoved = true;

            anyPushed = true;
            return true;
        }

        // ===== 推推链计算 =====
        bool moverIsFloat = entity.GetFeature<Feature_Float>() != null;
        bool moverIsOpen = entity.GetFeature<Feature_Open>() != null;
        var pushChain = CalculatePushChain(targetPos, direction, moverIsFloat, moverIsOpen);
        if (pushChain == null) return false;

        if (IsRuleParticipant(entity)) textBlockMoved = true;
        if (pushChain.Count > 0) anyPushed = true;

        // 从链末端逆序执行推动
        ExecutePushChain(pushChain, ref textBlockMoved);

        // 发起者移动到targetPos
        GridManager.Instance.MoveEntityTo(entity, targetPos);
        GridManager.Instance.SyncEntityWorldPos(entity);

        // 更新朝向与方向动画
        entity.SetFacingDirection(direction);
        entity.SelfVisual?.PlayDirectionAnimation(direction);

        // ===== PULL拉动跟随（修复坐标：从oldPos的后方拉向oldPos，支持连续PULL链） =====
        HandlePullChain(entity, oldPos, direction, ref textBlockMoved, ref anyPushed);

        return true;
    }

    /// <summary>
    /// 计算推推链（支持OPEN实体进入SHUT+STOP的锁门格完成开锁互销）
    /// </summary>
    private List<PushInfo> CalculatePushChain(Vector2Int startPos, MoveDirection direction, bool moverIsFloat, bool moverIsOpen)
    {
        var chain = new List<PushInfo>();
        var offset = direction.ToOffset();
        var checkPos = startPos;
        bool currentFloat = moverIsFloat;
        bool incomingHasOpen = moverIsOpen;

        while (GridManager.Instance.IsValidPos(checkPos))
        {
            var entitiesAtPos = GridManager.Instance.GetEntitiesAtPos(checkPos);
            bool hasStopEntity = false;
            bool hasPushEntity = false;
            bool nextFloat = currentFloat;
            bool nextHasOpen = false;

            foreach (var entity in entitiesAtPos)
            {
                if (entity == null) continue;
                if (entity.GetFeature<Feature_Idle>() != null) continue;

                bool isPush = entity.GetFeature<Feature_Push>() != null
                    || entity.GetFeature<TextBlockFeature>() != null
                    || entity.GetFeature<Feature_Word>() != null;
                bool isStop = entity.GetFeature<Feature_Stop>() != null;
                bool isShut = entity.GetFeature<Feature_Shut>() != null;
                bool entityIsFloat = entity.GetFeature<Feature_Float>() != null;

                // OPEN实体可以进入同层的SHUT+STOP门格（进入后由CheckOpenShutInteraction互销开锁）
                if (isStop && isShut && incomingHasOpen && currentFloat == entityIsFloat)
                {
                    isStop = false;
                }

                // 被CHILL冻结的实体不可被推动，视为阻挡
                if (isPush && IsFrozenByChill(entity))
                {
                    hasStopEntity = true;
                    continue;
                }

                // FLOAT穿越非FLOAT的STOP阻挡（双向兼容：推进者FLOAT或障碍物FLOAT与推进者分层）
                if (isStop && !isPush && currentFloat != entityIsFloat)
                {
                    isStop = false;
                }

                // PUSH实体若与推进者不在同一FLOAT层，则不参与阻挡也不被推动（文字块除外，文字块始终可推）
                if (isPush && !isStop && currentFloat != entityIsFloat && entity.GetFeature<TextBlockFeature>() == null)
                {
                    continue;
                }

                if (isStop && !isPush)
                {
                    hasStopEntity = true;
                }
                if (isPush)
                {
                    hasPushEntity = true;
                    nextFloat = entityIsFloat;
                    if (entity.GetFeature<Feature_Open>() != null) nextHasOpen = true;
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

            currentFloat = nextFloat;
            incomingHasOpen = nextHasOpen;
            checkPos += offset;
        }

        if (!GridManager.Instance.IsValidPos(checkPos) && chain.Count > 0) return null;
        return chain;
    }

    /// <summary>
    /// 逆序执行推推链移动
    /// </summary>
    private void ExecutePushChain(List<PushInfo> chain, ref bool textBlockMoved)
    {
        for (int i = chain.Count - 1; i >= 0; i--)
        {
            var info = chain[i];
            if (GridManager.Instance.IsValidPos(info.ToPos))
            {
                GridManager.Instance.MoveEntityTo(info.Entity, info.ToPos);
                GridManager.Instance.SyncEntityWorldPos(info.Entity);
                if (IsRuleParticipant(info.Entity)) textBlockMoved = true;
            }
        }
    }

    /// <summary>
    /// 处理PULL拉动链：当实体从oldPos朝moveDir移走后，检查oldPos反方向相邻格的PULL实体，
    /// 逐格拉向前一个空出的位置（支持连续多个PULL串联拉动！）
    /// </summary>
    private void HandlePullChain(EmptyEntityBase mover, Vector2Int moverOldPos, MoveDirection moveDir,
        ref bool textBlockMoved, ref bool anyPushed)
    {
        var backOffset = moveDir.Opposite().ToOffset();
        var destPos = moverOldPos;
        var sourcePos = moverOldPos + backOffset;
        int maxSteps = Mathf.Max(GridManager.Instance.MapWidth, GridManager.Instance.MapHeight);

        for (int step = 0; step < maxSteps; step++)
        {
            if (!GridManager.Instance.IsValidPos(sourcePos)) break;

            var entitiesAtSource = new List<EmptyEntityBase>(GridManager.Instance.GetEntitiesAtPos(sourcePos));
            var pullEntities = new List<EmptyEntityBase>();

            foreach (var e in entitiesAtSource)
            {
                if (e == null || e == mover) continue;
                if (e.GetFeature<Feature_Pull>() == null) continue;
                if (e.GetFeature<Feature_Idle>() != null) continue;
                if (IsFrozenByChill(e)) continue;
                pullEntities.Add(e);
            }

            if (pullEntities.Count == 0) break;

            // 检查目标格destPos是否被STOP挡住（排除PULL本身）
            bool destBlocked = false;
            foreach (var destEntity in GridManager.Instance.GetEntitiesAtPos(destPos))
            {
                if (destEntity == null || destEntity == mover) continue;
                if (destEntity.GetFeature<Feature_Stop>() != null && destEntity.GetFeature<Feature_Float>() == null)
                {
                    destBlocked = true;
                    break;
                }
            }
            if (destBlocked) break;

            foreach (var pulled in pullEntities)
            {
                GridManager.Instance.MoveEntityTo(pulled, destPos);
                GridManager.Instance.SyncEntityWorldPos(pulled);
                pulled.SetFacingDirection(moveDir);
                if (IsRuleParticipant(pulled)) textBlockMoved = true;
                anyPushed = true;
            }

            destPos = sourcePos;
            sourcePos += backOffset;
        }
    }

    /// <summary>
    /// 查找SWAP交换伙伴：
    /// 1. 目标格存在SWAP实体 → 与其交换
    /// 2. 移动发起者自身是SWAP → 与目标格第一个非IDLE实体交换
    /// </summary>
    private EmptyEntityBase FindSwapPartner(Vector2Int targetPos, EmptyEntityBase mover)
    {
        var entitiesAtPos = GridManager.Instance.GetEntitiesAtPos(targetPos);
        foreach (var e in entitiesAtPos)
        {
            if (e == null || e == mover) continue;
            if (e.GetFeature<Feature_Idle>() != null) continue;
            if (e.GetFeature<Feature_Swap>() != null) return e;
        }

        if (mover.GetFeature<Feature_Swap>() != null)
        {
            foreach (var e in entitiesAtPos)
            {
                if (e == null || e == mover) continue;
                if (e.GetFeature<Feature_Idle>() != null) continue;
                return e;
            }
        }
        return null;
    }
    #endregion

    #region 回合末自动行为（MOVE / SHIFT / FALL / TELE / MORE / MAKE）
    private bool ProcessTurnEndAutoBehaviors(ref bool textBlockMoved)
    {
        bool anyChanged = false;

        // 1. MOVE 自动移动（碰壁折返）
        if (ProcessMoveEntities(ref textBlockMoved)) anyChanged = true;

        // 2. SHIFT 传送带（推动位于自身格上的其他实体）
        if (ProcessShiftEntities(ref textBlockMoved)) anyChanged = true;

        // 3. TELE 同类瞬移传送门
        if (ProcessTeleEntities(ref textBlockMoved)) anyChanged = true;

        // 4. MORE 四周蔓延复制
        if (ProcessMoreEntities(ref textBlockMoved)) anyChanged = true;

        // 5. MAKE 生成目标实体
        if (RuleApplier.Instance != null && RuleApplier.Instance.ApplyMakeRules())
        {
            anyChanged = true;
        }

        // 6. FALL / FALLUP / FALLLEFT / FALLRIGHT 四向坠落（放在MAKE/MORE之后，让新生成实体立刻受重力下落）
        if (ProcessFallEntities(ref textBlockMoved)) anyChanged = true;

        return anyChanged;
    }

    private bool ProcessMoveEntities(ref bool textBlockMoved)
    {
        var movers = GridManager.Instance.GetAllEntitiesWithFeature<Feature_Move>();
        if (movers.Count == 0) return false;

        bool changed = false;
        bool dummyPush = false;

        foreach (var entity in movers)
        {
            if (entity == null || GridManager.Instance.GetEntityPos(entity).x < 0) continue;
            var moveFeat = entity.GetFeature<Feature_Move>();
            if (moveFeat == null) continue;

            bool moved = TryMoveSingleEntityCore(entity, moveFeat.CurrentDirection, isPlayerControlled: false,
                ref textBlockMoved, ref dummyPush);
            if (moved)
            {
                changed = true;
            }
            else
            {
                moveFeat.ReverseDirection();
                entity.SelfVisual?.PlayDirectionAnimation(moveFeat.CurrentDirection);
                changed = true;
            }
        }
        return changed;
    }

    private bool ProcessShiftEntities(ref bool textBlockMoved)
    {
        var shifters = GridManager.Instance.GetAllEntitiesWithFeature<Feature_Shift>();
        if (shifters.Count == 0) return false;

        bool changed = false;
        bool dummyPush = false;
        var shiftedThisTurn = new HashSet<EmptyEntityBase>();

        foreach (var shifter in shifters)
        {
            if (shifter == null) continue;
            var shiftFeat = shifter.GetFeature<Feature_Shift>();
            if (shiftFeat == null) continue;

            var pos = GridManager.Instance.GetEntityPos(shifter);
            if (pos.x < 0) continue;

            var riders = new List<EmptyEntityBase>(GridManager.Instance.GetEntitiesAtPos(pos));
            foreach (var rider in riders)
            {
                if (rider == null || rider == shifter) continue;
                if (shiftedThisTurn.Contains(rider)) continue;
                if (!SameFloatLayer(shifter, rider)) continue;

                if (TryMoveSingleEntityCore(rider, shiftFeat.CurrentDirection, isPlayerControlled: false,
                    ref textBlockMoved, ref dummyPush))
                {
                    shiftedThisTurn.Add(rider);
                    changed = true;
                }
            }
        }
        return changed;
    }

    private bool ProcessFallEntities(ref bool textBlockMoved)
    {
        bool changed = false;
        changed |= RunFallForFeature<Feature_Fall>(MoveDirection.Down, ref textBlockMoved);
        changed |= RunFallForFeature<Feature_FallUp>(MoveDirection.Up, ref textBlockMoved);
        changed |= RunFallForFeature<Feature_FallLeft>(MoveDirection.Left, ref textBlockMoved);
        changed |= RunFallForFeature<Feature_FallRight>(MoveDirection.Right, ref textBlockMoved);
        return changed;
    }

    private bool RunFallForFeature<T>(MoveDirection fallDir, ref bool textBlockMoved) where T : Entity_FeatureBase
    {
        var fallers = GridManager.Instance.GetAllEntitiesWithFeature<T>();
        if (fallers.Count == 0) return false;

        SortEntitiesAlongDirection(fallers, fallDir);

        bool changed = false;
        int maxSteps = Mathf.Max(GridManager.Instance.MapWidth, GridManager.Instance.MapHeight);

        foreach (var entity in fallers)
        {
            if (entity == null || entity.GetFeature<Feature_Idle>() != null || IsFrozenByChill(entity)) continue;

            bool entityFloat = entity.GetFeature<Feature_Float>() != null;
            var offset = fallDir.ToOffset();

            for (int step = 0; step < maxSteps; step++)
            {
                var pos = GridManager.Instance.GetEntityPos(entity);
                if (pos.x < 0) break;
                var nextPos = pos + offset;
                if (!GridManager.Instance.IsValidPos(nextPos)) break;

                // FALL 碰到 STOP 或 PUSH 停下（不推开下方物体，纯重力坠落）
                if (IsCellBlockingFall(nextPos, entityFloat)) break;

                GridManager.Instance.MoveEntityTo(entity, nextPos);
                GridManager.Instance.SyncEntityWorldPos(entity);
                if (IsRuleParticipant(entity)) textBlockMoved = true;
                changed = true;
            }
        }
        return changed;
    }

    private bool IsCellBlockingFall(Vector2Int pos, bool fallerFloat)
    {
        foreach (var e in GridManager.Instance.GetEntitiesAtPos(pos))
        {
            if (e == null || e.GetFeature<Feature_Idle>() != null) continue;
            bool eFloat = e.GetFeature<Feature_Float>() != null;
            if (fallerFloat != eFloat) continue;
            if (e.GetFeature<Feature_Stop>() != null
                || e.GetFeature<Feature_Push>() != null
                || e.GetFeature<TextBlockFeature>() != null)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// TELE传送门逻辑：同名词的多个TELE实体组成循环传送链
    /// 当非TELE实体与某个TELE实体位于同格且FLOAT层一致时，传送至下一个同类TELE实体的位置
    /// </summary>
    private bool ProcessTeleEntities(ref bool textBlockMoved)
    {
        var allTele = GridManager.Instance.GetAllEntitiesWithFeature<Feature_Tele>();
        if (allTele.Count < 2) return false;

        // 按名词分组并按坐标排序，保证传送目标100%确定性
        var groups = new Dictionary<string, List<EmptyEntityBase>>();
        foreach (var tele in allTele)
        {
            if (tele == null || GridManager.Instance.GetEntityPos(tele).x < 0) continue;
            string noun = RuleApplier.GetEntityNoun(tele);
            if (!groups.ContainsKey(noun)) groups[noun] = new List<EmptyEntityBase>();
            groups[noun].Add(tele);
        }

        bool changed = false;
        var teleportedThisTurn = new HashSet<EmptyEntityBase>();

        foreach (var kvp in groups)
        {
            var portals = kvp.Value;
            if (portals.Count < 2) continue;

            portals.Sort((a, b) =>
            {
                var pa = GridManager.Instance.GetEntityPos(a);
                var pb = GridManager.Instance.GetEntityPos(b);
                int cmp = pa.y.CompareTo(pb.y);
                return cmp != 0 ? cmp : pa.x.CompareTo(pb.x);
            });

            // 收集所有待传送移动（避免循环中重复传送同一实体）
            var pendingWarps = new List<(EmptyEntityBase traveler, Vector2Int fromPos, Vector2Int toPos)>();
            for (int i = 0; i < portals.Count; i++)
            {
                var portal = portals[i];
                var fromPos = GridManager.Instance.GetEntityPos(portal);
                var destPortal = portals[(i + 1) % portals.Count];
                var toPos = GridManager.Instance.GetEntityPos(destPortal);
                if (fromPos == toPos) continue;

                var occupants = GridManager.Instance.GetEntitiesAtPos(fromPos);
                foreach (var occ in occupants)
                {
                    if (occ == null || occ == portal) continue;
                    if (occ.GetFeature<Feature_Tele>() != null) continue;
                    if (teleportedThisTurn.Contains(occ)) continue;
                    if (!SameFloatLayer(portal, occ)) continue;

                    pendingWarps.Add((occ, fromPos, toPos));
                    teleportedThisTurn.Add(occ);
                }
            }

            foreach (var warp in pendingWarps)
            {
                GridManager.Instance.MoveEntityTo(warp.traveler, warp.toPos);
                GridManager.Instance.TeleportEntityWorldPos(warp.traveler);
                OnTeleportExecuted?.Invoke(warp.traveler, warp.fromPos, warp.toPos);
                if (IsRuleParticipant(warp.traveler)) textBlockMoved = true;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>
    /// MORE蔓延复制逻辑：每个MORE实体向四个正交相邻的可通行空位复制自身（受安全上限保护）
    /// </summary>
    private bool ProcessMoreEntities(ref bool textBlockMoved)
    {
        var moreEntities = GridManager.Instance.GetAllEntitiesWithFeature<Feature_More>();
        if (moreEntities.Count == 0) return false;
        if (GridManager.Instance.EntityCount >= MAX_ENTITY_SAFETY_CAP) return false;

        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        var toSpawn = new List<(EntityRoleConfig config, Vector2Int pos, MoveDirection facing, string noun)>();

        foreach (var entity in moreEntities)
        {
            if (entity == null || entity.SelfRoleConfig == null) continue;
            var pos = GridManager.Instance.GetEntityPos(entity);
            if (pos.x < 0) continue;

            string noun = RuleApplier.GetEntityNoun(entity);
            bool isFloat = entity.GetFeature<Feature_Float>() != null;

            foreach (var d in dirs)
            {
                var targetPos = pos + d;
                if (!GridManager.Instance.IsValidPos(targetPos)) continue;
                if (!CanMoreSpreadInto(targetPos, noun, isFloat)) continue;

                // 防止同一轮向同一格重复加入同类生成任务
                bool alreadyQueued = false;
                foreach (var q in toSpawn)
                {
                    if (q.pos == targetPos && q.noun == noun) { alreadyQueued = true; break; }
                }
                if (alreadyQueued) continue;

                toSpawn.Add((entity.SelfRoleConfig, targetPos, entity.FacingDirection, noun));
            }
        }

        bool spawnedAny = false;
        foreach (var item in toSpawn)
        {
            if (GridManager.Instance.EntityCount >= MAX_ENTITY_SAFETY_CAP) break;
            var created = LevelManager.Instance.CreateEntity(item.config, item.pos);
            if (created != null)
            {
                created.SetFacingDirection(item.facing);
                RuleApplier.ReapplyAllRulesForEntity(created);
                if (IsRuleParticipant(created)) textBlockMoved = true;
                spawnedAny = true;
            }
        }

        return spawnedAny;
    }

    private bool CanMoreSpreadInto(Vector2Int pos, string noun, bool spreaderFloat)
    {
        foreach (var e in GridManager.Instance.GetEntitiesAtPos(pos))
        {
            if (e == null) continue;
            // 同格已有同名实体则不重复生成
            if (string.Equals(RuleApplier.GetEntityNoun(e), noun, StringComparison.OrdinalIgnoreCase))
                return false;
            // 被同层STOP阻挡则不蔓延进去
            if (e.GetFeature<Feature_Stop>() != null && (e.GetFeature<Feature_Float>() != null) == spreaderFloat)
                return false;
        }
        return true;
    }
    #endregion

    #region 交互与胜负判定（严格遵循：先销毁→重扫→再判胜负，全面支持FLOAT分层）
    private bool ResolveAllInteractionsAndWin()
    {
        var entitiesToDestroy = new HashSet<EmptyEntityBase>();
        bool openShutTriggered = false;
        bool hazardTriggered = false;

        // 按格子去重遍历，每个有实体的格子只判定一次
        var checkedCells = new HashSet<Vector2Int>();
        var allEntitiesSnapshot = new List<EmptyEntityBase>(GridManager.Instance.GetAllEntities());

        foreach (var entity in allEntitiesSnapshot)
        {
            if (entity == null) continue;
            var pos = GridManager.Instance.GetEntityPos(entity);
            if (pos.x < 0 || !checkedCells.Add(pos)) continue;

            var cellEntities = GridManager.Instance.GetEntitiesAtPos(pos);
            if (cellEntities.Count <= 1) continue;

            if (CheckWeakInteraction(cellEntities, entitiesToDestroy)) hazardTriggered = true;
            if (CheckYouDefeatInteraction(cellEntities, entitiesToDestroy)) hazardTriggered = true;
            if (CheckHotMeltInteraction(cellEntities, entitiesToDestroy)) hazardTriggered = true;
            if (CheckOpenShutInteraction(cellEntities, entitiesToDestroy)) openShutTriggered = true;
            if (CheckSinkInteraction(cellEntities, entitiesToDestroy)) hazardTriggered = true;
        }

        bool anyDestroyed = entitiesToDestroy.Count > 0;
        if (anyDestroyed)
        {
            bool textDestroyed = false;
            foreach (var entity in entitiesToDestroy)
            {
                if (entity == null) continue;
                if (IsRuleParticipant(entity)) textDestroyed = true;
                LevelManager.Instance.DestroyEntity(entity);
            }

            if (openShutTriggered) OnOpenShutTriggered?.Invoke();
            if (hazardTriggered) OnEntityHazardDestroyed?.Invoke();

            if (textDestroyed)
            {
                RuleEngine.Instance.RescanRules();
            }
            RuleApplier.Instance?.EvaluateConditionalRules();
        }

        // ===== 在销毁完成后，仅对存活实体判定 EXIT / WIN / LEVEL =====
        bool hasWin = false;
        bool hasExit = false;
        int? levelTransitionId = null;

        checkedCells.Clear();
        var survivingSnapshot = new List<EmptyEntityBase>(GridManager.Instance.GetAllEntities());
        foreach (var entity in survivingSnapshot)
        {
            if (entity == null) continue;
            var pos = GridManager.Instance.GetEntityPos(entity);
            if (pos.x < 0 || !checkedCells.Add(pos)) continue;

            var cellEntities = GridManager.Instance.GetEntitiesAtPos(pos);
            CheckYouWinInteraction(cellEntities, ref hasWin);
            CheckYouExitInteraction(cellEntities, ref hasExit);
            CheckYouLevelInteraction(cellEntities, ref levelTransitionId);
        }

        if (hasExit)
        {
#if UNITY_EDITOR
            if (Application.isPlaying) UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return anyDestroyed;
        }

        if (hasWin)
        {
            LevelManager.Instance.TriggerWin();
            return anyDestroyed;
        }

        if (levelTransitionId.HasValue)
        {
            int targetId = levelTransitionId.Value;
            var targetConfig = DataDict<LevelConfig>.IdToData.TryGetValue(targetId, out var tc) ? tc : default;
            if (targetConfig != null)
            {
                LevelManager.Instance.LoadLevel(targetId);
                Debug.Log($"[MoveSystem] 跳转到关卡{targetId}: {targetConfig.LevelName}");
            }
            else
            {
                var currentLevel = LevelManager.Instance.CurrentLevel;
                if (currentLevel != null)
                {
                    Debug.Log($"[MoveSystem] LEVEL目标关卡{targetId}不存在，重新加载当前关卡");
                    LevelManager.Instance.LoadLevel((int)currentLevel.GetId());
                }
            }
        }

        return anyDestroyed;
    }

    private bool CheckWeakInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool triggered = false;
        foreach (var e in entities)
        {
            if (e == null || e.GetFeature<Feature_Weak>() == null) continue;
            foreach (var other in entities)
            {
                if (other == null || other == e) continue;
                if (!SameFloatLayer(e, other)) continue;
                toDestroy.Add(e);
                triggered = true;
                break;
            }
        }
        return triggered;
    }

    private void CheckYouWinInteraction(List<EmptyEntityBase> entities, ref bool hasWin)
    {
        foreach (var you in entities)
        {
            if (you == null || you.GetFeature<Feature_You>() == null) continue;
            foreach (var win in entities)
            {
                if (win == null || win.GetFeature<Feature_Win>() == null) continue;
                if (!SameFloatLayer(you, win)) continue;
                hasWin = true;
                return;
            }
        }
    }

    private void CheckYouLevelInteraction(List<EmptyEntityBase> entities, ref int? levelTransitionId)
    {
        List<EmptyEntityBase> youEntities = null;
        EmptyEntityBase levelEntity = null;
        foreach (var e in entities)
        {
            if (e == null) continue;
            if (e.GetFeature<Feature_You>() != null)
            {
                if (youEntities == null) youEntities = new List<EmptyEntityBase>();
                youEntities.Add(e);
            }
            if (e.GetFeature<Feature_Level>() != null && levelEntity == null) levelEntity = e;
        }
        if (youEntities == null || levelEntity == null) return;

        // 同一个对象不会自己触发自己的LEVEL
        youEntities.RemoveAll(e => e == levelEntity);
        if (youEntities.Count == 0) return;

        int targetLevelId = Feature_Level.ParseTargetLevelId(levelEntity);
        if (targetLevelId > 0)
        {
            if (!LevelManager.IsLevelUnlocked(targetLevelId))
            {
                Debug.Log($"[MoveSystem] 关卡{targetLevelId}未解锁，前置关卡未完成");
                return;
            }
            levelTransitionId = targetLevelId;
        }
        else
        {
            var currentLevel = LevelManager.Instance.CurrentLevel;
            if (currentLevel != null)
            {
                levelTransitionId = (int)currentLevel.GetId();
            }
        }
    }

    private bool CheckYouDefeatInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool triggered = false;
        foreach (var defeat in entities)
        {
            if (defeat == null || defeat.GetFeature<Feature_Defeat>() == null) continue;
            foreach (var you in entities)
            {
                if (you == null || you.GetFeature<Feature_You>() == null) continue;
                if (!SameFloatLayer(defeat, you)) continue;
                toDestroy.Add(you);
                triggered = true;
            }
        }
        return triggered;
    }

    private void CheckYouExitInteraction(List<EmptyEntityBase> entities, ref bool hasExit)
    {
        bool hasYou = false;
        bool hasExitEntity = false;
        foreach (var e in entities)
        {
            if (e == null) continue;
            if (e.GetFeature<Feature_You>() != null) hasYou = true;
            if (e.GetFeature<Feature_Exit>() != null) hasExitEntity = true;
        }
        if (hasYou && hasExitEntity) hasExit = true;
    }

    private bool CheckHotMeltInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool triggered = false;
        foreach (var hot in entities)
        {
            if (hot == null || hot.GetFeature<Feature_Hot>() == null) continue;
            foreach (var melt in entities)
            {
                if (melt == null || melt.GetFeature<Feature_Melt>() == null) continue;
                if (!SameFloatLayer(hot, melt)) continue;
                toDestroy.Add(melt);
                triggered = true;
            }
        }
        return triggered;
    }

    private bool CheckOpenShutInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool triggered = false;
        foreach (var open in entities)
        {
            if (open == null || open.GetFeature<Feature_Open>() == null) continue;
            foreach (var shut in entities)
            {
                if (shut == null || shut.GetFeature<Feature_Shut>() == null) continue;
                if (!SameFloatLayer(open, shut)) continue;
                toDestroy.Add(open);
                toDestroy.Add(shut);
                triggered = true;
            }
        }
        return triggered;
    }

    /// <summary>
    /// SINK交互判定：仅当存在同FLOAT层的其他实体时，才触发同归于尽！
    /// 修复Bug：FLOAT实体经过非FLOAT的SINK水面时，水面不再被错误销毁
    /// </summary>
    private bool CheckSinkInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool triggered = false;
        foreach (var sink in entities)
        {
            if (sink == null || sink.GetFeature<Feature_Sink>() == null) continue;

            bool hasVictim = false;
            foreach (var other in entities)
            {
                if (other == null || other == sink) continue;
                if (!SameFloatLayer(sink, other)) continue;
                toDestroy.Add(other);
                hasVictim = true;
            }

            if (hasVictim)
            {
                toDestroy.Add(sink);
                triggered = true;
            }
        }
        return triggered;
    }
    #endregion

    #region 辅助工具
    /// <summary>
    /// 判断两个实体是否处于同一FLOAT层（同为FLOAT或同为非FLOAT）
    /// </summary>
    public static bool SameFloatLayer(EmptyEntityBase a, EmptyEntityBase b)
    {
        if (a == null || b == null) return false;
        bool aFloat = a.GetFeature<Feature_Float>() != null;
        bool bFloat = b.GetFeature<Feature_Float>() != null;
        return aFloat == bFloat;
    }

    /// <summary>
    /// 判断实体是否被相邻的CHILL实体冰冻（正交4格内存在同FLOAT层的其他CHILL实体）
    /// </summary>
    public static bool IsFrozenByChill(EmptyEntityBase entity)
    {
        if (entity == null) return false;
        var pos = GridManager.Instance.GetEntityPos(entity);
        if (pos.x < 0) return false;

        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (var d in dirs)
        {
            var neighbor = pos + d;
            if (!GridManager.Instance.IsValidPos(neighbor)) continue;
            foreach (var other in GridManager.Instance.GetEntitiesAtPos(neighbor))
            {
                if (other == null || other == entity) continue;
                if (other.GetFeature<Feature_Chill>() != null && SameFloatLayer(entity, other))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 判断实体是否参与规则构成（标准文字块或拥有WORD特性的实体）
    /// </summary>
    private static bool IsRuleParticipant(EmptyEntityBase entity)
    {
        if (entity == null) return false;
        return entity.GetFeature<TextBlockFeature>() != null || entity.GetFeature<Feature_Word>() != null;
    }

    /// <summary>
    /// 按移动方向由前向后排序实体（防止队列移动时后排被前排阻挡）
    /// </summary>
    private static void SortEntitiesAlongDirection(List<EmptyEntityBase> entities, MoveDirection dir)
    {
        entities.Sort((a, b) =>
        {
            var pa = GridManager.Instance.GetEntityPos(a);
            var pb = GridManager.Instance.GetEntityPos(b);
            return dir switch
            {
                MoveDirection.Right => pb.x.CompareTo(pa.x),
                MoveDirection.Left => pa.x.CompareTo(pb.x),
                MoveDirection.Up => pb.y.CompareTo(pa.y),
                MoveDirection.Down => pa.y.CompareTo(pb.y),
                _ => 0
            };
        });
    }

    private static bool HasActiveFacingCondition()
    {
        if (RuleEngine.Instance == null) return false;
        foreach (var rule in RuleEngine.Instance.GetConditionalRules())
        {
            if (rule.ConditionOp == "FACING") return true;
        }
        return false;
    }
    #endregion
}

#region 推推链数据
/// <summary>
/// 推推链中的单个推动信息
/// </summary>
public struct PushInfo
{
    public EmptyEntityBase Entity;
    public Vector2Int FromPos;
    public Vector2Int ToPos;
}
#endregion
