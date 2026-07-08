using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 数据字典处理，提供物品数据的查询，分类等功能
/// </summary>
public static class DataDict<TData> where TData : ISaveDataSerialization
{
    #region 数据处理
    private static List<TData> thingDataList = new List<TData>();
    //以下内容为查询优化
    private static Dictionary<long, TData> thingIdToData = new();
    private static Dictionary<string, List<TData>> thingCategoryToData = new();
    private static bool shouldRenew = true;
    public static List<TData> DataList
    {
        get
        {
            if (shouldRenew)
            {
                ReLoadThingInfo();
            }
            return thingDataList;
        }
    }
    public static Dictionary<long, TData> IdToData
    {
        get
        {
            if (shouldRenew)
            {
                ReLoadThingInfo();
            }
            return thingIdToData;
        }
    }
    public static Dictionary<string, List<TData>> CategoryToData
    {
        get
        {
            if (shouldRenew)
            {
                ReLoadThingInfo();
            }
            return thingCategoryToData;
        }
    }
    public static bool IsLoadEnd()
    {
        return !shouldRenew;
    }
    public static void RenewData()
    {
        ReLoadThingInfo();
    }

    /// <summary>
    /// 刷新所有的信息
    /// 暂时没做异步流程
    /// </summary>
    private static void ReLoadThingInfo()
    {
        thingDataList.Clear();
        thingIdToData.Clear();
        thingCategoryToData.Clear();

        foreach (var itemDataOne in SoManagerTools.GetAllThing<TData>())
        {
            thingDataList.Add(itemDataOne);
            ToIdDic(itemDataOne);
            ToTagDic(itemDataOne);
        }
        thingDataList.Sort((x, y) => x.GetId().CompareTo(y.GetId()));
        foreach (var kvp in thingCategoryToData)
        {
            kvp.Value.Sort((x, y) => x.GetId().CompareTo(y.GetId()));
        }
        shouldRenew = false;
    }
    public static void RenewThingDict()
    {
        shouldRenew = true;
    }
    private static void ToIdDic(TData thingData)
    {
        thingIdToData.Add(thingData.GetId(), thingData);
    }
    /// <summary>
    /// 构建字典
    /// 将一个物体的data加入字典
    /// </summary>
    /// <param name="thingData"></param>
    private static void ToTagDic(TData thingData)
    {
        if (!thingCategoryToData.ContainsKey("All")) thingCategoryToData.Add("All", new List<TData>());//全部的清单
        
        foreach (var Category in thingData.GetCategoryList())
        {
            if (!thingCategoryToData.ContainsKey(Category))
            {
                thingCategoryToData.Add(Category, new List<TData>());
            }
            thingCategoryToData[Category].Add(thingData);
            thingCategoryToData["All"].Add(thingData);
        }
    }
    #endregion 数据处理
}