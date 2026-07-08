
using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;
/// <summary>
/// 一些不知道放哪里的游戏函数会放在这里
/// </summary>
public class MainManager_InGame : ManagerBase<MainManager_InGame>
{
    [Header("——————————以下是游戏配置")]
    public MainManager_InGameCore core;
    public static MainManager_InGameCore.Data GameSetting => MainManager_InGameCore.Infos;

    protected override void Awake()
    {
        base.Awake();
        MainManagerCore.LevelLoadEndEventHandler += OnSceneEntered;
        Camera.onPostRender += OnCameraPostRender;
    }
    private void OnDestroy()
    {
        MainManagerCore.LevelLoadEndEventHandler -= OnSceneEntered;
        Camera.onPostRender -= OnCameraPostRender;
    }
    private void OnSceneEntered()
    {
    Debug.Log($"关卡加载完成了");
    InitGameManagers();
    TryAutoLoadLevel();
    }

    /// <summary>
    /// 初始化游戏内管理器链
    /// 依赖顺序：GridManager -> RuleEngine -> RuleApplier -> MoveSystem -> LevelManager
    /// </summary>
    private void InitGameManagers()
    {
        var grid = GridManager.Instance;
        var ruleEngine = RuleEngine.Instance;
        var ruleApplier = RuleApplier.Instance;
        var moveSystem = MoveSystem.Instance;
        var levelManager = LevelManager.Instance;
        Debug.Log("[MainManager_InGame] 游戏管理器链初始化完成");
    }

    /// <summary>
    /// 尝试自动加载配置中指定的关卡
    /// </summary>
    private void TryAutoLoadLevel()
    {
        if (GameSetting.AutoLoadLevelId > 0)
        {
            LevelManager.Instance.LoadLevel(GameSetting.AutoLoadLevelId);
        }
        else
        {
            Debug.LogWarning("[MainManager_InGame] 未设置自动加载关卡ID，请在配置SO中设置AutoLoadLevelId");
        }
    }

    private void Update()
    {
        HandlePlayerInput();
    }

    /// <summary>
    /// 相机渲染后绘制网格线
    /// 使用Camera.onPostRender回调，不依赖脚本挂在Camera上
    /// </summary>
    private void OnCameraPostRender(Camera cam)
    {
        if (!GameSetting.ShowGridLines) return;
        try
        {
            GridManager.Instance.DrawGameGrid(GameSetting.GridLineColor, GameSetting.GridBorderColor);
        }
        catch { }
    }

    /// <summary>
    /// 处理玩家键盘输入，转发给MoveSystem
    /// </summary>
    private void HandlePlayerInput()
    {
        if (!LevelManager.Instance.IsLevelActive) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            MoveSystem.Instance.HandlePlayerInput(MoveDirection.Up);
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            MoveSystem.Instance.HandlePlayerInput(MoveDirection.Down);
        }
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            MoveSystem.Instance.HandlePlayerInput(MoveDirection.Left);
        }
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            MoveSystem.Instance.HandlePlayerInput(MoveDirection.Right);
        }
    }
}
[System.Serializable]
public class MainManager_InGameCore : ManagerBaseCore<MainManager_InGameCore>
{

    #region Url读取产生so，此条用以全局配置
    public Data Info = new();
    public static Data Infos { get { return MainManager_InGameCore.Instance.Info; } }
    [Button("运行时全局数据存入", ButtonSizes.Large)]
    public void SaveInfo()
    {
        ISaveDataSerialization.CreateOrUpdate(Info);
        //Info.UpdateInfo();//存储
    }
    //数据本身
    [System.Serializable]
    public class Data : ISaveDataSerialization
    {

        [FoldoutGroup("玩法设置"), LabelText("物体没有预制体时,默认预制体")]
        public GameObject EntityDefaulthParefab;

        [FoldoutGroup("关卡设置"), LabelText("启动时自动加载关卡ID")]
        [Sirenix.OdinInspector.InfoBox("设为0则不自动加载", Sirenix.OdinInspector.InfoMessageType.None)]
        public int AutoLoadLevelId = 0;

        [FoldoutGroup("网格显示"), LabelText("显示网格线")]
        public bool ShowGridLines = true;

        [FoldoutGroup("网格显示"), LabelText("格子线颜色")]
        public Color GridLineColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

        [FoldoutGroup("网格显示"), LabelText("边框颜色")]
        public Color GridBorderColor = new Color(1f, 1f, 1f, 0.6f);
                
        public override string GetUrl(long id)
        {
            return $"Assets/Settings/Manager/{this.GetType().ToString()}.asset";
        }
        public override long GetId()
        {
            return 0;
        }
        public override string GetTag()
        {
            return "Manager";
        }
    }
    #endregion Url读取产生so，此条用以全局配置
    public override void Initizlizairon()
    {
        Info = SoManagerTools.GetTrueSoInfo<Data>(Info.GetUrl(Info.GetId()));
        timeRunStatic(true);
    }
    #region 低速逻辑帧
    [Header("时间流逝速度，越小updata越快")] public float timeOverSpeed = 1f;
    [Header("是否启用时间流动")] public bool timeRun = true;
    Coroutine updateCoroutine;
    /// <summary>
    /// 控制时间是否流动
    /// </summary>
    /// <param name="type"></param>
    public void timeRunStatic(bool type)
    {
        timeRun = type;
        if (updateCoroutine != null)
        {
            MainManager_InGame.Instance.StopCoroutine(updateCoroutine);
        }
        if (type) updateCoroutine = MainManager_InGame.Instance.StartCoroutine(CallUpdateEvetn());//激活更新事件函数
    }
    /// <summary>
    /// 控制时间的协程
    /// </summary>
    /// <returns></returns>
    private IEnumerator CallUpdateEvetn()
    {
        while (timeRun)
        {
            yield return new WaitForSeconds(timeOverSpeed);
            updateEvent();
        }
    }
    /// <summary>
    /// 低速逻辑帧更新，一些不必要高频Update的update
    /// </summary>
    /// <param name="interactThing">交互的时候拿着的东西</param>
    public static event EventHandler LowUpdateEventHandler;
    public virtual void updateEvent()
    {
        LowUpdateEventHandler?.Invoke(this, EventArgs.Empty);
    }
    #endregion
}