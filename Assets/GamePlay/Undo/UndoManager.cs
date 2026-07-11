using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 撤回管理器，支持无限撤回（Z键）
/// 
/// 设计思路：
/// - 每次玩家操作前拍摄完整游戏状态快照，压入历史栈
/// - 撤回时弹出栈顶快照，清空当前场景并按快照重建
/// - 快照只存储纯数据（名词+坐标+标签），不持有GameObject引用，GC友好
/// 
/// 性能优化：
/// - 快照数据结构轻量：每个实体只存 configId + 坐标 + 标签字典
/// - 回滚时复用 LevelManager.CreateEntity / DestroyEntity，走标准流程
/// </summary>
public class UndoManager : ManagerBase<UndoManager>
{
    #region 快照数据结构
    /// <summary>
    /// 单个实体的快照数据
    /// 只存储重建实体所需的纯数据，不持有任何Unity对象引用
    /// </summary>
    public struct EntitySnapshot
    {
        /// <summary>EntityRoleConfig的ID，用于重建时查找配置</summary>
        public int ConfigId;
        /// <summary>实体在网格中的逻辑坐标</summary>
        public Vector2Int Pos;
        /// <summary>实体的标签字典快照（EntityType、TransformFrom、RuleProp_*等）</summary>
        public Dictionary<string, string> Tags;
    }

    /// <summary>
    /// 一帧游戏状态的完整快照
    /// 记录当前所有存活实体的状态，足以完整重建场景
    /// </summary>
    public class GameStateSnapshot
    {
        /// <summary>所有存活实体的快照列表</summary>
        public List<EntitySnapshot> Entities = new List<EntitySnapshot>();
    }
    #endregion

    #region 历史栈
    /// <summary>历史快照栈，栈顶为最近一次操作前的状态</summary>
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
    /// 拍摄当前游戏状态快照并压入历史栈
    /// 应在每次玩家操作执行前调用
    /// </summary>
    public void PushSnapshot()
    {
        var snapshot = CaptureCurrentState();
        historyStack.Push(snapshot);
    }

    /// <summary>
    /// 拍摄当前游戏状态快照
    /// 遍历所有存活实体，记录每个实体的配置ID、坐标和标签
    /// </summary>
    private GameStateSnapshot CaptureCurrentState()
    {
        var snapshot = new GameStateSnapshot();

        foreach (var entity in LevelManager.Instance.AliveEntities)
        {
            if (entity == null || entity.SelfRoleConfig == null) continue;

            var pos = GridManager.Instance.GetEntityPos(entity);
            if (pos.x < 0) continue;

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
    #endregion

    #region 撤回
    /// <summary>
    /// 撤回上一步操作
    /// 弹出栈顶快照，清空当前场景并按快照重建
    /// </summary>
    public void Undo()
    {
        if (historyStack.Count == 0) return;

        var snapshot = historyStack.Pop();
        RestoreFromSnapshot(snapshot);
    }

    /// <summary>
    /// 是否可以撤回
    /// </summary>
    public bool CanUndo => historyStack.Count > 0;

    /// <summary>
    /// 从快照恢复游戏状态
    /// 1. 清空当前场景（保留GridManager地图尺寸配置）
    /// 2. 按快照逐个重建实体
    /// 3. 重新扫描规则
    /// </summary>
    private void RestoreFromSnapshot(GameStateSnapshot snapshot)
    {
        // 清空当前场景前保存当前关卡配置（ClearLevel会置空currentLevel）
        var savedLevel = LevelManager.Instance.CurrentLevel;

        int mapWidth = GridManager.Instance.MapWidth;
        int mapHeight = GridManager.Instance.MapHeight;
        float cellSize = GridManager.Instance.CellWorldSize;

        LevelManager.Instance.ClearLevel();

        // 恢复关卡配置引用，确保后续TriggerWin能正确记录通关
        LevelManager.Instance.RestoreLevelConfig(savedLevel);

        // 重新初始化地图（ClearLevel会清空GridManager）
        GridManager.Instance.InitMap(mapWidth, mapHeight, cellSize);

        // ClearLevel会设isLevelActive=false，撤回后需要恢复为true
        LevelManager.Instance.SetLevelActive(true);

        // 按快照重建所有实体
        foreach (var entitySnap in snapshot.Entities)
        {
            var roleConfig = DataDict<EntityRoleConfig>.IdToData.TryGetValue(entitySnap.ConfigId, out var c) ? c : default;
            if (roleConfig == null) continue;

            var entity = LevelManager.Instance.CreateEntity(roleConfig, entitySnap.Pos);

            // 恢复标签（覆盖CreateEntity中设置的默认标签）
            if (entity != null && entitySnap.Tags != null)
            {
                foreach (var kvp in entitySnap.Tags)
                {
                    entity.SelfTagManger.TagSet(kvp.Key, kvp.Value);
                }
            }
        }

        // 重新扫描规则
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
