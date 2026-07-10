using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 移动系统，负责处理实体移动、推推连锁、碰撞检测、交互判定
/// 
/// 核心流程（TryMoveEntity）：
/// 1. 前置检查 —— IDLE实体不可移动、REVERSE反转方向
/// 2. SWAP优先 —— 目标位置有SWAP实体时，直接交换位置，不走推推链
/// 3. 推推链计算 —— 从目标位置沿方向逐格扫描，遇到STOP阻挡、PUSH加入链、FLOAT穿越STOP
/// 4. 执行推推链 —— 从链末端逆序移动，避免坐标覆盖
/// 5. 发起者移动 —— 将移动发起者自身移到targetPos
/// 6. 规则重扫描 —— 仅当文字块被推动时才触发RescanRules
/// 7. PULL跟随 —— YOU实体移动后，反方向相邻的PULL实体跟随到YOU原位置
/// 8. WEAK销毁 —— WEAK实体与其他实体重叠时销毁
/// 9. 交互判定 —— YOU+WIN、YOU+DEFEAT、HOT+MELT、OPEN+SHUT、SINK（FLOAT免疫）
/// 
/// 设计原则：
/// - 推推链不包含发起者自身，发起者需单独MoveEntityTo
/// - 文字块默认可推（TextBlockFeature），WORD特性使非文字实体也可推
/// - FLOAT实体在推推链中无视STOP，在SINK交互中免疫
/// - IDLE实体被推推链和移动完全忽略
/// </summary>
public class MoveSystem : ManagerBase<MoveSystem>
{
    #region 初始化
    public override void Initizlizairon() { }
    #endregion

    #region 移动入口
    /// <summary>
    /// 尝试移动实体到指定方向
    /// 这是所有移动的统一入口，玩家输入和自动移动（MOVE/SHIFT/FALL等）都经过此方法
    /// 
    /// 执行顺序：
    /// 1. IDLE检查 → 2. REVERSE方向反转 → 3. 坐标合法性 → 4. SWAP交换
    /// 5. 推推链计算 → 6. 执行推推链 → 7. 发起者移动 → 8. 规则重扫描
    /// 9. PULL跟随 → 10. WEAK销毁 → 11. 交互判定
    /// 
    /// 返回true表示移动成功，false表示被阻挡或无效
    /// </summary>
    public bool TryMoveEntity(EmptyEntityBase entity, MoveDirection direction)
    {
        // 空实体或关卡未激活时不处理
        if (entity == null || !LevelManager.Instance.IsLevelActive) return false;

        // IDLE实体完全不参与移动，无法被推动也无法主动移动
        if (entity.GetFeature<Feature_Idle>() != null) return false;

        // REVERSE特性：反转移动方向
        // 例如：玩家按右，REVERSE实体实际向左移动
        if (entity.GetFeature<Feature_Reverse>() != null)
            direction = direction.Opposite();

        // 获取当前格子坐标，x<0表示实体不在网格上
        var currentPos = GridManager.Instance.GetEntityPos(entity);
        if (currentPos.x < 0) return false;

        // 计算目标位置
        var offset = direction.ToOffset();
        var targetPos = currentPos + offset;

        // 越界检查
        if (!GridManager.Instance.IsValidPos(targetPos)) return false;

        // ===== SWAP优先处理 =====
        // 如果目标位置有SWAP实体，直接交换位置，不走推推链逻辑
        // 这意味着SWAP实体不会被推动，而是与移动者互换位置
        var swapEntity = CheckSwapInteraction(targetPos, entity);
        if (swapEntity != null)
        {
            // 记录SWAP实体的当前位置（即移动者的目标位置）
            var swapPos = GridManager.Instance.GetEntityPos(swapEntity);
            // 交换两者的网格坐标
            GridManager.Instance.MoveEntityTo(entity, swapPos);
            GridManager.Instance.MoveEntityTo(swapEntity, currentPos);
            // 同步世界坐标，触发移动动画
            GridManager.Instance.SyncEntityWorldPos(entity);
            GridManager.Instance.SyncEntityWorldPos(swapEntity);

            // 交换后如果有文字块参与，需要重扫描规则
            if (IsTextBlock(entity) || IsTextBlock(swapEntity))
                RuleEngine.Instance.RescanRules();

            // 交换后也需要检查交互（如YOU交换到DEFEAT位置）
            CheckInteractions();
            return true;
        }

        // ===== 推推链计算 =====
        // 从targetPos开始沿direction方向逐格扫描
        // 返回null表示被STOP阻挡，返回空列表表示无阻挡
        var pushChain = CalculatePushChain(targetPos, direction);
        if (pushChain == null) return false;

        // 追踪是否有文字块被移动，用于决定是否需要重扫描规则
        // 发起者自身如果是文字块也算
        bool textBlockMoved = IsTextBlock(entity);

        // 从链末端逆序执行移动，避免前一个实体移动后覆盖后一个的目标位置
        ExecutePushChain(pushChain, offset, ref textBlockMoved);

        // ===== 发起者自身移动 =====
        // 推推链只处理目标位置的障碍物，发起者需要单独移动到targetPos
        GridManager.Instance.MoveEntityTo(entity, targetPos);
        GridManager.Instance.SyncEntityWorldPos(entity);

        // YOU实体移动时播放朝向动画（翻转精灵方向）
        if (entity.GetFeature<Feature_You>() != null && entity.SelfVisual != null)
        {
            entity.SelfVisual.PlayDirectionAnimation(direction);
        }

        // ===== 规则重扫描 =====
        // 只有文字块被推动时才可能改变规则，普通实体移动不影响规则
        if (textBlockMoved)
        {
            RuleEngine.Instance.RescanRules();
        }

        // ===== PULL跟随 =====
        // YOU实体移动后，检查其移动方向的反方向相邻格子
        // 如果有PULL实体，则PULL实体跟随移动到YOU的旧位置
        HandlePullLogic(entity, direction);

        // ===== WEAK销毁 =====
        // WEAK实体与其他实体重叠时立即销毁
        CheckWeakInteraction();

        // ===== 交互判定 =====
        // 检查所有格子上的配对交互：YOU+WIN、YOU+DEFEAT、HOT+MELT、OPEN+SHUT、SINK
        CheckInteractions();

        return true;
    }

