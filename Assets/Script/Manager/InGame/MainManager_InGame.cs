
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
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelWin, OnLevelWin);
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelStart, OnLevelStart);
        CreateHintUI();
    }
    private void OnDestroy()
    {
        MainManagerCore.LevelLoadEndEventHandler -= OnSceneEntered;
        Camera.onPostRender -= OnCameraPostRender;
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelWin, OnLevelWin);
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelStart, OnLevelStart);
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
        var undoManager = UndoManager.Instance;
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
    /// R键按下的时间戳，用于长按检测
    /// </summary>
    private float rKeyPressTime = -1f;
    /// <summary>R键长按触发阈值（秒）</summary>
    private const float R_KEY_LONG_PRESS_THRESHOLD = 1f;

    /// <summary>
    /// 处理玩家键盘输入，转发给MoveSystem
    /// 
    /// 按键绑定：
    /// - WASD / 方向键：移动
    /// - Z：撤回
    /// - R长按1秒：重置关卡
    /// </summary>
    private void HandlePlayerInput()
    {
        if (!LevelManager.Instance.IsLevelActive) return;

        // Z键撤回
        if (Input.GetKeyDown(KeyCode.Z))
        {
            UndoManager.Instance.Undo();
            return;
        }

        // R键长按重置关卡
        if (Input.GetKey(KeyCode.R))
        {
            if (rKeyPressTime < 0f)
            {
                rKeyPressTime = Time.time;
            }
            else if (Time.time - rKeyPressTime >= R_KEY_LONG_PRESS_THRESHOLD)
            {
                // 长按超过1秒，重置关卡
                rKeyPressTime = -1f;
                LevelManager.Instance.LoadLevel(300001);
                return;
            }
        }
        if (Input.GetKeyUp(KeyCode.R))
        {
            rKeyPressTime = -1f;
        }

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

    #region 操作提示UI
    /// <summary>操作提示UI的Canvas</summary>
    private GameObject hintCanvasGo;

    /// <summary>
    /// 创建左下角常驻操作提示UI
    /// </summary>
    private void CreateHintUI()
    {
        hintCanvasGo = new GameObject("HintCanvas");
        var canvas = hintCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hintCanvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();

        var textObj = new GameObject("HintText");
        textObj.transform.SetParent(hintCanvasGo.transform, false);
        var textComp = textObj.AddComponent<UnityEngine.UI.Text>();
        textComp.text = "WASD/方向键 移动\nZ 撤回\nR 长按重置";
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = 18;
        textComp.color = new Color(1f, 1f, 1f, 0.5f);
        textComp.alignment = TextAnchor.LowerLeft;
        var textRect = textComp.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0, 0);
        textRect.anchorMax = new Vector2(0, 0);
        textRect.pivot = new Vector2(0, 0);
        textRect.sizeDelta = new Vector2(200, 70);
        textRect.anchoredPosition = new Vector2(10, 10);
    }
    #endregion

    #region 关卡开始UI
    /// <summary>关卡名称UI的Canvas</summary>
    private GameObject levelNameCanvasGo;

    /// <summary>
    /// 关卡开始回调：显示关卡名称，2秒后消失
    /// </summary>
    private void OnLevelStart()
    {
        ShowLevelNameUI();
    }

    /// <summary>
    /// 创建并显示关卡名称UI，2秒后自动销毁
    /// </summary>
    private void ShowLevelNameUI()
    {
        if (levelNameCanvasGo != null)
        {
            Destroy(levelNameCanvasGo);
        }

        string name = LevelManager.Instance.CurrentLevel?.LevelName ?? "未知关卡";

        levelNameCanvasGo = new GameObject("LevelNameCanvas");
        var canvas = levelNameCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        levelNameCanvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();

        var textObj = new GameObject("LevelNameText");
        textObj.transform.SetParent(levelNameCanvasGo.transform, false);
        var textComp = textObj.AddComponent<UnityEngine.UI.Text>();
        textComp.text = name;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = 48;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        var textRect = textComp.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(600, 80);
        textRect.anchoredPosition = new Vector2(0, 80);

        StartCoroutine(DestroyAfterSeconds(levelNameCanvasGo, 2f));
    }

    /// <summary>
    /// 延迟销毁GameObject
    /// </summary>
    private System.Collections.IEnumerator DestroyAfterSeconds(GameObject go, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (go != null) Destroy(go);
    }
    #endregion

    #region 通关UI
    /// <summary>通关UI的Canvas</summary>
    private GameObject winCanvasGo;

    /// <summary>
    /// 关卡胜利回调：弹出通关UI，3秒后跳转到300001关卡
    /// </summary>
    private void OnLevelWin()
    {
        ShowWinUI();
        StartCoroutine(DelayedLoadLevel(300001, 3f));
    }

    /// <summary>
    /// 创建并显示通关UI
    /// </summary>
    private void ShowWinUI()
    {
        if (winCanvasGo != null) return;

        winCanvasGo = new GameObject("WinCanvas");
        var canvas = winCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        winCanvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        winCanvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // 半透明黑色背景
        var bgObj = new GameObject("Background");
        bgObj.transform.SetParent(winCanvasGo.transform, false);
        var bgImage = bgObj.AddComponent<UnityEngine.UI.Image>();
        bgImage.color = new Color(0, 0, 0, 0.6f);
        var bgRect = bgImage.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // 通关文字
        var textObj = new GameObject("WinText");
        textObj.transform.SetParent(winCanvasGo.transform, false);
        var textComp = textObj.AddComponent<UnityEngine.UI.Text>();
        textComp.text = "通关！";
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = 60;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        var textRect = textComp.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(400, 120);
        textRect.anchoredPosition = Vector2.zero;

        // 倒计时文字
        var countdownObj = new GameObject("CountdownText");
        countdownObj.transform.SetParent(winCanvasGo.transform, false);
        var countdownComp = countdownObj.AddComponent<UnityEngine.UI.Text>();
        countdownComp.text = "3秒后返回主关卡...";
        countdownComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        countdownComp.fontSize = 28;
        countdownComp.color = new Color(0.8f, 0.8f, 0.8f, 1f);
        countdownComp.alignment = TextAnchor.MiddleCenter;
        var countdownRect = countdownComp.GetComponent<RectTransform>();
        countdownRect.anchorMin = new Vector2(0.5f, 0.5f);
        countdownRect.anchorMax = new Vector2(0.5f, 0.5f);
        countdownRect.sizeDelta = new Vector2(400, 60);
        countdownRect.anchoredPosition = new Vector2(0, -80);
    }

    /// <summary>
    /// 延迟加载关卡
    /// </summary>
    private IEnumerator DelayedLoadLevel(int levelId, float delay)
    {
        yield return new WaitForSeconds(delay);
        HideWinUI();
        LevelManager.Instance.LoadLevel(levelId);
    }

    /// <summary>
    /// 隐藏并销毁通关UI
    /// </summary>
    private void HideWinUI()
    {
        if (winCanvasGo != null)
        {
            Destroy(winCanvasGo);
            winCanvasGo = null;
        }
    }
    #endregion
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