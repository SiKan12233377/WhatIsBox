
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
/// <summary>
/// 接口，约束外部的mod对于存档必须给予的信息
/// </summary>

[Serializable]
public class ISaveDataSerialization     //: ISerializationCallbackReceiver
{
    [HideInInspector]
    public string modSaveName;

    public ISaveDataSerialization() { }
    public ISaveDataSerialization(string modSaveName)
    {
        modSaveName = modSaveName.Trim();
    }

    //string ModAuthor { get; set; }        // Mod作者
    //string ModVersion { get; set; }       // 版本号
    //string ModDescription { get; set; }   // 描述
    //DateTime ModCreationDate { get; set; } // 创建日期
    /// <summary>
    /// 将自身的类转换成序列化字符串
    /// </summary>
    /// <returns></returns>
    public string ToJsonString()
    {
        modSaveName = this.GetType().ToString();
        return JsonUtility.ToJson(this);
    }
    public T ToModSave<T>(string saveStringJson, T CLASS) where T : ISaveDataSerialization
    {
        return (T)JsonUtility.FromJson(saveStringJson, CLASS.GetType());
    }
    /// <summary>
    /// 将输入的序列化字符串转换成对应的类
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="saveStringJson"></param>
    /// <returns></returns>
    public static T JsonToClass<T>(string saveStringJson)
    {
        T saveInfo;
        try
        {
            saveInfo = JsonUtility.FromJson<T>(saveStringJson);
        }
        catch
        {
            Debug.LogError($"ISaveDataSerialization转换出错：{saveStringJson}");
            return default(T);
        }
        return saveInfo;
    }
    public static ISaveDataSerialization JsonToClass(string saveStringJson,Type jsonFromType)
    {
       return (ISaveDataSerialization)JsonUtility.FromJson(saveStringJson, jsonFromType);
    }

    /// <summary>
    /// 存储物体全局信息的路径
    /// 对于一些需要直接使用指定标签的对象会在指定路径下
    /// </summary>
    public virtual string GetUrl(long id)
    {
        string saveAddressableTag = GetTag();
        if (id != -12398)
        {
            return $"Assets/Settings/{saveAddressableTag}/{saveAddressableTag}_{id}.asset";
        }
        else
        {
            return $"Assets/Settings/{saveAddressableTag}/{saveAddressableTag}.asset";
        }
    }
    public static void CreateOrUpdate(ISaveDataSerialization saveTarget)
    {
        SoManagerTools.SetSoInfo(saveTarget.GetUrl(saveTarget.GetId()), saveTarget, saveTarget.GetTag());
    }
    /// <summary>
    /// 每个对象自己决定自己的id是多少,在so中如何命名
    /// </summary>
    public virtual long GetId()
    {
        return -12398;
    }
    public virtual string GetTag()
    {
        return this.GetType().ToString();
    }
    public virtual string GetName()
    {
        return "UnKnow";
    }
    /// <summary>
    /// 每个对象可能会有不同的类别标签，这是同种物体内的分类依据
    /// </summary>
    /// <returns></returns>
    public virtual IEnumerable<string> GetCategoryList()
    {
        return new List<string>() { "UnKnow" };
    }



    /// <summary>
    /// 保存不需要重载，因为直接修改的表中数据，即使是创建也会因为没有所以读取出来。
    /// </summary>
    [Button("运行时全局数据存入", ButtonSizes.Large)]
    public void SaveInfo()
    {
        ISaveDataSerialization.CreateOrUpdate(this);
        //Info.UpdateInfo();//存储
    }
    /// <summary>
    /// 删除需要重载，因为表中仍然存在数据没有被删除
    /// </summary>
    [Button("删除", ButtonSizes.Large)]
    public void DelInfo()
    {
        SoManagerTools.DeleteInfoSO(this.GetUrl(this.GetId()));


        DictUpdate();
    }
    /// <summary>
    /// 刷新数据字典
    /// </summary>
    private void DictUpdate()
    {
        Type objType = this.GetType();
        //Debug.LogWarning($"尝试删除反射：{objType}，路径：{this.GetUrl(this.GetId())}");
        Type genericClassType = typeof(DataDict<>).MakeGenericType(objType);
        MethodInfo method = genericClassType.GetMethod("RenewThingDict", BindingFlags.Public | BindingFlags.Static);
        method.Invoke(null, null);
    }

    /// <summary>
    /// 将两个 ISaveDataSerialization 实例的除 ID 和 modSaveName 外的所有字段互换
    /// 互换后各自保留原 ID，只交换内容数据
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    /// <param name="a">实例A</param>
    /// <param name="b">实例B</param>
    public static void SwapNonIdFields<T>(T a, T b) where T : ISaveDataSerialization
    {
        if (a == null || b == null) return;
        if (a.GetType() != b.GetType()) return;

        var type = a.GetType();
        var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        foreach (var field in fields)
        {
            /// 跳过 ID 字段和 modSaveName 字段，保持原资产绑定不变
            if (field.Name == "ID" || field.Name == "modSaveName") continue;

            var temp = field.GetValue(a);
            field.SetValue(a, field.GetValue(b));
            field.SetValue(b, temp);
        }
    }
}