    /// <summary>
    /// 处理玩家输入方向，移动所有拥有YOU特性的实体
    /// 由MainManager_InGame的HandlePlayerInput调用
    /// </summary>
    public void HandlePlayerInput(MoveDirection direction)
    {
        if (!LevelManager.Instance.IsLevelActive) return;

        // 移动前拍摄快照，用于撤回
        UndoManager.Instance.PushSnapshot();

        // 获取所有YOU实体，逐一尝试移动
        var youEntities = GridManager.Instance.GetAllEntitiesWithFeature<Feature_You>();
        foreach (var entity in youEntities)
        {
            TryMoveEntity(entity, direction);
        }
    }
    #endregion

    #region 推推链计算
    /// <summary>
    /// 计算推推链：从目标位置开始，沿推动方向逐格检查连续的可推实体
    /// 
    /// 算法流程：
    /// 1. 从startPos开始，获取该位置所有实体
    /// 2. 对每个实体判断：IDLE跳过、PUSH/文字块/WORD加入链、STOP阻挡、FLOAT穿越STOP
    /// 3. 如果遇到STOP（且非PUSH）→ 返回null，移动失败
    /// 4. 如果遇到PUSH实体 → 加入链，继续检查下一格
    /// 5. 如果该格无PUSH也无STOP → 链条结束，返回链
    /// 6. 如果链末端超出地图边界 → 返回null，推动被边界阻挡
    /// 
    /// 返回null = 推动被阻止
    /// 返回空列表 = 目标位置无障碍
    /// 返回非空列表 = 需要推动的实体序列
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
                // IDLE实体不参与推推链，既不阻挡也不被推
                if (entity.GetFeature<Feature_Idle>() != null) continue;

