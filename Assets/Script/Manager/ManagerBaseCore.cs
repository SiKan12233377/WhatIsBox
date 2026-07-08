using System;
using System.Collections.Generic;
using UnityEngine;
#region 基础
/// <summary>
/// 控制器,代码核心部分逻辑。
/// 懒加载。但是不能在构造函数中写逻辑，以防循环
/// 
/// 一开始为了走纯粹的数据驱动，所以这里使用了非MONO
/// </summary>
/// <typeparam name="T"></typeparam>
public abstract class ManagerBaseCore<T>
    where T : ManagerBaseCore<T>, new()
{
    private static T instanceScript;
    public static T Instance
    {
        get
        {
            return instanceScript ?? Create();//懒加载
        }
    }
    private static T Create()
    {
        instanceScript = new T();
        instanceScript.Initizlizairon();
        //Debug.Log($"控制器载入：{instanceScript.GetType().Name}");
        return instanceScript;
    }


    /// <summary>
    /// 此函数仅用于触发控制器的懒加载初始化
    /// 对于一些顶级控制器的下属控制器，由顶级控制器调用此激活懒加载的子控制器
    /// </summary>

    //抽象方法让子类实现
    public virtual void Initizlizairon() { }
}
/// <summary>
/// 当控制器需要在面板上使用一些mono数据的时候会使用到此
/// </summary>
/// <typeparam name="T"></typeparam>
public abstract class ManagerBase<T> : MonoBehaviour
    where T : ManagerBase<T>
{
    public static T Instance;

    protected virtual void Awake()
    {
        if (Instance != null)
        {
            UnityEngine.GameObject.Destroy(Instance);
            Debug.LogError($"{typeof(T)}\t因为控制器重复而删除自身：{Instance}");
        }

        Instance = (T)this;

        BindLoad();//初始化时候绑定关卡加载事件
    }

    public virtual void Initizlizairon() { }

    #region 初始化时候绑定关卡加载事件
    private void BindLoad()
    {
        if (MainManagerCore.LevelManagerLoadEnd)
        {
            Initizlizairon();
        }
        else
        {
            MainManagerCore.ManagerLoadEventHandler += LevelLoadEndInit;
        }
    }
    private void OnDestroy()
    {
        MainManagerCore.ManagerLoadEventHandler -= LevelLoadEndInit;
    }
    private void LevelLoadEndInit()
    {
        Initizlizairon();
    }
    #endregion
}
#endregion
#region 存档控制器管理类型
/// <summary>
/// 控制器擦除类型后的存档接口，应当实现以下功能。
/// </summary>
public interface INeedSaveManager
{
    string SaveKey { get; }
    Type SaveDataType { get; }
    public ISaveDataSerialization Save_Manager();
    public void Load_Manager(ISaveDataSerialization saveData);
}
/// <summary>
/// 会自动处理存档数据的结构
/// </summary>
/// <typeparam name="TManager"></typeparam>
/// <typeparam name="TSaveData"></typeparam>
public abstract class ManagerBase_Save<TManager, TSaveData>
    : ManagerBase<TManager>, INeedSaveManager
    where TManager : ManagerBase<TManager>, new()
    where TSaveData : ISaveDataSerialization
{
    //初始化时候绑定，并且会读取存档
    public override void Initizlizairon()
    {
        base.Initizlizairon();
        SaveManager.Instance.Register_ManagerSave(this);
    }

    //类型数据
    public abstract string SaveKey { get; }
    public Type SaveDataType => typeof(TSaveData);

    //类型擦除
    public abstract TSaveData Save_Manager();
    public abstract void Load_Manager(TSaveData data);

    ISaveDataSerialization INeedSaveManager.Save_Manager()
        => Save_Manager();

    void INeedSaveManager.Load_Manager(ISaveDataSerialization data)
        => Load_Manager((TSaveData)data);
}
#endregion





#region 模板
#endregion 模板


#region 服务定位器
/// <summary>
/// 增强版服务定位器（Unity特化版）
/// 特性：
/// 1. 支持接口和具体类注册
/// 2. 自动处理MonoBehaviour服务生命周期
/// 3. 调试模式可视化
/// 4. 线程安全注册/获取
/// </summary>
public static class ServiceLocator
{
    #region 核心容器
    private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();
    private static readonly Dictionary<Type, List<Action<object>>> _pendingCallbacks = new Dictionary<Type, List<Action<object>>>();
    #endregion

    #region 调试支持
    public static bool DebugMode { get; set; }
    private static readonly List<string> _debugLog = new List<string>();

    public static IEnumerable<string> GetDebugLog() => _debugLog;
    #endregion

