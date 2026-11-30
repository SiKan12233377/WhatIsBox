using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 关卡管理器，负责关卡的加载、实体初始化、关卡状态管理
/// 继承ManagerBase_Save以自动管理关卡完成状态的存档
/// </summary>
public class LevelManager : ManagerBase_Save<LevelManager, LevelManagerSaveData>
{
    #region 关卡状态
    /// <summary>当前关卡配置</summary>
    private LevelConfig currentLevel;
    /// <summary>当前关卡中所有存活的实体</summary>
    private List<EmptyEntityBase> aliveEntities = new List<EmptyEntityBase>();
    /// <summary>关卡是否正在进行中</summary>
    private bool isLevelActive;
    /// <summary>是否正在播放过场动画</summary>
    private bool isTransitioning;
    #endregion

    #region 存档数据
    /// <summary>关卡存档数据实例，由ManagerBase_Save自动管理读写</summary>
    private LevelManagerSaveData saveData = new LevelManagerSaveData();

    public override string SaveKey => "LevelManager";
    public override LevelManagerSaveData Save_Manager() => saveData;
    public override void Load_Manager(LevelManagerSaveData data)
    {
        saveData = data ?? new LevelManagerSaveData();
    }
    #endregion

    #region 调试信息
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("关卡激活")]
    public bool DebugIsLevelActive => isLevelActive;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("当前关卡")]
    public string DebugCurrentLevelName => currentLevel?.LevelName ?? "无";
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("存活实体数")]
    public int DebugAliveEntityCount => aliveEntities.Count;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("已完成关卡数")]
    public int DebugCompletedCount => saveData.CompletedLevelIds.Count;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("过场动画中")]
    public bool DebugIsTransitioning => isTransitioning;
    #endregion

    #region 初始化
    public override void Initizlizairon()
    {
        base.Initizlizairon();
    }
    #endregion

    #region 关卡加载
    /// <summary>
    /// 过场动画时长（秒），单程
    /// </summary>
    [LabelText("过场动画时长(秒)")]
    public float transitionDuration = 0.4f;

    /// <summary>过场动画用的材质</summary>
    private Material transitionMaterial;
    /// <summary>过场动画用的Canvas</summary>
    private GameObject transitionCanvas;

    /// <summary>
    /// 根据关卡配置ID加载关卡（带过场动画）
    /// </summary>
    public void LoadLevel(int levelConfigId)
    {
        var config = DataDict<LevelConfig>.IdToData.TryGetValue(levelConfigId, out var c) ? c : default;
        if (config == null)
        {
            Debug.LogError($"[LevelManager] 关卡配置不存在：{levelConfigId}");
            return;
        }
        LoadLevel(config);
    }

    /// <summary>
    /// 根据关卡配置加载关卡（带过场动画）
    /// 过场流程：黑圆扩大→加载关卡→黑圆缩小消失
    /// </summary>
    public void LoadLevel(LevelConfig config)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionAndLoadLevel(config));
    }

    /// <summary>
    /// 过场动画协程：黑圆扩大→加载关卡→黑圆缩小
    /// </summary>
    private IEnumerator TransitionAndLoadLevel(LevelConfig config)
    {
        isTransitioning = true;
        isLevelActive = false;

        EnsureTransitionOverlay();
        transitionCanvas.SetActive(true);
        transitionMaterial.SetFloat("_Radius", 0f);
        transitionMaterial.SetFloat("_AspectRatio", (float)Screen.width / Screen.height);

        // 阶段1：黑圆扩大，覆盖屏幕
        yield return AnimateRadius(0f, 1.05f, transitionDuration);

        // 阶段2：屏幕已全黑，执行实际加载
        LoadLevelImmediate(config);

        // 等待一帧确保渲染完成
        yield return null;

        // 阶段3：黑圆缩小，揭示新关卡
        yield return AnimateRadius(1.05f, 0f, transitionDuration);

        transitionCanvas.SetActive(false);
        isTransitioning = false;
    }

    /// <summary>
    /// 动画半径从start到end
    /// </summary>
    private IEnumerator AnimateRadius(float start, float end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // SmoothStep实现缓入缓出
            float smoothT = t * t * (3f - 2f * t);
            float radius = Mathf.Lerp(start, end, smoothT);
            transitionMaterial.SetFloat("_Radius", radius);
            yield return null;
        }
        transitionMaterial.SetFloat("_Radius", end);
    }

    /// <summary>
    /// 确保过场动画的Canvas和Material已创建
    /// </summary>
    private void EnsureTransitionOverlay()
    {
        if (transitionCanvas != null) return;

        transitionCanvas = new GameObject("LevelTransitionCanvas");
        var canvas = transitionCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;
        transitionCanvas.AddComponent<UnityEngine.UI.CanvasScaler>();

        var image = transitionCanvas.AddComponent<UnityEngine.UI.Image>();
        transitionMaterial = new Material(ShaderCache.GetCircleWipeShader());
        image.material = transitionMaterial;
        transitionMaterial.SetFloat("_Radius", 0f);

        transitionCanvas.SetActive(false);
    }

    /// <summary>
    /// 实际加载关卡逻辑（无过场动画，由协程调用）
    /// </summary>
    private void LoadLevelImmediate(LevelConfig config)
    {
        ClearLevel();
        currentLevel = config;
        isLevelActive = true;

        int id = (int)config.GetId();
        if (id == HUB_CHAPTER1_ID || id == HUB_CHAPTER2_ID)
        {
            LastHubLevelId = id;
        }

        // 关卡加载时清空撤回历史与步数
        if (UndoManager.Instance != null) UndoManager.Instance.ClearHistory();
        if (MoveSystem.Instance != null) MoveSystem.Instance.SetStepCount(0);

        GridManager.Instance.InitMap(config.MapWidth, config.MapHeight);

        foreach (var cellConfig in config.CellConfigs)
        {
            if (cellConfig == null)
            {
                Debug.LogError("[LevelManager] 格子配置为空");
                continue;
            }
            CreateEntitiesFromCell(cellConfig);
        }

        RuleEngine.Instance.ScanAndApplyAllRules();

        GridManager.Instance.FitCameraToMap(Camera.main);

        EventCenter.GlobalEventManager.Dispatch(MapEventType.LevelStart);
    }

    /// <summary>
    /// 瞬间重置当前关卡，但保留撤回栈（重置前先拍快照，按Z即可撤回本次重置！）
    /// </summary>
    public void RestartCurrentLevelWithUndo()
    {
        if (currentLevel == null || isTransitioning) return;

        var config = currentLevel;
        if (UndoManager.Instance != null)
        {
            UndoManager.Instance.PushSnapshot();
        }

        ClearLevel();
        currentLevel = config;
        isLevelActive = true;

        if (MoveSystem.Instance != null) MoveSystem.Instance.SetStepCount(0);

        GridManager.Instance.InitMap(config.MapWidth, config.MapHeight);

        foreach (var cellConfig in config.CellConfigs)
        {
            if (cellConfig == null) continue;
            CreateEntitiesFromCell(cellConfig);
        }

        RuleEngine.Instance.ScanAndApplyAllRules();
        GridManager.Instance.FitCameraToMap(Camera.main);

        EventCenter.GlobalEventManager.Dispatch(MapEventType.LevelStart);
    }
    #endregion

    #region 实体创建
    /// <summary>
    /// 根据格子配置创建实体
    /// </summary>
    private void CreateEntitiesFromCell(MapCellConfig cellConfig)
    {
        Vector2Int pos = new Vector2Int(cellConfig.PosX, cellConfig.PosY);
        foreach (var entityConfigId in cellConfig.EntityConfigIds)
        {
            var roleConfig = DataDict<EntityRoleConfig>.IdToData.TryGetValue(entityConfigId, out var rc) ? rc : default;
            if (roleConfig == null)
            {
                Debug.LogError($"[LevelManager] 实体配置不存在：{entityConfigId}");
                continue;
            }
            CreateEntity(roleConfig, pos);
        }
    }

    /// <summary>
    /// 创建单个实体并放置到地图上
    /// </summary>
    public EmptyEntityBase CreateEntity(EntityRoleConfig roleConfig, Vector2Int pos)
    {
        var go = new GameObject($"Entity_{roleConfig.CoreName}");
        var entity = go.AddComponent<EmptyEntityBase>();
        entity.OnCreateEntityRole(roleConfig);

        string entityNoun = ResolveEntityNoun(roleConfig);
        entity.SelfTagManger.TagSet("EntityType", entityNoun);
        // Debug.Log($"[LevelManager] 创建实体: {roleConfig.CoreName}, EntityType={entityNoun}, 坐标=({pos.x},{pos.y})");

        TryAddTextBlockFeature(entity, roleConfig);

        GridManager.Instance.PlaceEntity(entity, pos);
        GridManager.Instance.TeleportEntityWorldPos(entity);
        aliveEntities.Add(entity);

        EventCenter.GlobalEventManager.Dispatch(MapEventType.EntityCreated, entity);

        return entity;
    }

    /// <summary>
    /// 从EntityRoleConfig的Category中解析实体的名词类型
    /// 规则匹配依赖此名词，如 "BABA IS YOU" 中的 BABA
    /// 优先取文字名词实体对应的名词值（如Category含"BABA"则取"BABA"），
    /// 否则取第一个非通用标签，最后回退到Category
    /// </summary>
    private string ResolveEntityNoun(EntityRoleConfig roleConfig)
    {
        var allTextNouns = CollectAllTextNounValues();

        foreach (var cat in roleConfig.Category)
        {
            if (allTextNouns.Contains(cat))
                return cat;
        }

        foreach (var cat in roleConfig.Category)
        {
            if (cat != "实体" && cat != "文字" && !cat.Contains("/"))
                return cat;
        }

        return roleConfig.Category.Count > 0 ? roleConfig.Category[0] : "未知";
    }

    /// <summary>
    /// 收集所有文字名词实体的TextValue（即所有可被规则引用的名词）
    /// </summary>
    private HashSet<string> CollectAllTextNounValues()
    {
        var nouns = new HashSet<string>();
        var allConfigs = DataDict<EntityRoleConfig>.DataList;
        foreach (var item in allConfigs)
        {
            var config = item as EntityRoleConfig;
            if (config == null) continue;
            var textInfo = TextBlockParseTools.ParseFromCategory(config);
            if (textInfo != null && textInfo.TextType == TextType.Noun)
                nouns.Add(textInfo.TextValue);
        }
        return nouns;
    }

    /// <summary>
    /// 根据Category自动为文字实体添加TextBlockFeature
    /// Category格式：文字/名词/BABA、文字/连接词/IS、文字/属性/YOU
    /// </summary>
    private void TryAddTextBlockFeature(EmptyEntityBase entity, EntityRoleConfig roleConfig)
    {
        TextBlockInfo textInfo = TextBlockParseTools.ParseFromCategory(roleConfig);
        if (textInfo == null) return;

        var textFeature = entity.RegisterFeature<TextBlockFeature>();
        textFeature.SetTextInfo(textInfo.TextType, textInfo.TextValue);
    }
    #endregion

    #region 实体销毁
    /// <summary>
    /// 销毁指定实体，播放爆散粒子特效和屏幕抖动
    /// 如果实体名词有HAS规则（如BABA HAS ROCK），销毁时在同位置生成补语实体
    /// </summary>
    /// <param name="entity">要销毁的实体</param>
    /// <param name="triggerHas">是否触发HAS规则（变换规则销毁旧实体时不触发HAS）</param>
    /// <param name="playEffect">是否播放粒子爆散与屏幕抖动特效</param>
    public void DestroyEntity(EmptyEntityBase entity, bool triggerHas = true, bool playEffect = true)
    {
        if (entity == null) return;

        if (playEffect && Application.isPlaying)
        {
            // 播放销毁特效：从视觉子对象获取实际世界位置（实体根对象可能停留在原点）
            Vector3 destroyPos = entity.SelfVisual != null ? entity.SelfVisual.transform.position : entity.transform.position;
            Color? effectColor = entity.SelfRoleConfig?.DisplayColor;
            DestroyEffect.Play(destroyPos, effectColor);

            // 屏幕抖动
            ScreenShake.Play();
        }

        // HAS规则：销毁前在同位置生成补语实体
        if (triggerHas)
        {
            RuleApplier.ApplyHasRulesOnDestroy(entity, this);
        }

        EventCenter.GlobalEventManager.Dispatch(MapEventType.EntityDestroyed, entity);

        GridManager.Instance.RemoveEntity(entity);
        aliveEntities.Remove(entity);
        entity.OnDelEntityRole();
    }
    #endregion

    #region 关卡清理
    /// <summary>
    /// 清空当前关卡
    /// </summary>
    public void ClearLevel()
    {
        isLevelActive = false;
        for (int i = aliveEntities.Count - 1; i >= 0; i--)
        {
            var entity = aliveEntities[i];
            if (entity != null)
            {
                entity.OnDelEntityRole();
            }
        }
        aliveEntities.Clear();
        currentLevel = null;
        if (RuleEngine.Instance != null)
            RuleEngine.Instance.ClearAllRules();
    }
    #endregion

    #region 关卡解锁与最佳记录
    /// <summary>最近一次通关所使用的步数</summary>
    public int LastWinSteps { get; private set; }
    /// <summary>最近一次通关是否刷新了个人最佳步数记录</summary>
    public bool LastWinWasNewRecord { get; private set; }
    /// <summary>主选关枢纽ID（第1章）</summary>
    public const int HUB_CHAPTER1_ID = 300001;
    /// <summary>主菜单关卡ID</summary>
    public const int MAIN_MENU_LEVEL_ID = 300011;
    /// <summary>第2章进阶枢纽ID</summary>
    public const int HUB_CHAPTER2_ID = 300020;
    /// <summary>最近访问过的选关枢纽ID，通关后优先返回对应章节枢纽</summary>
    public int LastHubLevelId { get; private set; } = HUB_CHAPTER1_ID;

    /// <summary>
    /// 检查关卡是否已完成
    /// </summary>
    public static bool IsLevelCompleted(int levelId)
    {
        if (Instance == null || Instance.saveData == null) return false;
        return Instance.saveData.CompletedLevelIds.Contains(levelId);
    }

    /// <summary>
    /// 获取已完成关卡总数
    /// </summary>
    public static int GetCompletedLevelCount()
    {
        if (Instance == null || Instance.saveData == null) return 0;
        return Instance.saveData.CompletedLevelIds.Count;
    }

    /// <summary>
    /// 获取指定关卡的历史最佳步数，未通关过返回-1
    /// </summary>
    public static int GetBestSteps(int levelId)
    {
        if (Instance == null || Instance.saveData?.BestRecords == null) return -1;
        foreach (var rec in Instance.saveData.BestRecords)
        {
            if (rec.LevelId == levelId) return rec.BestSteps;
        }
        return -1;
    }

    /// <summary>
    /// 更新指定关卡的最佳步数记录，返回是否刷新了新纪录
    /// </summary>
    public static bool RecordBestSteps(int levelId, int steps)
    {
        if (Instance == null || Instance.saveData == null || steps <= 0) return false;
        if (Instance.saveData.BestRecords == null)
            Instance.saveData.BestRecords = new List<LevelBestRecord>();

        for (int i = 0; i < Instance.saveData.BestRecords.Count; i++)
        {
            if (Instance.saveData.BestRecords[i].LevelId == levelId)
            {
                if (steps < Instance.saveData.BestRecords[i].BestSteps)
                {
                    Instance.saveData.BestRecords[i] = new LevelBestRecord { LevelId = levelId, BestSteps = steps };
                    return true;
                }
                return false;
            }
        }

        Instance.saveData.BestRecords.Add(new LevelBestRecord { LevelId = levelId, BestSteps = steps });
        return true;
    }

    /// <summary>
    /// 检查关卡是否已解锁（前置关卡是否全部完成）
    /// 无前置条件时默认解锁
    /// </summary>
    public static bool IsLevelUnlocked(int levelId)
    {
        var config = DataDict<LevelConfig>.IdToData.TryGetValue(levelId, out var c) ? c : default;
        if (config == null) return false;
        if (config.PrerequisiteLevelIds == null || config.PrerequisiteLevelIds.Count == 0) return true;
        foreach (var prereqId in config.PrerequisiteLevelIds)
        {
            if (!IsLevelCompleted(prereqId)) return false;
        }
        return true;
    }

    /// <summary>
    /// 标记关卡为已完成并持久化存档
    /// </summary>
    public static void MarkLevelCompleted(int levelId)
    {
        if (Instance == null || Instance.saveData == null) return;
        if (!Instance.saveData.CompletedLevelIds.Contains(levelId))
        {
            Instance.saveData.CompletedLevelIds.Add(levelId);
        }
        SaveManager.Instance.SaveGlobalData();
    }
    #endregion

    #region 关卡胜利
    /// <summary>
    /// 触发关卡胜利，记录步数与最佳成绩并派发LevelWin事件
    /// </summary>
    public void TriggerWin()
    {
        if (!isLevelActive) return;
        isLevelActive = false;

        LastWinSteps = MoveSystem.Instance != null ? MoveSystem.Instance.CurrentStepCount : 0;
        LastWinWasNewRecord = false;

        if (currentLevel != null)
        {
            int levelId = (int)currentLevel.GetId();
            LastWinWasNewRecord = RecordBestSteps(levelId, LastWinSteps);
            MarkLevelCompleted(levelId);
        }

        Debug.Log($"[LevelManager] 关卡胜利！步数={LastWinSteps}, 新纪录={LastWinWasNewRecord}");
        EventCenter.GlobalEventManager.Dispatch(MapEventType.LevelWin);
    }
    #endregion

    #region 辅助
    public bool IsLevelActive => isLevelActive && !isTransitioning;
    public bool IsTransitioning => isTransitioning;
    public LevelConfig CurrentLevel => currentLevel;
    public List<EmptyEntityBase> AliveEntities => aliveEntities;

    /// <summary>
    /// 设置关卡激活状态（供UndoManager恢复时使用）
    /// </summary>
    public void SetLevelActive(bool active)
    {
        isLevelActive = active;
        if (active && currentLevel == null && aliveEntities.Count > 0)
        {
            // 撤回后currentLevel被ClearLevel清空了，但关卡仍在进行
            // isLevelActive需要为true以允许继续操作
        }
    }

    /// <summary>
    /// 恢复关卡配置引用（供UndoManager撤回后恢复currentLevel）
    /// ClearLevel会置空currentLevel，撤回后需恢复以确保TriggerWin能正确记录通关
    /// </summary>
    public void RestoreLevelConfig(LevelConfig config)
    {
        currentLevel = config;
    }
    #endregion
}

/// <summary>
/// 单个关卡的历史最佳步数记录
/// </summary>
[System.Serializable]
public struct LevelBestRecord
{
    public int LevelId;
    public int BestSteps;
}

/// <summary>
/// LevelManager的存档数据，记录已完成关卡ID列表与每关最佳步数
/// </summary>
[System.Serializable]
public class LevelManagerSaveData : ISaveDataSerialization
{
    /// <summary>已完成的关卡ID列表</summary>
    public List<int> CompletedLevelIds = new List<int>();
    /// <summary>每个关卡的最少通关步数记录</summary>
    public List<LevelBestRecord> BestRecords = new List<LevelBestRecord>();

    public override string GetUrl(long id) => "";
    public override long GetId() => 0;
    public override string GetTag() => "LevelManager";
}