                // 判断实体的推动/阻挡属性
                bool isPush = entity.GetFeature<Feature_Push>() != null;
                bool isStop = entity.GetFeature<Feature_Stop>() != null;
                bool isTextBlock = entity.GetFeature<TextBlockFeature>() != null;
                bool isWord = entity.GetFeature<Feature_Word>() != null;
                bool isFloat = entity.GetFeature<Feature_Float>() != null;

                // 文字块和WORD实体默认可推（即使没有显式PUSH特性）
                if (isTextBlock || isWord) isPush = true;

                // FLOAT实体无视STOP阻挡，可以穿越
                if (isFloat) isStop = false;

                // STOP且非PUSH = 不可推动的阻挡物
                // 注意：PUSH隐含STOP效果（推不动就挡住），所以STOP+PUSH只算PUSH
                if (isStop && !isPush)
                {
                    hasStopEntity = true;
                }
                if (isPush)
                {
                    hasPushEntity = true;
                    // 记录被推实体的原始位置和目标位置
                    chain.Add(new PushInfo
                    {
                        Entity = entity,
                        FromPos = checkPos,
                        ToPos = checkPos + offset
                    });
                }
            }

            // 遇到不可推动的STOP实体，整条推动链失败
            if (hasStopEntity) return null;

            // 当前格没有PUSH实体，链条到此结束（后面是空格或边界）
            if (!hasPushEntity) break;

            // 继续检查下一格
            checkPos += offset;
        }

        // 链条末端超出地图边界，且链中有实体需要推动 → 推动失败
        // （实体无法被推出地图）
        if (!GridManager.Instance.IsValidPos(checkPos) && chain.Count > 0) return null;

        return chain;
    }
    #endregion

    #region 执行移动
    /// <summary>
    /// 执行推推链中所有实体的移动
    /// 
    /// 关键：必须从链末端逆序移动（i从count-1到0）
    /// 原因：如果正序移动，前一个实体会先占据后一个实体的目标位置
    /// 逆序移动确保每个实体移动时，其目标位置已经被腾出
    /// 
    /// 同时追踪是否有文字块被移动，用于后续决定是否重扫描规则
    /// </summary>
    private void ExecutePushChain(List<PushInfo> chain, Vector2Int offset, ref bool textBlockMoved)
    {
        for (int i = chain.Count - 1; i >= 0; i--)
        {
            var info = chain[i];
            // 再次验证目标位置合法（理论上CalculatePushChain已保证，但防御性检查）
            if (GridManager.Instance.IsValidPos(info.ToPos))
            {
                GridManager.Instance.MoveEntityTo(info.Entity, info.ToPos);
                GridManager.Instance.SyncEntityWorldPos(info.Entity);
                // 追踪文字块移动
                if (IsTextBlock(info.Entity)) textBlockMoved = true;
            }
        }
    }

    /// <summary>
    /// 判断实体是否为文字块
    /// 文字块移动可能改变规则，需要触发RescanRules
    /// 只有拥有TextBlockFeature的实体才是文字块
    /// </summary>
    private bool IsTextBlock(EmptyEntityBase entity)
    {
        return entity?.GetFeature<TextBlockFeature>() != null;
    }
    #endregion

    #region 交互判定
    /// <summary>
    /// 检查目标位置是否有SWAP实体
    /// SWAP优先于推推链处理：如果目标位置有SWAP实体，移动者与SWAP实体直接交换位置
    /// 这意味着SWAP实体不会被推动，而是与进入者互换
    /// </summary>
    /// <param name="targetPos">移动者的目标位置</param>
    /// <param name="mover">移动发起者</param>
    /// <returns>需要交换的SWAP实体，无则返回null</returns>
    private EmptyEntityBase CheckSwapInteraction(Vector2Int targetPos, EmptyEntityBase mover)
    {
        var entitiesAtPos = GridManager.Instance.GetEntitiesAtPos(targetPos);
        foreach (var e in entitiesAtPos)
        {
            // 排除自身（理论上自身不在目标位置，但防御性检查）
            if (e == mover) continue;
            if (e.GetFeature<Feature_Swap>() != null) return e;
        }
        return null;
    }

    /// <summary>
    /// 处理PULL逻辑
    /// 
    /// 规则：当YOU实体移动时，其移动方向反方向相邻格子中的PULL实体会跟随移动
    /// 例如：YOU向右移动，则YOU左侧的PULL实体也会向右移动到YOU的旧位置
    /// 
    /// 实现步骤：
    /// 1. 只有YOU实体的移动才会触发PULL
    /// 2. 计算YOU移动方向的反方向偏移
    /// 3. 检查反方向相邻格子中的PULL实体
    /// 4. 将PULL实体移动到YOU的当前位置（即YOU移动前的位置）
    /// </summary>
    private void HandlePullLogic(EmptyEntityBase mover, MoveDirection moveDir)
    {
        // 只有YOU实体才能拉动
        if (mover.GetFeature<Feature_You>() == null) return;

        // moverPos是YOU移动后的新位置，pullFromPos是YOU移动前的位置方向
        var moverPos = GridManager.Instance.GetEntityPos(mover);
        // 反方向：YOU向右移动，则拉动方向是左边
        var pullOffset = moveDir.Opposite().ToOffset();
        var pullFromPos = moverPos + pullOffset;

        if (!GridManager.Instance.IsValidPos(pullFromPos)) return;

        // 将pullFromPos位置的所有PULL实体移动到moverPos（YOU的旧位置）
        var entitiesAtPullPos = GridManager.Instance.GetEntitiesAtPos(pullFromPos);
        foreach (var e in entitiesAtPullPos)
        {
            if (e.GetFeature<Feature_Pull>() != null)
            {
                GridManager.Instance.MoveEntityTo(e, moverPos);
                GridManager.Instance.SyncEntityWorldPos(e);
            }
        }
    }

    /// <summary>
    /// WEAK交互判定
    /// 
    /// 规则：WEAK实体与任何其他实体重叠时立即销毁
    /// 与DEFEAT不同，WEAK是被动的——任何实体进入WEAK实体所在格子都会导致WEAK销毁
    /// 而DEFEAT是主动的——YOU进入DEFEAT格子时YOU被销毁
    /// 
    /// 判定条件：WEAK实体所在格子有其他实体（sameCell.Count > 1）
    /// </summary>
    private void CheckWeakInteraction()
    {
        var toDestroy = new HashSet<EmptyEntityBase>();
        foreach (var entity in GridManager.Instance.GetAllEntities())
        {
            if (entity.GetFeature<Feature_Weak>() == null) continue;
            var pos = GridManager.Instance.GetEntityPos(entity);
            var sameCell = GridManager.Instance.GetEntitiesAtPos(pos);
            // 格子中有其他实体时，WEAK实体销毁
            if (sameCell.Count > 1)
            {
                toDestroy.Add(entity);
            }
        }
        foreach (var entity in toDestroy)
        {
            LevelManager.Instance.DestroyEntity(entity);
        }
    }

    /// <summary>
    /// 全局交互判定入口
    /// 
    /// 遍历所有格子，检查以下配对交互：
    /// - YOU + WIN → 触发胜利
    /// - YOU + DEFEAT → YOU被销毁
    /// - YOU + LEVEL → YOU实体碰触LEVEL实体时，跳转到以LEVEL实体配置ID为关卡ID的关卡
    /// - HOT + MELT → MELT被销毁
    /// - OPEN + SHUT → 两者都被销毁
    /// - SINK + 任何 → 两者都被销毁（FLOAT免疫）
    /// 
    /// 所有销毁操作统一收集到entitiesToDestroy中，判定完成后批量执行
    /// 避免在遍历过程中修改集合导致异常
    /// </summary>
    private void CheckInteractions()
    {
        var entitiesToDestroy = new HashSet<EmptyEntityBase>();
        bool hasWin = false;
        bool hasExit = false;
        int? levelTransitionId = null;

        foreach (var entity in GridManager.Instance.GetAllEntities())
        {
            var pos = GridManager.Instance.GetEntityPos(entity);
            var sameCellEntities = GridManager.Instance.GetEntitiesAtPos(pos);

            CheckYouWinInteraction(sameCellEntities, ref hasWin);
            CheckYouDefeatInteraction(sameCellEntities, entitiesToDestroy);
            CheckYouLevelInteraction(sameCellEntities, ref levelTransitionId);
            CheckYouExitInteraction(sameCellEntities, ref hasExit);
            CheckHotMeltInteraction(sameCellEntities, entitiesToDestroy);
            CheckOpenShutInteraction(sameCellEntities, entitiesToDestroy);
            CheckSinkInteraction(sameCellEntities, entitiesToDestroy);
        }

        // 批量销毁，避免遍历时修改集合
        foreach (var entity in entitiesToDestroy)
        {
            LevelManager.Instance.DestroyEntity(entity);
        }

        if (hasWin)
        {
            LevelManager.Instance.TriggerWin();
        }

        // EXIT退出优先级最高
        if (hasExit)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }

        // LEVEL传送优先级低于WIN，但高于普通交互
        if (!hasWin && levelTransitionId.HasValue)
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
    }

    /// <summary>
    /// YOU + WIN 交互判定
    /// 
    /// 规则：当YOU实体与WIN实体在同一格子时，触发胜利
    /// 注意：胜利不是立即触发的，而是收集所有判定后统一触发
    /// 因为可能同时有DEFEAT导致YOU被销毁，此时不应胜利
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
    /// YOU + LEVEL 交互判定
    /// 
    /// 规则：当YOU实体与LEVEL实体在同一格子时，跳转到LEVEL实体标签Level_xxx中xxx指定的关卡
    /// 例如：DOOR IS LEVEL，DOOR有标签"Level_500002" → YOU碰到DOOR时加载关卡500002
    /// 
    /// 设计要点：
    /// - 从LEVEL实体的标签Level_xxx或Category Level_xxx中解析目标关卡ID
    /// - 如果目标关卡配置不存在，重新加载当前关卡（回到起点）
    /// - 优先级低于WIN：如果同时触发了WIN，则不执行LEVEL跳转
    /// </summary>
    private void CheckYouLevelInteraction(List<EmptyEntityBase> entities, ref int? levelTransitionId)
    {
        List<EmptyEntityBase> youEntities = null;
        EmptyEntityBase levelEntity = null;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_You>() != null)
            {
                if (youEntities == null) youEntities = new List<EmptyEntityBase>();
                youEntities.Add(e);
            }
            if (e.GetFeature<Feature_Level>() != null && levelEntity == null) levelEntity = e;
        }
        if (youEntities == null || levelEntity == null) return;

        // 同一个对象不会自己触发自己的LEVEL（如BABA IS YOU AND LEVEL时，BABA不会触发自身的LEVEL）
        youEntities.RemoveAll(e => e == levelEntity);
        if (youEntities.Count == 0) return;

        int targetLevelId = Feature_Level.ParseTargetLevelId(levelEntity);
        if (targetLevelId > 0)
        {
            // 检查目标关卡是否已解锁（前置条件是否满足）
            if (!LevelManager.IsLevelUnlocked(targetLevelId))
            {
                Debug.Log($"[MoveSystem] 关卡{targetLevelId}未解锁，前置关卡未完成");
                return;
            }
            levelTransitionId = targetLevelId;
            string youNames = string.Join(",", youEntities.ConvertAll(e => RuleApplier.GetEntityNoun(e)));
            Debug.Log($"[MoveSystem] {youNames}(YOU) 碰触 {RuleApplier.GetEntityNoun(levelEntity)}(LEVEL) → 加载关卡{targetLevelId}");
        }
        else
        {
            // 没有有效的Level_xxx标签，重新加载当前关卡
            var currentLevel = LevelManager.Instance.CurrentLevel;
            if (currentLevel != null)
            {
                levelTransitionId = (int)currentLevel.GetId();
                string youNames = string.Join(",", youEntities.ConvertAll(e => RuleApplier.GetEntityNoun(e)));
                Debug.Log($"[MoveSystem] {youNames}(YOU) 碰触 {RuleApplier.GetEntityNoun(levelEntity)}(LEVEL) → 无目标关卡，重新加载当前关卡");
            }
        }
    }

    /// <summary>
    /// YOU + DEFEAT 交互判定
    /// 
    /// 规则：YOU实体与DEFEAT实体重叠时，YOU实体被销毁
    /// 例如：BABA IS YOU + SKULL IS DEFEAT → BABA碰到SKULL时BABA销毁
    /// </summary>
    private void CheckYouDefeatInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool hasDefeat = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Defeat>() != null) hasDefeat = true;
        }
        if (!hasDefeat) return;
        // 格子中有DEFEAT实体时，所有YOU实体被销毁
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_You>() != null) toDestroy.Add(e);
        }
    }

    /// <summary>
    /// YOU + EXIT 交互判定
    /// YOU实体碰触EXIT实体时关闭游戏
    /// </summary>
    private void CheckYouExitInteraction(List<EmptyEntityBase> entities, ref bool hasExit)
    {
        bool hasYou = false;
        bool hasExitEntity = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_You>() != null) hasYou = true;
            if (e.GetFeature<Feature_Exit>() != null) hasExitEntity = true;
        }
        if (hasYou && hasExitEntity) hasExit = true;
    }

    /// <summary>
    /// HOT + MELT 交互判定
    /// 
    /// 规则：HOT实体与MELT实体重叠时，MELT实体被销毁（HOT实体保留）
    /// 例如：LAVA IS HOT + BABA IS MELT → BABA碰到LAVA时BABA销毁，LAVA保留
    /// 这与DEFEAT不同：DEFEAT销毁YOU，HOT销毁MELT
    /// </summary>
    private void CheckHotMeltInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        bool hasHot = false;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Hot>() != null) hasHot = true;
        }
        if (!hasHot) return;
        // 格子中有HOT实体时，所有MELT实体被销毁
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Melt>() != null) toDestroy.Add(e);
        }
    }

    /// <summary>
    /// OPEN + SHUT 交互判定
    /// 
    /// 规则：OPEN实体与SHUT实体重叠时，两者都被销毁
    /// 例如：KEY IS OPEN + DOOR IS SHUT → KEY碰到DOOR时两者都销毁
    /// 这是一种互销关系，类似于钥匙开门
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
        // 必须同时存在OPEN和SHUT才触发互销
        if (!hasOpen || !hasShut) return;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Open>() != null || e.GetFeature<Feature_Shut>() != null)
                toDestroy.Add(e);
        }
    }

    /// <summary>
    /// SINK 交互判定
    /// 
    /// 规则：SINK实体与任何其他实体重叠时，两者都被销毁
    /// 例如：WATER IS SINK → 任何实体落入水中时，实体和水都被销毁
    /// 
    /// 特殊：FLOAT实体免疫SINK，不会被销毁
    /// 例如：BABA IS FLOAT + WATER IS SINK → BABA可以穿越水面而不被销毁
    /// 
    /// 判定条件：格子中有SINK实体且格子中有其他实体（Count > 1）
    /// </summary>
    private void CheckSinkInteraction(List<EmptyEntityBase> entities, HashSet<EmptyEntityBase> toDestroy)
    {
        // 找到格子中的SINK实体
        EmptyEntityBase sinkEntity = null;
        foreach (var e in entities)
        {
            if (e.GetFeature<Feature_Sink>() != null) { sinkEntity = e; break; }
        }
        // 没有SINK实体或只有SINK实体自身，不触发
        if (sinkEntity == null) return;
        if (entities.Count <= 1) return;

        // SINK实体自身总是被销毁
        toDestroy.Add(sinkEntity);
        // 其他实体被销毁，但FLOAT实体免疫
        foreach (var e in entities)
        {
            if (e != sinkEntity && e.GetFeature<Feature_Float>() == null)
                toDestroy.Add(e);
        }
    }
    #endregion
}

#region 推推链数据
/// <summary>
/// 推推链中的单个推动信息
/// 记录被推实体的引用、原始坐标和目标坐标
/// </summary>
public struct PushInfo
{
    /// <summary>被推的实体</summary>
    public EmptyEntityBase Entity;
    /// <summary>原始坐标（推动前）</summary>
    public Vector2Int FromPos;
    /// <summary>目标坐标（推动后）</summary>
    public Vector2Int ToPos;
}
#endregion
