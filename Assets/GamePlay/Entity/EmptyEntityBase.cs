/// <summary>
/// 打算作为事件的基类，但是暂时没有改动计划
/// </summary>
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 最纯粹的实体壳
/// - 可被对象池复用
/// - 不包含任何业务逻辑
/// - 只负责事件中转与生命周期信号
/// </summary>
[Serializable]
public class EmptyEntityBase : MonoBehaviour
{
    #region 基础引用

    /// <summary>
    /// 对全局配置信息的引用
    /// </summary>
    public EntityRoleConfig SelfRoleConfig;//单位配置信息

    /// <summary>
    /// 自身的事件中心
    /// </summary>
    public EventCenter.Base.EventCenter SelfEventCenter = new();


    /// <summary>
    /// 标签
    /// </summary>
    public TagManger SelfTagManger = new();

    /// <summary>
    /// 视觉表现组件缓存，OnCreateEntityRole时赋值，后续直接引用无需GetComponent
    /// </summary>
    [NonSerialized]
    public EntityVisual SelfVisual;

    /// <summary>
    /// 实体当前朝向（供FACING条件规则、MOVE/SHIFT自动移动和视觉动画使用）
    /// </summary>
    [NonSerialized]
    public MoveDirection FacingDirection = MoveDirection.Right;

    /// <summary>
    /// 设置实体朝向，并同步记录到Tag中以便UndoManager快照自动保存与恢复
    /// </summary>
    public void SetFacingDirection(MoveDirection dir)
    {
        FacingDirection = dir;
        SelfTagManger.TagSet("Facing", dir.ToString());
    }

    /// <summary>
    /// 从Tag恢复实体朝向（用于UndoManager还原快照）
    /// </summary>
    public void SyncFacingFromTag()
    {
        string facingStr = SelfTagManger.TagGet("Facing");
        if (!string.IsNullOrEmpty(facingStr) && Enum.TryParse(facingStr, out MoveDirection parsed))
        {
            FacingDirection = parsed;
        }
    }

    #endregion


    #region ————————————————特性系统
    [SerializeField]
    private List<Entity_FeatureBase> FeatureList = new();//特性组件列表

    /// <summary>
    /// 特性注册事件，当新特性被添加到实体时触发
    /// 参数：新注册的特性
    /// </summary>
    public System.Action<Entity_FeatureBase> OnFeatureRegistered;

    public Entity_FeatureBase RegisterFeature(Entity_FeatureBase feature)
    {
        //Debug.LogWarning($"{this}\t注册特性{feature}");
        FeatureList.Add(feature);
        feature.Initialize(this);
        OnFeatureRegistered?.Invoke(feature);
        return feature;
    }
    /// <summary>
    /// 通过AddComponent创建并注册特性
    /// </summary>
    public T RegisterFeature<T>() where T : Entity_FeatureBase
    {
        var feature = this.gameObject.AddComponent<T>();
        FeatureList.Add(feature);
        feature.Initialize(this);
        OnFeatureRegistered?.Invoke(feature);
        return feature;
    }
    /// <summary>
    /// 通过类型AddComponent创建并注册特性
    /// </summary>
    public Entity_FeatureBase RegisterFeature(System.Type featureType)
    {
        var feature = this.gameObject.AddComponent(featureType) as Entity_FeatureBase;
        FeatureList.Add(feature);
        feature.Initialize(this);
        OnFeatureRegistered?.Invoke(feature);
        return feature;
    }
    public void UnRegisterFeature(Entity_FeatureBase feature)
    {
        FeatureList.Remove(feature);
        feature.DeInitialize();
        //Debug.LogWarning($"{this}\t注销特性{feature}");
    }
    public void UnRegisterFeature<T>() where T : Entity_FeatureBase
    {
        for (int index = FeatureList.Count - 1; index >= 0; index--)
        {
            Entity_FeatureBase feature = FeatureList[index];
            if (feature is T tFeature)
            {
                FeatureList.RemoveAt(index);
                feature.DeInitialize();
            }
        }
    }
    public void UnRegisterFeature_All()
    {
        for (int index = FeatureList.Count - 1; index >= 0; index--)
        {
            Entity_FeatureBase feature = FeatureList[index];
            feature.DeInitialize();
        }
        FeatureList.Clear();
    }
    public int GetFeatureNum => FeatureList.Count;


    public T GetFeature<T>() where T : Entity_FeatureBase
    {
        foreach (var feature in FeatureList)
        {
            if (feature is T tFeature)
            {
                return tFeature;
            }
        }
        //return this.RegisterFeature<T>();//临时自动注册，以后需要维护
        return null;
    }

    /// <summary>
    /// 按类型获取特性（非泛型版本，供规则应用器等运行时类型查找使用）
    /// </summary>
    public Entity_FeatureBase GetFeature(System.Type featureType)
    {
        foreach (var feature in FeatureList)
        {
            if (featureType.IsInstanceOfType(feature))
            {
                return feature;
            }
        }
        return null;
    }

    /// <summary>
    /// 按类型注销特性（非泛型版本，供规则应用器使用）
    /// </summary>
    public void UnRegisterFeature(System.Type featureType)
    {
        for (int index = FeatureList.Count - 1; index >= 0; index--)
        {
            Entity_FeatureBase feature = FeatureList[index];
            if (featureType.IsInstanceOfType(feature))
            {
                FeatureList.RemoveAt(index);
                feature.DeInitialize();
            }
        }
    }
    #endregion
    #region 生命周期事件

    /// <summary>
    /// 主动触发删除自己
    /// </summary>
    public void DelSelf()
    {
        OnDelEntityRole();
    }
    /// <summary>
    /// 绑定到Mono，初始化创建自己
    /// </summary>
    public void OnCreateEntityRole(EntityRoleConfig roleConfig)
    {
        //Debug.LogWarning($"{this}\t尝试加载配置：{roleConfig}");
        SelfRoleConfig = roleConfig;


        //设置这个对象的预制体与模型超控
        if (roleConfig.EntityRoleParefab != null)
        {
            var go = GameObject.Instantiate(roleConfig.EntityRoleParefab);
            BindParefab(go);
        }
        else if (MainManager_InGameCore.Infos != null && MainManager_InGameCore.Infos.EntityDefaulthParefab != null)
        {
            var go = GameObject.Instantiate(MainManager_InGameCore.Infos.EntityDefaulthParefab);
            BindParefab(go);
        }


        this.gameObject.name = $"{SelfRoleConfig.CoreName}_{this.GetHashCode()}";

        //初始化默认预制体上的视觉表现，并缓存到SelfVisual避免后续GetComponent查找
        SelfVisual = GetComponentInChildren<EntityVisual>();
        if (SelfVisual != null) SelfVisual.Setup(roleConfig);
    }
    /// <summary>
    /// 绑定自己的对象预制体
    /// </summary>
    /// <param name="go"></param>
    private void BindParefab(GameObject go)
    {
        go.transform.SetParent(this.transform);
    }

    /// <summary>
    /// 需要清空自己的数据，销毁旧预制体子对象并解绑所有特性
    /// </summary>
    public virtual void OnDelEntityRole()
    {
        // Debug.Log($"尝试删除自己");
        UnRegisterFeature_All();
        SelfVisual = null;
        if (this != null && this.gameObject != null)
        {
            if (Application.isPlaying)
                Destroy(this.gameObject);
            else
                DestroyImmediate(this.gameObject);
        }
    }
    public virtual void OnInitEnd() { }
    #endregion
    public override string ToString()
    {
        return $"实体壳[{this.gameObject}]";
    }
}
