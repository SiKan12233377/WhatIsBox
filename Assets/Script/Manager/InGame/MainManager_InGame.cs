
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        TryAutoLoadLevel();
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

    #region 全屏遮罩UI（关卡开始/通关共用）
    /// <summary>当前全屏遮罩UI的Canvas</summary>
    private GameObject overlayCanvasGo;

    /// <summary>
    /// 创建全屏遮罩UI：半透明黑色背景 + 居中主文字 + 可选副文字
    /// </summary>
    /// <param name="mainText">主文字内容</param>
    /// <param name="mainFontSize">主文字字号</param>
    /// <param name="subText">副文字内容，为null则不显示</param>
    /// <param name="subFontSize">副文字字号</param>
    /// <returns>创建的Canvas GameObject</returns>
    private GameObject CreateOverlayUI(string mainText, int mainFontSize, string subText = null, int subFontSize = 28)
    {
        var canvasGo = new GameObject("OverlayCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10001;
        canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();

        // 半透明黑色背景
        var bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasGo.transform, false);
        var bgImage = bgObj.AddComponent<UnityEngine.UI.Image>();
        bgImage.color = new Color(0, 0, 0, 0.6f);
        var bgRect = bgImage.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // 主文字
        var textObj = new GameObject("MainText");
        textObj.transform.SetParent(canvasGo.transform, false);
        var textComp = textObj.AddComponent<UnityEngine.UI.Text>();
        textComp.text = mainText;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = mainFontSize;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        var textRect = textComp.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(600, 120);
        textRect.anchoredPosition = subText != null ? new Vector2(0, 30) : Vector2.zero;

        // 副文字
        if (subText != null)
        {
            var subObj = new GameObject("SubText");
            subObj.transform.SetParent(canvasGo.transform, false);
            var subComp = subObj.AddComponent<UnityEngine.UI.Text>();
            subComp.text = subText;
            subComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            subComp.fontSize = subFontSize;
            subComp.color = new Color(0.8f, 0.8f, 0.8f, 1f);
            subComp.alignment = TextAnchor.MiddleCenter;
            var subRect = subComp.GetComponent<RectTransform>();
            subRect.anchorMin = new Vector2(0.5f, 0.5f);
            subRect.anchorMax = new Vector2(0.5f, 0.5f);
            subRect.sizeDelta = new Vector2(400, 60);
            subRect.anchoredPosition = new Vector2(0, -50);
        }

        return canvasGo;
    }
    #endregion

    #region 关卡开始UI
    /// <summary>关卡名称文字淡出时长（秒）</summary>
    private const float LEVEL_TEXT_FADE_DURATION = 0.5f;

    /// <summary>
    /// 关卡开始回调：显示关卡名称，1.5秒后开始淡出，0.5秒淡出完毕后销毁
    /// </summary>
    private void OnLevelStart()
    {
        if (overlayCanvasGo != null) Destroy(overlayCanvasGo);

        string name = LevelManager.Instance.CurrentLevel?.LevelName ?? "未知关卡";
        overlayCanvasGo = CreateOverlayUI(name, 48);
        StartCoroutine(FadeOutAndDestroy(overlayCanvasGo, 1.5f, LEVEL_TEXT_FADE_DURATION));
    }

    /// <summary>
    /// 延迟后淡出销毁GameObject（包括子对象的所有Text和Image组件）
    /// </summary>
    private IEnumerator FadeOutAndDestroy(GameObject go, float delay, float fadeDuration)
    {
        yield return new WaitForSeconds(delay);

        if (go == null) yield break;

        // 收集所有可淡化的组件
        var texts = go.GetComponentsInChildren<UnityEngine.UI.Text>();
        var images = go.GetComponentsInChildren<UnityEngine.UI.Image>();

        // 记录原始颜色
        var textColors = new Color[texts.Length];
        for (int i = 0; i < texts.Length; i++) textColors[i] = texts[i].color;
        var imageColors = new Color[images.Length];
        for (int i = 0; i < images.Length; i++) imageColors[i] = images[i].color;

        // 淡出动画
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                    texts[i].color = new Color(textColors[i].r, textColors[i].g, textColors[i].b, textColors[i].a * alpha);
            }
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null)
                    images[i].color = new Color(imageColors[i].r, imageColors[i].g, imageColors[i].b, imageColors[i].a * alpha);
            }
            yield return null;
        }

        if (go != null) Destroy(go);
    }
    #endregion

    #region 通关UI
    /// <summary>
    /// 关卡胜利回调：弹出通关UI，3秒后跳转到300001关卡
    /// </summary>
    private void OnLevelWin()
    {
        if (overlayCanvasGo != null) Destroy(overlayCanvasGo);

        overlayCanvasGo = CreateOverlayUI("通关！", 60);
        StartCoroutine(WinFlowCoroutine());
    }

    /// <summary>
    /// 胜利流程：0.5s后过场动画开始
    /// 通关UI由过场动画的黑圆自然遮盖，无需手动销毁
    /// 新关卡的LevelStart事件会创建新的overlay并淡出
    /// </summary>
    private IEnumerator WinFlowCoroutine()
    {
        yield return new WaitForSeconds(0.5f);
        LevelManager.Instance.LoadLevel(300001);
    }

    /// <summary>
    /// 延迟加载关卡
    /// </summary>
    private IEnumerator DelayedLoadLevel(int levelId, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (overlayCanvasGo != null)
        {
            Destroy(overlayCanvasGo);
            overlayCanvasGo = null;
        }
        LevelManager.Instance.LoadLevel(levelId);
    }
    #endregion
}
[System.Serializable]
public class MainManager_InGameCore : ManagerBaseCore<MainManager_InGameCore>
{

    #region Url读取产生so，此条用以全局配置
    public Data Info = new();
    public static Data Infos { get { return MainManager_InGameCore.Instance.Info; } }
    //数据本身
    [System.Serializable]
    public class Data : ISaveDataSerialization
    {

        [FoldoutGroup("玩法设置"), LabelText("物体没有预制体时,默认预制体")]
        public GameObject EntityDefaulthParefab;

        [FoldoutGroup("关卡设置"), LabelText("启动时自动加载关卡")]
        [ValueDropdown("GetLevelOptions")]
        [Sirenix.OdinInspector.InfoBox("设为0则不自动加载", Sirenix.OdinInspector.InfoMessageType.None)]
        public int AutoLoadLevelId = 0;

        private static IEnumerable<ValueDropdownItem<int>> GetLevelOptions()
        {
            yield return new ValueDropdownItem<int> { Text = "不自动加载", Value = 0 };
            if (DataDict<LevelConfig>.DataList == null) yield break;
            var sorted = DataDict<LevelConfig>.DataList
                .OrderBy(l => l.LevelName, System.StringComparer.OrdinalIgnoreCase);
            foreach (var level in sorted)
            {
                yield return new ValueDropdownItem<int>
                {
                    Text = $"{level.LevelName} (ID:{level.ID})",
                    Value = level.ID
                };
            }
        }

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