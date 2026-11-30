using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

/// <summary>
/// 存档操作控制器，他可能有一些存档的调节数据
/// 仅由主控制器控制
/// </summary>
public class SaveManager : ManagerBaseCore<SaveManager>
{
    /// <summary>
    /// 整体的存档位置，并不包括下面的分存档
    /// </summary>
    public readonly static string TopPath = System.Environment.CurrentDirectory;
    public readonly static string SavePath = Path.Combine(TopPath, "PlayerSave");

    #region 全局标签数据管理
    /// <summary>
    /// 存储全局存档信息的数据
    /// </summary>
    private TagManger GlobalTag = new TagManger();
    public static string GetGlobalSave(string key)
    {
        return SaveManager.Instance.GlobalTag.TagGet(key);
    }
    public static void SetGlobalSave(string key, string value)
    {
        SaveManager.Instance.GlobalTag.TagSet(key, value);
    }
    public static void RemoveGlobalSave(string key)
    {
        SaveManager.Instance.GlobalTag.TagRemove(key);
    }
    public static Dictionary<string, string> ShowGlobalSave()
    {
        var ans = new Dictionary<string, string>();
        foreach(var key in SaveManager.Instance.GlobalTag.getTagList())
        {
            ans.Add(key, SaveManager.Instance.GlobalTag.TagGet(key));
        }
        return ans;
    }
    #endregion 全局标签数据管理

#region 外部使用的存储存档接口
    /// <summary>
    /// 存储文件到本地的某路径
    /// </summary>
    /// <param name="localPath">目录</param>
    /// <param name="saveName">存下来的文件名</param>
    /// <param name="saveJsonStr">存储入文件的内容</param>
    public static void Save(string StorePath, string saveName, string saveJsonStr)
    {
        if (!System.IO.Directory.Exists(StorePath))//主存储路径
        {
            System.IO.Directory.CreateDirectory(StorePath);//不存在就创建文件夹
        }
        string filePath = Path.Combine(StorePath , saveName);//json文件路径
        Debug.Log($"{saveName} 文件存储到本地的路径：\n" + filePath);
        if (File.Exists(filePath))//判断该文件是否存在
        {
            File.Delete(filePath);//删除这个文件
        }
        //找到当前路径
        FileInfo file = new FileInfo(filePath);
        //判断有没有文件，有则打开文件，没有创建后打开文件
        StreamWriter sw = file.CreateText();
        sw.WriteLine(saveJsonStr);
        sw.Close();//关闭文件
        sw.Dispose();
        Debug.Log($"{filePath}\t存储存档结束！");
    }

    /// <summary>
    /// 从本地的某路径读取文件夹
    /// </summary>
    /// <param name="localPath">目录</param>
    /// <param name="saveName">存下来的文件名</param>
    public static T Load<T>(string fullPath) where T : ISaveDataSerialization
    {
        return ISaveDataSerialization.JsonToClass<T>(Load(fullPath));
    }
    public static string Load(string fullPath)
    {
        if (CheckFileExists(fullPath) != true)
        {
            Debug.LogWarning("尝试查找存档时不存在:\t" + fullPath);
            return null; 
        }
        return File.ReadAllText(fullPath);
    }
    /// <summary>
    /// 检查指定"目录"是否存在
    /// </summary>
    public static bool CheckDirectoryExists(string fullPath)
    {
        return Directory.Exists(fullPath);
    }
    /// <summary>
    /// 检查"文件"是否存在
    /// </summary>
    public static bool CheckFileExists(string fullPath)
    {
        return File.Exists(fullPath);
    }
    /// <summary>
    /// 获取指定目录下的所有"文件"名称（可选择递归）
    /// </summary>
    /// <param name="fullPath">完整路径，如 "C:/Game/Mods"</param>
    /// <param name="searchPattern">搜索模式，例如 "*.json" 或 "*"，文件夹不受此限制</param>
    /// <param name="recursive">是否递归搜索子目录</param>
    /// <returns>包含文件名（不带扩展名）和文件夹名的列表</returns>
    public static List<string> Local_GetPathAllFileNames(string fullPath, bool recursive = true, string searchPattern = "*")
    {

        //Debug.LogError($"[{string.Join(",", seletText.Select(c => ((int)c).ToString()))}]");//字符串有到了什么脏东西
        //Debug.LogError($"尝试查找的是：{fullPath}\t表达式：{searchPattern}");
        var result = new List<string>();

        if (!Directory.Exists(fullPath))
            return result;

        // 搜索选项
        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        // 获取文件
        string[] files = Directory.GetFiles(fullPath, searchPattern, option);
        foreach (var f in files)
        {
            result.Add(Path.GetFileNameWithoutExtension(f));
        }
        return result;
    } 
    /// <summary>
         /// 获取指定目录下的所有"文件夹"名称（可选择递归）
         /// </summary>
         /// <param name="fullPath">完整路径，如 "C:/Game/Mods"</param>
         /// <param name="searchPattern">搜索模式，例如 "*.json" 或 "*"，文件夹不受此限制</param>
         /// <param name="recursive">是否递归搜索子目录</param>
         /// <returns>包含文件名（不带扩展名）和文件夹名的列表</returns>
    public static List<string> Local_GetPathAllDirectoryNames(string fullPath, bool recursive = true)
    {
        var result = new List<string>();

        if (!Directory.Exists(fullPath))
            return result;

        // 搜索选项
        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        // 获取文件夹（Directory.GetDirectories 不能用 searchPattern）
        string[] dirs = Directory.GetDirectories(fullPath, "*", option);
        foreach (var d in dirs)
        {
            result.Add(Path.GetFileName(d));
        }

        return result;
    }


