using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;
using static SceneManager;
using Random = UnityEngine.Random;

/// <summary>
/// 编辑器包装类，方便面板上能够看到
/// </summary>
public class MainManager : ManagerBase<MainManager>
{
    #region 测试内容
    [Button("初始化新的so结构")]
    public void teAAAst()
    {
        var info = new EntityLevelConfig();
        ISaveDataSerialization.CreateOrUpdate(info);
    }
    #endregion
    private Camera mainCamera;
    public Camera MainCamera
    {
        get
        {
            if (mainCamera == null) mainCamera = Camera.main;
            return mainCamera;
        }
        set => mainCamera = value;
    }
    public int TimeUseDebugLevel = 0;
    [Header("游戏配置so")] public MainManagerCore core;

    protected override void Awake()
    {
        base.Awake();
        // 确保ShaderCache在最早时机初始化，解决Shader.Find打包后返回null的问题
        if (GetComponent<ShaderCache>() == null)
            gameObject.AddComponent<ShaderCache>();
        FileLogger.Initialize();
        Debug.Log("游戏尝试开始载入");
        core = MainManagerCore.Instance; //展示单例
    }
    /// <summary>
    /// 处理游戏关闭状况
    /// </summary>
    private void OnApplicationQuit()
    {

        bool isNeedSave = core.Info.isNeedSave_OnApplicationQuit;
        if (!MainManagerCore.LevelLoadEnd) isNeedSave = false;

        if (isNeedSave)
        {
            Debug.Log("游戏关闭了！触发游戏关闭存档");
            SaveManager.Instance.SaveGlobalData();
        }
        else
        {
            Debug.Log("游戏关闭了！不需要存档");
        }

        FileLogger.Shutdown();
    }
}

/// <summary>
/// 总控制器，控制其他控制器的兴衰
/// </summary>
[System.Serializable]
public class MainManagerCore : ManagerBaseCore<MainManagerCore>
{
    /// <summary>
    /// 整个游戏的构造器初始化入口
    /// </summary>
    public override void Initizlizairon()
    {

        //Debug.LogError("MainManager!Initizlizairon游戏开始载入");

        GetInfo(); //游戏基础配置So读取


        SaveManager.Instance.LoadGlobalSave();   //载入所有的控制器-存档数据
        LevelManagerLoadEnd = true;
        ManagerLoadEvent();//所有的控制器加载的事件

        //事件需求
        SceneManager.Instance.AfterSceneEnteredEventHandler += ScenceLoadEnd;//会在关卡加载完成后开始加载数据

        // 进入局外起点
        SceneManager.Instance.Scene_JumpToOther(SceneType.GameScene);
    }
    ~MainManagerCore()
    {
        SceneManager.Instance.AfterSceneEnteredEventHandler -= ScenceLoadEnd;
    }

    #region Url读取产生so，此条用以全局配置

    public Data Info = new();

    public void GetInfo()
    {
        Info = SoManagerTools.GetTrueSoInfo<Data>($"Assets/Settings/Manager/{Info.GetType()}.asset");
    }

    //数据本身
    [System.Serializable]
    public class Data : ISaveDataSerialization
    {
        [FoldoutGroup("全局设置"), LabelText("物体没有预制体时,默认预制体")]
        public bool isNeedSave_OnApplicationQuit = true;


        public override string GetUrl(long id)
        {
            return $"Assets/Settings/Manager/{this.GetType()}.asset";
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

    #region 事件
    public static bool LevelManagerLoadEnd = false;//关卡加载结束
    public static bool LevelLoadEnd = false;//关卡加载结束

    /// <summary>
    /// 控制器加载的事件，所有的控制器载入时使用此
    /// </summary>
    public static Action ManagerLoadEventHandler;
    public virtual void ManagerLoadEvent()
    {
        ManagerLoadEventHandler?.Invoke();
    }


    /// <summary>
    /// 绑定该函数需要在OnDestroy 解绑
    /// 关卡加载完毕的事件，处在在动画播放完成之前
    /// </summary>
    public static Action LevelLoadEndEventHandler;
    public virtual void LevelLoadEndEvent()
    {
        Debug.Log("控制器、关卡加载结束了————————————————");
        LevelLoadEnd = true;
        LevelLoadEndEventHandler?.Invoke();
    }


    #region 事件函数
    private void ScenceLoadEnd(SceneType obj)
    {
        LevelLoadEndEvent();//触发关卡加载结束事件
    }
    #endregion
    #endregion

}