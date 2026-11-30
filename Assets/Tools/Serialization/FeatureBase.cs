using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 该父类上处理存档相关逻辑
/// 尽可能让特性是被动的，只有类似状态机之类的东西才会主动调用Tick
/// 
/// 此物未接入存档逻辑
/// </summary>
public class Entity_FeatureBase : MonoBehaviour
{
    /// <summary>
    /// 如果需要这个特性在没有被选择时候也会被加载，将此置为true
    /// 当一个特性被标记这个时，其必须要被载入。数据时候即使属性中没有这个特性，也会被载入特性
    /// </summary>
    [HideInInspector]
    public bool needAlwayLoad = false;
    #region 快捷访问
    public EmptyEntityBase SelfEntity;
    /// <summary>
    /// 快捷访问属性
    /// </summary>
    public EventCenter.Base.EventCenter SelfEventCenter => SelfEntity.SelfEventCenter;
    public TagManger SelfTagManger => SelfEntity.SelfTagManger;
    /// <summary>
    /// 快捷的获取自己物体的某个特性
    /// </summary>
    public T GetFeature<T>() where T : Entity_FeatureBase
    {
        return SelfEntity.GetFeature<T>();
    }
    #endregion

    //用以方便子类型能够拿到所有的这个类型的对象
    private static Dictionary<Type, HashSet<Entity_FeatureBase>> allFeatureDic = new();
    /// <summary>
    /// 获取指定子类的所有实例。
    /// </summary>
    public static HashSet<T> GetFeaturesOfType<T>() where T : Entity_FeatureBase
    {
        if (allFeatureDic.TryGetValue(typeof(T), out var set))
            return new HashSet<T>(System.Linq.Enumerable.Cast<T>(set));

        return new HashSet<T>();
    }

    /// <summary>
    /// 静态函数没法变成虚函数，因此这个初次载入由外部调用保证
    /// </summary>
    public virtual void FirstLoad()
    {

    }
    /// <summary>
    /// 切换到另一个物体时候是否需要复制信息内容
    /// </summary>
    public virtual bool IsChangeToOtherThingNeedCopyInfo()
    {
        return true;
    }
    /// <summary>
    /// 切换到另一个物体时候需要执行的内容
    /// 入参是自己
    /// </summary>
    public virtual void ChangeToOtherThing(EmptyEntityBase targetThing)
    {
        SelfEntity = targetThing;
    }
    //加载存档,此时存档那边还没写入字典，因此无法在这里获取到存档
    //此函数在格子生成之前，物体的AfterInit事件在之后
    public virtual void Initialize(EmptyEntityBase SelfThing)
    {
        this.SelfEntity = SelfThing;
        var type = this.GetType();
        if (!allFeatureDic.ContainsKey(type)) allFeatureDic.Add(type, new HashSet<Entity_FeatureBase>());
        allFeatureDic[type].Add(this);

        UnityTimeEventManager.UpdateRegister(this);
    }
    public virtual void DeInitialize()
    {
        if (allFeatureDic.ContainsKey(this.GetType()))
            allFeatureDic[this.GetType()].Remove(this);

        UnityTimeEventManager.UnUpdateregister(this);
        if (Application.isPlaying)
            Destroy(this);
        else
            DestroyImmediate(this);
    }
    /// <summary>
    /// 此控制物体存档加载，重载时注意
    /// </summary>
    public virtual void LoadSaveEvent()
    {

    }
    public ISaveDataSerialization GetNowSaveData()
    {
        var info = SaveDataJson();
        if (info == null) return null;
        info.modSaveName = this.GetType().ToString();
        return info;
    }
    /// <summary>
    /// 该函数将会在存档时调用
    /// </summary>
    /// <returns></returns>
    protected virtual ISaveDataSerialization SaveDataJson()
    {
        return null;
    }
    /// <summary>
    /// 该函数将会在初始化时调用，参数为存档信息
    /// </summary>
    /// <param name="saveData"></param>
    protected virtual void ReadData(ISaveDataSerialization saveData)
    {

    }
    /// <summary>
    /// 该函数将会在初始化时调用，它没有存档
    /// </summary>
    /// <param name="saveData"></param>
    protected virtual void HaventSaveData()
    {

    }
    /// <summary>
    /// 此函数传入的是目前鼠标状态，内部需要产生变化，为其他的特性负责
    /// 
    /// 当此函数传出null时，原本物体的默认函数将会覆盖之
    /// </summary>
    /// <param name="MouseState"></param>
    public virtual string GetMouseOnState(string MouseState)
    {
        return MouseState;
    }
    /// <summary>
    /// 此函数传入的是弱交互鼠标
    /// 
    /// 当此函数传出null时，原本物体的默认函数将会覆盖之
    /// </summary>
    /// <param name="MouseState"></param>
    public virtual string GetMouseOnStateWeak(string MouseState)
    {
        return null;
    }
}