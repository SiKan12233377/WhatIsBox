using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "FeatureSO", menuName = "So/创建空FeatureSO")]
public class FeatureSO : ScriptableObject
{
    [SerializeReference, HideLabel]
    public ISaveDataSerialization Info;
}
public static class SoManagerTools
{
    /// <summary>
    /// 获取全部该tag对象。
    /// tag由构造时候输入
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="SelfType"></param>
    /// <param name="Tkey"></param>
    /// <returns></returns>
    public static List<T> GetAllThing<T>(T SelfType = default) where T : ISaveDataSerialization
    {
        Addressables.InitializeAsync().WaitForCompletion();//因为尝试测试该对象存不存在是需要addressable已经初始化的
        var list = new List<T>();
        var typeKey = SelfType == null ? typeof(T).ToString() : SelfType.GetType().ToString();
        var norItem = Addressables.LoadAssetsAsync<FeatureSO>(typeKey, null);
        norItem.WaitForCompletion();

        foreach (var thingList in norItem.Result)
        {
            list.Add(thingList.Info as T);
        }

        return list;
    }

    #region 运行时数据获取
    public static Dictionary<string, ISaveDataSerialization> FeatureSoLoadDic = new Dictionary<string, ISaveDataSerialization>();
    /// <summary>
    /// 获取该对象的so，对该so的修改会影响到全局
    /// 泛型为该类型的so
    /// </summary>
    /// <param name="Url"></param>
    public static TypeISave GetTrueSoInfo<TypeISave>(string Url) where TypeISave : ISaveDataSerialization, new()
    {
        if (FeatureSoLoadDic.ContainsKey(Url))
        {
            if (FeatureSoLoadDic[Url] != null)
                return (TypeISave)FeatureSoLoadDic[Url];
            else
                FeatureSoLoadDic.Remove(Url);
        }

        var ans = GetTrueSoInfoInternal<TypeISave>(Url);
        FeatureSoLoadDic.Add(Url, ans);
        if (ans == null)
        {
            Debug.LogError("特性载入空：" + Url);
        }
        return ans;
    }
    /// <summary>
    /// 内部方法：从FeatureSO加载Info
    /// </summary>
    /// <typeparam name="TypeISave"></typeparam>
    /// <param name="Url"></param>
    /// <returns></returns>
    private static TypeISave GetTrueSoInfoInternal<TypeISave>(string Url)
        where TypeISave : ISaveDataSerialization, new()
    {
        SaveInfoToSO<TypeISave>(Url);//此处是尝试读取，若是空会尝试生成
        var so = Addressables.LoadAssetAsync<FeatureSO>(Url).WaitForCompletion();
        return so.Info as TypeISave;
    }

