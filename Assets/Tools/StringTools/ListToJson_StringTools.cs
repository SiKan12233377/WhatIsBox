

//拓展方法让string可以序列化list
using UnityEngine;

public static class ListToJson_StringTools
{
    //任何东西都序列化
    public static string ListToJson<T>(this T vector) where T : new()
    {
        return JsonUtility.ToJson(new Wrapper<T> { v = vector });
    }
    // 反序列化 JSON 字符串为T
    public static T ListFromJson<T>(this string json) where T : new()
    {
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
        if (wrapper == null) return new();
        return wrapper.v;
    }
    public static T ListFromJson<T>(this string json, T TypeSo) where T : new()
    {
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
        return wrapper.v;
    }
    [System.Serializable]
    public class Wrapper<T> where T : new()
    {
        public T v;
    }
}