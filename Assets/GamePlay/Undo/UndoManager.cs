using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 撤回管理器，支持无限撤回（Z键），甚至可以撤回按R键触发的关卡重置！
/// 
/// 设计思路：
/// - 每次有效操作前拍摄完整游戏状态快照（实体配置ID + 坐标 + 标签含朝向 + 步数），压入历史栈
/// - 无效操作（如撞墙且无自动移动发生）不会污染撤回栈
/// - 撤回时弹出栈顶快照，清空当前场景并按快照完整重建，恢复实体朝向、步数与规则状态
/// </summary>
public class UndoManager : ManagerBase<UndoManager>
{
    #region 事件
    /// <summary>执行撤回成功时触发（供音效/UI监听）</summary>
    public static event Action OnUndoExecuted;
    #endregion

    #region 快照数据结构
    /// <summary>
    /// 单个实体的快照数据
    /// </summary>
    public struct EntitySnapshot
    {
        /// <summary>EntityRoleConfig的ID，用于重建时查找配置</summary>
        public int ConfigId;
        /// <summary>实体在网格中的逻辑坐标</summary>
        public Vector2Int Pos;
        /// <summary>实体的标签字典快照（EntityType、Facing、TransformFrom、RuleProp_*等）</summary>
        public Dictionary<string, string> Tags;
    }

    /// <summary>
    /// 一帧游戏状态的完整快照
    /// </summary>
    public class GameStateSnapshot
    {
        /// <summary>所有存活实体的快照列表</summary>
        public List<EntitySnapshot> Entities = new List<EntitySnapshot>();
        /// <summary>拍摄快照时的当前步数</summary>
        public int StepCount;
    }
    #endregion

    #region 历史栈
    private Stack<GameStateSnapshot> historyStack = new Stack<GameStateSnapshot>();
    #endregion

    #region 调试信息
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("可撤回")]
    public bool DebugCanUndo => historyStack.Count > 0;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("历史栈深度")]
    public int DebugHistoryCount => historyStack.Count;
    #endregion

    #region 初始化
    public override void Initizlizairon() { }
    #endregion

    #region 快照拍摄
    /// <summary>
    /// 拍摄当前游戏状态快照（不压栈，供MoveSystem在确认状态变化后再决定是否压栈）
    /// </summary>
    public GameStateSnapshot CaptureSnapshot()
    {
        var snapshot = new GameStateSnapshot
        {
            StepCount = MoveSystem.Instance != null ? MoveSystem.Instance.CurrentStepCount : 0
        };

        foreach (var entity in LevelManager.Instance.AliveEntities)
        {
            if (entity == null || entity.SelfRoleConfig == null) continue;

            var pos = GridManager.Instance.GetEntityPos(entity);
            if (pos.x < 0) continue;

            // 确保朝向已同步写入Tag
            entity.SelfTagManger.TagSet("Facing", entity.FacingDirection.ToString());

            var entitySnap = new EntitySnapshot
            {
                ConfigId = entity.SelfRoleConfig.ID,
                Pos = pos,
                Tags = new Dictionary<string, string>(entity.SelfTagManger.GetTagDictionary())
            };

            snapshot.Entities.Add(entitySnap);
        }

        return snapshot;
    }

    /// <summary>
    /// 拍摄当前游戏状态快照并压入历史栈
    /// </summary>
    public void PushSnapshot()
    {
        historyStack.Push(CaptureSnapshot());
    }

    /// <summary>
    /// 将预先拍摄好的快照压入历史栈
    /// </summary>
    public void PushSnapshot(GameStateSnapshot snapshot)
    {
        if (snapshot == null) return;
        historyStack.Push(snapshot);
    }
    #endregion

    #region 撤回
    /// <summary>
    /// 撤回上一步操作
    /// </summary>
    public bool Undo()
    {
        if (historyStack.Count == 0) return false;

        var snapshot = historyStack.Pop();
        RestoreFromSnapshot(snapshot);
        OnUndoExecuted?.Invoke();
        return true;
    }

    /// <summary>是否可以撤回</summary>
    public bool CanUndo => historyStack.Count > 0;

    /// <summary>当前历史栈深度</summary>
    public int HistoryCount => historyStack.Count;

    /// <summary>
    /// 从快照恢复游戏状态
    /// </summary>
    private void RestoreFromSnapshot(GameStateSnapshot snapshot)
    {
        var savedLevel = LevelManager.Instance.CurrentLevel;

        int mapWidth = GridManager.Instance.MapWidth;
        int mapHeight = GridManager.Instance.MapHeight;
        float cellSize = GridManager.Instance.CellWorldSize;

        LevelManager.Instance.ClearLevel();
        LevelManager.Instance.RestoreLevelConfig(savedLevel);
        GridManager.Instance.InitMap(mapWidth, mapHeight, cellSize);
        LevelManager.Instance.SetLevelActive(true);

        if (MoveSystem.Instance != null)
        {
            MoveSystem.Instance.SetStepCount(snapshot.StepCount);
        }

        foreach (var entitySnap in snapshot.Entities)
        {
            var roleConfig = DataDict<EntityRoleConfig>.IdToData.TryGetValue(entitySnap.ConfigId, out var c) ? c : default;
            if (roleConfig == null) continue;

            var entity = LevelManager.Instance.CreateEntity(roleConfig, entitySnap.Pos);

            if (entity != null && entitySnap.Tags != null)
            {
                foreach (var kvp in entitySnap.Tags)
                {
                    // RuleProp_*由后续ScanAndApplyAllRules重新计算，不直接继承脏标记
                    if (kvp.Key.StartsWith("RuleProp_")) continue;
                    entity.SelfTagManger.TagSet(kvp.Key, kvp.Value);
                }
                entity.SyncFacingFromTag();
                entity.SelfVisual?.PlayDirectionAnimation(entity.FacingDirection);
            }
        }

        RuleEngine.Instance.ScanAndApplyAllRules();
    }
    #endregion

    #region 清理
    /// <summary>
    /// 清空历史栈（关卡切换时调用）
    /// </summary>
    public void ClearHistory()
    {
        historyStack.Clear();
    }
    #endregion
}