    /// <summary>
    /// 删除指定文件
    /// </summary>
    public static bool Local_DeleteFile(string fullPath)
    {
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                Debug.Log($"已删除文件: {fullPath}");
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            Debug.LogError($"删除文件失败: {fullPath}\n{ex}");
            return false;
        }
    }

    /// <summary>
    /// 重命名文件
    /// </summary>
    public static bool Local_RenameFile(string SavePath, string oldName, string newName)
    {
        string oldPath = Path.Combine(SavePath, oldName);
        string newPath = Path.Combine(SavePath, newName);

        try
        {
            if (!File.Exists(oldPath))
            {
                Debug.LogWarning($"要重命名的文件不存在：{oldPath}");
                return false;
            }

            if (File.Exists(newPath))
            {
                Debug.LogWarning($"目标文件已存在：{newPath}");
                return false;
            }

            File.Move(oldPath, newPath);
            Debug.Log($"文件重命名：{oldName} → {newName}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"文件重命名失败：{ex}");
            return false;
        }
    }

    /// <summary>
    /// 确保某个目录存在（不存在则创建）
    /// </summary>
    public static void Local_EnsureDirectory_OrCreate(string fullPath)
    {
        if (!Directory.Exists(fullPath))
        {
            Directory.CreateDirectory(fullPath);
        }
    }
    #endregion 外部使用的存储存档接口
    #region 控制器存档接口
    public List<INeedSaveManager> needSaveManagers = new();
    public TagManger MangerDic;
    public void UnRegister_ManagerSave(INeedSaveManager manager) => needSaveManagers.Remove(manager);
    /// <summary>
    /// 注册的同时就会将存档数据回馈回来
    /// </summary>
    /// <param name="manager"></param>
    public void Register_ManagerSave(INeedSaveManager manager)
    {
        needSaveManagers.Add(manager);
        var key = manager.SaveKey;
        var type = manager.SaveDataType;
        var save = MangerDic.TagGet(key);
        manager.Load_Manager(ISaveDataSerialization.JsonToClass(save, type));
    }
    /// <summary>
    /// 加载所有绑定的控制器
    /// </summary>
    public void LoadModsManager_All(string allManagerInfo)
    {
        MangerDic ??= new TagManger();
        MangerDic.setFromJson(allManagerInfo);
    }
    //存储所有绑定的控制器
    public  string SaveModManager_All()
    {
        MangerDic ??= new TagManger();
        //存储所有的信息
        foreach (var manager in needSaveManagers)
        {
            MangerDic.TagSet(manager.SaveKey, manager.Save_Manager().ToJsonString());
            Debug.Log($"{manager.SaveKey}尝试存档：{manager.Save_Manager().ToJsonString()}");
        }
        return MangerDic.getJson();
    }
    #endregion
    #region 关卡存档处理接口
    [Button("读取存档")]
    public void LoadGlobalSave()
    {
        string content = Load(Path.Combine(SavePath ,"GlData.txt"));

        var tagSave = new TagManger();
        if (content == null)
        {
            Debug.LogWarning($"找不到全局存档，将新建:\n{Path.Combine(SavePath, "GlData.txt")}");
        }
        else
        {
            tagSave.setFromJson(content);
        }


        //=============================================*读取存档数据
        GlobalTag.setFromJson(tagSave.TagGet("GlobaTag"));
        LoadModsManager_All(tagSave.TagGet("ModSave"));

        Debug.Log("读取存档结束！");
    }

    /// <summary>
    /// 存储所有的全局数据,具体应该由各TagManager自行解算字符串
    /// </summary>
    /// <param name="isPlayerSave"></param>
    /// <summary>单元测试模式开关：为true时禁止写盘，避免测试污染玩家存档</summary>
    public static bool SuppressSaveToDisk { get; set; }

    [Button("存储存档")]
    public void SaveGlobalData()
    {
        if (SuppressSaveToDisk) return;
        //=========================存储数据组织
        TagManger saveTag = new TagManger();
        saveTag.TagSet("GlobaTag", GlobalTag.getJson());
        saveTag.TagSet("ModSave", SaveModManager_All());

        //==============================存储位置
        Save(SaveManager.SavePath, "GlData.txt", saveTag.getJson());
    }

    /// <summary>
    /// 检查该路径存不存在
    /// </summary>
    /// <returns></returns>
    public static bool CheckSaveFileExit(string PathLeft)
    {
        PathLeft = PathLeft.Replace("\\", "/");
        if (System.IO.Directory.Exists(PathLeft))//主存储路径
        {
            return true;
        }
        return false;
    }
    /// <summary>
    /// 清除玩家存档
    /// </summary>
    /// <param name="isClearGlData">是否清除存在内存的数据（关卡跳转信息，触发信息等）</param>
#if UNITY_EDITOR
    [MenuItem("存档/清除存档")]
#endif
    public static void ClearPlayerSave()
    {
        //清除玩家存档
        string StorePath = SavePath;
        if (CheckSaveFileExit(StorePath))
        {
            DirectoryInfo di = new DirectoryInfo(StorePath);
            di.Delete(true);
        }
        Debug.Log("清除玩家存档成功！");
    }
    #endregion 关卡存档处理接口
    public static string ReadJson(string filePath)
    {
        string json = string.Empty;
        using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
            {
                json = sr.ReadToEnd().ToString();
            }
        }
        return json;
    }
}