    /// <summary>
    /// 获取或创建FeatureSO本身（用于Unity面板引用等特殊场景，不考虑性能缓存）
    /// </summary>
    /// <typeparam name="TypeISave">Info的类型，用于创建时确定类型</typeparam>
    /// <param name="Url"></param>
    /// <returns></returns>
    public static FeatureSO GetFeatureSO<TypeISave>(string Url) where TypeISave : ISaveDataSerialization, new()
    {
        SaveInfoToSO<TypeISave>(Url);//此处是尝试读取，若是空会尝试生成
        return Addressables.LoadAssetAsync<FeatureSO>(Url).WaitForCompletion();
    }
    #endregion
    #region  编辑器构造
    /// <summary>
    /// 在编辑器内每次加载新对象，会生成一个新预制体
    /// </summary>
    /// <param name="info"></param>
    private static void SaveInfoToSO<TypeISave>(string Url, TypeISave savedata = null, string saveAddressableTag = null) where TypeISave : ISaveDataSerialization, new()
    {
#if UNITY_EDITOR
        CreateFoldersRecursively(Url);
        UnityEditor.AssetDatabase.Refresh();
        var CompundInfo = AssetDatabase.LoadAssetAtPath<FeatureSO>(Url);
        if (CompundInfo != null)
        {
            if (savedata != null)
            {
                Debug.Log(Url + "\t物体修改参数:" + savedata.GetType());
                FeatureSO oldData = AssetDatabase.LoadAssetAtPath<FeatureSO>(Url);
                oldData.Info = savedata;
                SaveSoInfo(oldData);

                //修改了新对象，需要重置当前字典
                InfoDicManager.SetDir(saveAddressableTag);
            }
        }
        else
        {
            FeatureSO newSo = ScriptableObject.CreateInstance<FeatureSO>();
            if (savedata == null) savedata = new TypeISave();
            newSo.Info = savedata;
            UnityEditor.AssetDatabase.CreateAsset(newSo, Url);
            Debug.Log($"{Url}\t名称：{savedata}\t物体创建tag:{saveAddressableTag}");
            AssetDatabase.SaveAssets();

            UnityEditor.AssetDatabase.Refresh();
            EditorDevUtilities.CreateAddressableAssetReference(Url, true, newSo.Info.GetTag());

            //创建了新对象，需要重置当前字典
            InfoDicManager.SetDir(saveAddressableTag);
        }
#endif
    }
    public static void SaveInfoToSO_DontChangeTag<TypeISave>(string Url, TypeISave savedata = null)
        where TypeISave : ISaveDataSerialization, new()
    {
        Debug.Log(Url + "\t物体修改参数:" + savedata.GetType());
#if UNITY_EDITOR
        CreateFoldersRecursively(Url);
        UnityEditor.AssetDatabase.Refresh();
        var CompundInfo = AssetDatabase.LoadAssetAtPath<FeatureSO>(Url);
        if (CompundInfo != null)
        {
            if (savedata != null)
            {
                Debug.Log(Url + "\t物体修改参数:" + savedata.GetType());
                FeatureSO oldData = AssetDatabase.LoadAssetAtPath<FeatureSO>(Url);
                oldData.Info = savedata;
                SaveSoInfo(oldData);
            }
        }
        else
        {
            Debug.LogError($"尝试更新So时异常！不存在So:{Url}");
        }
#endif
    }

    /// <summary>
    /// 如果路径不存在，创建一个文件夹
    /// </summary>
    /// <param name="folderPath"></param>
    private static void CreateFoldersRecursively(string folderPath)
    {
#if UNITY_EDITOR
        string[] parts = folderPath.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length - 1; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
#endif
    }
    /// <summary>
    /// 直接存储so
    /// </summary>
    /// <param name="oldData"></param>
    public static void SaveSoInfo(FeatureSO oldData)
    {
#if UNITY_EDITOR
        EditorUtility.SetDirty(oldData);
        AssetDatabase.SaveAssets();
        EditorUtility.ClearDirty(oldData);

        UnityEditor.AssetDatabase.Refresh();
#endif
    }
    #endregion
    #region  序列化控制
    /// <summary>
    /// 设置这个数据结构的数据
    /// </summary>
    /// <typeparam name="TypeISave"></typeparam>
    /// <param name="Url"></param>
    /// <param name="savedata"></param>
    /// <param name="saveAddressableTag"></param>
    public static void SetSoInfo<TypeISave>(string Url, TypeISave savedata, string saveAddressableTag) where TypeISave : ISaveDataSerialization, new()
    {
        SaveInfoToSO<TypeISave>(Url, savedata, saveAddressableTag);
    }
    /// <summary>
    /// 获取该类型标签的so数据的复制，修改不影响
    /// 泛型为该类型的so
    /// </summary>
    /// <param name="Url"></param>
    public static TypeISave GetCopySoInfo<TypeISave>(string Url)
        where TypeISave : ISaveDataSerialization, new()
    {
        TypeISave info = GetTrueSoInfo<TypeISave>(Url);
        TypeISave copy = new TypeISave();
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(info), copy);
        return copy;
    }

    public static void DeleteInfoSO(string url)
    {
#if UNITY_EDITOR
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogWarning("DeleteSO: URL 为空");
            return;
        }

        // 尝试加载 SO，确认存在
        var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(url);
        if (so == null)
        {
            Debug.LogWarning($"DeleteSO: 未找到 ScriptableObject -> {url}");
            return;
        }

        // 删除 SO
        bool success = AssetDatabase.DeleteAsset(url);
        if (!success)
        {
            Debug.LogError($"DeleteSO: 删除失败 -> {url}");
            return;
        }

        Debug.Log($"DeleteSO: 成功删除 {url}");

        // 刷新数据库
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
#endif
    }

    #endregion
}