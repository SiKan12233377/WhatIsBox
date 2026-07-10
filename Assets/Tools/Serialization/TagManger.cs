using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 处理对象的tag相关内容，用以标识、限制、分辨类型等功能
/// </summary>
public class TagManger
{
    /// <summary>
    /// tag标签，以后可能需要标签携带额外信息
    /// </summary>
    Dictionary<string, string> tagStringList = new Dictionary<string, string>();
    public void TagSet(string tag, string info = "")
    {
        tag = tag.Trim();
        if (tagStringList.ContainsKey(tag))
        {
            tagStringList[tag] = info;
        }
        else
        {
            tagStringList.Add(tag, info);
        }
    }
    /// <summary>
    /// 返回是否移除成功
    /// </summary>
    /// <param name="tag"></param>
    /// <returns></returns>
    public bool TagRemove(string tag)
    {
        tag = tag.Trim();
        if (tagStringList.ContainsKey(tag))
        {
            tagStringList.Remove(tag);
            return true;
        }
        else
        {
            return false;
        }
    }
    public bool TagContains(string tag)
    {
        tag = tag.Trim();
        return tagStringList.ContainsKey(tag);
    }
    public string TagGet(string tag)
    {
        tag = tag.Trim();
        if (tagStringList.ContainsKey(tag))
        {
            return tagStringList[tag];
        }
        else
        {
            return null;
        }
    }
    /// <summary>
    /// 返回key列表
    /// </summary>
    /// <returns></returns>
    public List<string> getTagList()
    {
        List<string> list = new List<string>();
        foreach (string tag in tagStringList.Keys)
        {
            list.Add(tag);
        }
        return list;
    }
    /// <summary>
    /// 返回json用string
    /// </summary>
    /// <returns></returns>
    public string getJson()
    {
        return getJsonList().ListToJson();
    }
    public void setFromJson(string pair)
    {
        setListFromJson(pair.ListFromJson<List<string>>());
    }
    /// <summary>
    /// 返回json用string
    /// </summary>
    /// <returns></returns>
    private List<string> getJsonList()
    {
        List<string> list = new List<string>();
        foreach (string tag in tagStringList.Keys)
        {
            list.Add(tag);
            list.Add(tagStringList[tag]);
        }
        return list;
    }
    public void setListFromJson(List<string> pairList)
    {
        for (int i = 0; i < pairList.Count; i += 2)
        {
            TagSet(pairList[i], pairList[i + 1]);
        }
    }

    /// <summary>
    /// 获取内部标签字典的浅拷贝，供快照系统使用
    /// </summary>
    public Dictionary<string, string> GetTagDictionary()
    {
        return new Dictionary<string, string>(tagStringList);
    }
}