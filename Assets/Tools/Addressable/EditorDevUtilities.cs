#if UNITY_EDITOR

using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using Object = UnityEngine.Object;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

public static class EditorDevUtilities
{
    public static List<T> LoadJsonToList<T>(string json)
    {
        return JsonUtility.FromJson<List<T>>(json);;
    }
    
    public static List<T> LoadLocalJsonToList<T>(string path)
    {
        List<T> targetList = new List<T>();

        if (File.Exists(path))
        {
            string[] jsonLines = File.ReadAllLines(path);

            foreach (string json in jsonLines)
            {
                T target = JsonConvert.DeserializeObject<T>(json);
                targetList.Add(target);
            }
        }
        else
        {
            Debug.LogError("没有在本地找到这个json文件: " + path);
        }

        return targetList;
    }
    public static float RoundFloat(float target, int dp = 4)
    {
        var multiplier = Mathf.Pow(10, dp);
        return Mathf.Round(target * multiplier) / multiplier;
    }

    // 使用正则表达式在特定目录中按名称查找资产的函数
    public static List<Object> FindAssetsByNameRegex(string directoryPath, string regexPattern)
    {
        List<Object> foundAssets = new List<Object>();

        // Get all asset paths in the specified directory
        string[] assetPaths = AssetDatabase.FindAssets("", new string[] { directoryPath });

        // Iterate through each asset path
        foreach (string assetPath in assetPaths)
        {
            // Load the asset at the current path
            string assetFullPath = AssetDatabase.GUIDToAssetPath(assetPath);
            Object asset = AssetDatabase.LoadAssetAtPath(assetFullPath, typeof(Object));

            // If the asset is not null and its name matches the regex pattern, add it to the list of found assets
            if (asset != null && Regex.IsMatch(asset.name, regexPattern))
            {
                foundAssets.Add(asset);
            }
        }

        return foundAssets;
    }
    /// <summary>
    /// 创建一个addressable勾选的so对象
    /// </summary>
    /// <param name="path">路径</param>
    /// <param name="shouldAddLabel">是否打标签</param>
    /// <param name="label">标签名</param>
    /// <param name="isItemRelated"></param>
    /// <returns></returns>
    public static bool CreateAddressableAssetReference(string path, bool shouldAddLabel = false, string label = "")
    {
        try
        {
            AssetDatabase.Refresh();
            
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            var targetGroup = GetOrCreateGroup(label);//先用标签作为包吧
            var target = AssetDatabase.LoadAssetAtPath(path, typeof(object));
            string assetPath = AssetDatabase.GetAssetPath(target);
            string assetGUID = AssetDatabase.AssetPathToGUID(assetPath); 
            settings.CreateOrMoveEntry(assetGUID, targetGroup);

            //如果目前还不存在这个标签，创建
            if (!settings.GetLabels().Contains(label))
            {
                settings.AddLabel(label);
            }
            //给这个对象加上这个标签
            if (shouldAddLabel)
            {
                settings.FindAssetEntry(assetGUID).SetLabel(label, true);
            }

            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }
    /// <summary>
    /// 自动分包，不同的特性分不同的包
    /// </summary>
    /// <returns></returns>
    public static AddressableAssetGroup GetOrCreateGroup(string groupName)
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;

        // Check if the group already exists
        AddressableAssetGroup group = settings.FindGroup(groupName);
        if (group == null)
        {
            // Create a new group
            group = settings.CreateGroup(groupName, false, false, false, null);
            AddSchemasToGroup(group);
            Debug.Log("构建新分包: " + groupName);
        }

        return group;
    }
    /// <summary>
    /// 构建新包
    /// </summary>
    /// <param name="group"></param>
    private static void AddSchemasToGroup(AddressableAssetGroup group)
    {
        //  捆绑资产组架构
        var bundledAssetGroupSchema = ScriptableObject.CreateInstance<BundledAssetGroupSchema>();
        bundledAssetGroupSchema.BuildPath.SetVariableByName(group.Settings, AddressableAssetSettings.kLocalBuildPath);
        bundledAssetGroupSchema.LoadPath.SetVariableByName(group.Settings, AddressableAssetSettings.kLocalLoadPath);
        group.AddSchema(bundledAssetGroupSchema);

        // 内容更新组架构
        var contentUpdateGroupSchema = ScriptableObject.CreateInstance<ContentUpdateGroupSchema>();
        group.AddSchema(contentUpdateGroupSchema);
    }
}

#endif