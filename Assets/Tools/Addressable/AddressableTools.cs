using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

public static class AddressableTools
{
    private static Dictionary<string, AsyncOperationHandle> AssetCache = new();// 缓存享元对象，使得游戏内所有的对象归属于同一个引用，完全替代AssetDatabase.LoadAssetAtPath。
    /// <summary>
    /// 该函数加载出资源对象，但是这个对象是直接引用的资源本身
    /// 若是想不修改本身资源，需要：    GameObject.Instantiate(T);
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="Url"></param>
    /// <returns></returns>
    public static T Load<T>(string Url) where T : UnityEngine.Object
    {
        if (AssetCache.TryGetValue(Url, out var cachedHandle))
            return (T)cachedHandle.Result;

        var handle = Addressables.LoadAssetAsync<T>(Url);
        handle.WaitForCompletion();
        AssetCache.Add(Url, handle);

        return handle.Result;
    }

    public static void ReleaseAll()
    {
        foreach (var kvp in AssetCache)
            Addressables.Release(kvp.Value);

        AssetCache.Clear();
    }

    /// <summary>
    /// 查找该标签存不存在
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public static bool IsAddressableKeyExists(string key)
    {
        foreach (var locator in Addressables.ResourceLocators)
        {
            IList<IResourceLocation> locations;
            if (locator.Locate(key, typeof(ISaveDataSerialization), out locations))
            {
                return true;
            }
        }
        return false;
    }
}