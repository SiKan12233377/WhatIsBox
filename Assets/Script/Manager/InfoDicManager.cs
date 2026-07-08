using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 用以给全部物体查找信息用
/// </summary>
public class InfoDicManager : ManagerBaseCore<InfoDicManager>
{
    /// <summary>
    /// 全局中存储所有的信息的清单
    /// </summary>
    static Dictionary<Type, Dictionary<long, ISaveDataSerialization>> ThingListIdToThing = new();



    public override void Initizlizairon()
    {
        LoadAllInfo();
    }
    /// <summary>
    /// 加载全部数据
    /// </summary>
    /// <returns></returns>
    public static Dictionary<Type, Dictionary<long, ISaveDataSerialization>> LoadAllInfo()
    {
        if (ThingListIdToThing.Count > 0) return ThingListIdToThing;//如果已经初始化过了就不需要再生成了

        Debug.LogWarning("重载数据" );
        //ReLoadAllInfoOneType<BuildTypeBase.BuildData>();
        //ReLoadAllInfoOneType<CraftingMapOneInfo>();
        //ReLoadAllInfoOneType<ItemBase>();
        ReLoadAllInfoOneType<MapCellConfig>();
        ReLoadAllInfoOneType<LevelConfig>();

        return ThingListIdToThing;
    }


    /// <summary>
    /// 泛型静态类，替换掉字典的类型查找
    /// </summary>
    /// <typeparam name="T"></typeparam>
    static class SaveCache<T> where T : ISaveDataSerialization,new()
    {
        /// <summary>
        /// 该数据是否是脏的,需要重新获取
        /// </summary>
        public static bool IsDir = false;
        /// <summary>
        /// 这个类会单独缓存对字典中对应键的引用
        /// </summary>
        public static Dictionary<long, ISaveDataSerialization> cache
        {
            get
            {
                if (!ThingListIdToThing.ContainsKey(typeof(T))||
                    IsDir
                    )
                {
                    IsDir = false;
                    InfoDicManager.ReLoadAllInfoOneType<T>();
                }
                return ThingListIdToThing[typeof(T)];
            }
        }
    }
    /// <summary>
    /// 尝试读取这个类型的该id数据。通过编译时候的泛型静态类去获取
    /// </summary>
    /// <typeparam name="SaveT"></typeparam>
    /// <param name="id"></param>
    public static SaveT GetInfo<SaveT>(long id)
        where SaveT : ISaveDataSerialization, new()
    {
        var dict = SaveCache<SaveT>.cache;
        return dict != null && dict.TryGetValue(id, out var data) ? (SaveT)data : default;
    }
    /// <summary>
    /// 尝试获取这一类对象中最大的id
    /// </summary>
    public static int GetCount<SaveT>()
        where SaveT : ISaveDataSerialization, new() => SaveCache<SaveT>.cache.Count;
    /// <summary>
    /// 获取字典本身
    /// </summary>
    public static Dictionary<long, ISaveDataSerialization> GetDic<SaveT>()
        where SaveT : ISaveDataSerialization, new() => SaveCache<SaveT>.cache;
    /// <summary>
    /// 尝试获取这一类对象中最大的id
    /// </summary>
    /// <typeparam name="SaveT"></typeparam>
    /// <returns></returns>
    public static long GetBigestId<SaveT>()
        where SaveT : ISaveDataSerialization, new()
    {
        var dict = SaveCache<SaveT>.cache;
        long max = 1;
        foreach (var id in dict.Keys)
        {
            if (id >= max) max = id + 1;
        }
        return max;
    }

    /// <summary>
    /// 重新加载其中一种类型的数据
    /// </summary>
    public static void ReLoadAllInfoOneType<SaveT>()
        where SaveT : ISaveDataSerialization, new()
    {
        SaveT InfoType = new();
        var type = typeof(SaveT);
        if (!ThingListIdToThing.ContainsKey(type)) ThingListIdToThing.Add(type, new());
        var dict = SaveCache<SaveT>.cache;
        dict.Clear();
        var DataList = SoManagerTools.GetAllThing(InfoType);
        Debug.Log($"尝试载入类型：{type},个数有：{DataList.Count}个");
        foreach (var Data in DataList)
        {
            if (!dict.ContainsKey(Data.GetId()))
            {
                dict.Add(Data.GetId(), Data);
            }
            else
            {
                Debug.LogError($"读取So错误！出现id相同的对象：{Data.GetId()}");
            }
        }
    }
    /// <summary>
    /// 设置这个数据是脏的
    /// </summary>
    public static void SetDir(string dirClassName)
    {
        foreach(var item in ThingListIdToThing.Keys)
        {
            Debug.Log($"{dirClassName}类数据脏了，检测：{item.ToString()}");
            if (item.ToString() == dirClassName)
            {
                Debug.Log($"{dirClassName}类数据脏了，下次被取用将会更新");
                ThingListIdToThing.Remove(item);
                break;
            }
        }
    }

    #region managerInfo
    //这tag类型的数据是否已经导入
    public static bool Contains(Type type) => ThingListIdToThing.ContainsKey(type);

    #endregion managerInfo
}