    #region 基础API
    /// <summary>
    /// 注册服务（自动处理MonoBehaviour）
    /// </summary>
    public static void Register<T>(T serviceInstance) where T : class
    {
        if (serviceInstance == null)
        {
            throw new ArgumentNullException(nameof(serviceInstance));
        }

        Type serviceType = typeof(T);

        lock (_services)
        {
            if (_services.ContainsKey(serviceType))
            {
                if (DebugMode) _debugLog.Add($"[ServiceLocator] 覆盖注册 {serviceType.Name}");
                _services[serviceType] = serviceInstance;
            }
            else
            {
                if (DebugMode) _debugLog.Add($"[ServiceLocator] 注册 {serviceType.Name}");
                _services.Add(serviceType, serviceInstance);
            }

            // 处理等待该服务的回调
            if (_pendingCallbacks.TryGetValue(serviceType, out var callbacks))
            {
                foreach (var callback in callbacks)
                {
                    callback?.Invoke(serviceInstance);
                }
                _pendingCallbacks.Remove(serviceType);
            }
        }

        // 如果是MonoBehaviour，绑定自动清理
        if (serviceInstance is MonoBehaviour monoBehaviour)
        {
            monoBehaviour.gameObject.AddComponent<ServiceCleanup>().OnDestroyEvent += () =>
            {
                if (_services.TryGetValue(serviceType, out var existing) && existing == serviceInstance)
                {
                    Unregister<T>();
                }
            };
        }
    }

    /// <summary>
    /// 获取服务（支持等待异步注册）
    /// </summary>
    public static T Get<T>(bool waitIfNotRegistered = false) where T : class
    {
        Type serviceType = typeof(T);

        lock (_services)
        {
            if (_services.TryGetValue(serviceType, out var service))
            {
                if (DebugMode) _debugLog.Add($"[ServiceLocator] 获取 {serviceType.Name}");
                return (T)service;
            }

            if (waitIfNotRegistered)
            {
                var promise = new System.Threading.Tasks.TaskCompletionSource<T>();

                if (!_pendingCallbacks.ContainsKey(serviceType))
                {
                    _pendingCallbacks.Add(serviceType, new List<Action<object>>());
                }

                _pendingCallbacks[serviceType].Add(obj => promise.SetResult((T)obj));

                if (DebugMode) _debugLog.Add($"[ServiceLocator] 等待 {serviceType.Name} 注册...");
                return promise.Task.Result; // 阻塞直到服务注册
            }

            throw new KeyNotFoundException($"服务 {serviceType.Name} 未注册");
        }
    }

    /// <summary>
    /// 安全获取服务（不抛异常）
    /// </summary>
    public static bool TryGet<T>(out T service) where T : class
    {
        try
        {
            service = Get<T>();
            return true;
        }
        catch
        {
            service = default;
            return false;
        }
    }

    public static void Unregister<T>() where T : class
    {
        Type serviceType = typeof(T);

        lock (_services)
        {
            if (_services.Remove(serviceType))
            {
                if (DebugMode) _debugLog.Add($"[ServiceLocator] 注销 {serviceType.Name}");
            }
        }
    }
    #endregion

    #region Unity集成扩展
    /// <summary>
    /// 注册MonoBehaviour服务（自动创建GameObject）
    /// </summary>
    public static T RegisterMonoBehaviourService<T>(string gameObjectName = null) where T : MonoBehaviour
    {
        var go = new GameObject(gameObjectName ?? $"Service_{typeof(T).Name}");
        GameObject.DontDestroyOnLoad(go);
        var service = go.AddComponent<T>();
        Register<T>(service);
        return service;
    }

    /// <summary>
    /// 场景卸载时自动清理服务
    /// </summary>
    private class ServiceCleanup : MonoBehaviour
    {
        public event Action OnDestroyEvent;
        private void OnDestroy() => OnDestroyEvent?.Invoke();
    }
    #endregion

    #region 高级功能
    /// <summary>
    /// 延迟注入（当服务可用时自动调用）
    /// </summary>
    public static void WhenReady<T>(Action<T> callback) where T : class
    {
        lock (_services)
        {
            if (_services.TryGetValue(typeof(T), out var service))
            {
                callback?.Invoke((T)service);
            }
            else
            {
                if (!_pendingCallbacks.ContainsKey(typeof(T)))
                {
                    _pendingCallbacks.Add(typeof(T), new List<Action<object>>());
                }

                _pendingCallbacks[typeof(T)].Add(obj => callback?.Invoke((T)obj));
            }
        }
    }

    /// <summary>
    /// 清除所有服务（场景切换时调用）
    /// </summary>
    public static void ClearAll(bool destroyMonoBehaviours = true)
    {
        lock (_services)
        {
            if (destroyMonoBehaviours)
            {
                foreach (var service in _services.Values)
                {
                    if (service is MonoBehaviour mono && mono != null)
                    {
                        UnityEngine.GameObject.Destroy(mono.gameObject);
                    }
                }
            }

            _services.Clear();
            _pendingCallbacks.Clear();

            if (DebugMode) _debugLog.Add("[ServiceLocator] 已清除所有服务");
        }
    }
    #endregion
}
#endregion 服务定位器