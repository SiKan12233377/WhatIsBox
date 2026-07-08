using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 事件管理系统。
/// </summary>
public class EasyCoreEventManager
{

    #region " 变量 "

    private static Dictionary<string, UnityEvent> eventDictionary = new Dictionary<string, UnityEvent>();
    private static Dictionary<string, object> sender = new Dictionary<string, object>();
    private static Dictionary<string, bool> paused = new Dictionary<string, bool>();

    // 存储在触发事件时传递的数据的内存。
    private static Dictionary<string, object> storage = new Dictionary<string, object>();

    // 被 DataGroup 方法使用的内存存储。
    private static Dictionary<string, object[]> storage2 = new Dictionary<string, object[]>();

    // 被 IndexedDataGroup 方法使用的内存存储。
    private static Dictionary<string, DataGroup[]> storage3 = new Dictionary<string, DataGroup[]>();

    // 管理与回调函数关联的唯一 ID，使得可以通过 ID 而非回调直接引用。
    private static Dictionary<string, UnityAction> callBacks = new Dictionary<string, UnityAction>();

    private struct SFilter
    {
        public string value;
        public bool starts;
        public bool ends;
        public bool contains;
        public bool exact;
    }

    #endregion

    #region " 开始监听 "

    /// <summary>
    /// 开始监听指定名称的事件。当事件被触发时，将执行指定的回调函数。可选参数 callBackID 可用于唯一标识该回调。
    /// </summary>
    public static void StartListening(string eventName, UnityAction callBack, string callBackID = "")
    {
        if (eventDictionary.TryGetValue(eventName, out UnityEvent thisEvent))
        {
            thisEvent.AddListener(callBack);
        }
        else
        {
            thisEvent = new UnityEvent();
            thisEvent.AddListener(callBack);
            eventDictionary.Add(eventName, thisEvent);
            paused.Add(eventName, false);
        }

        if (callBackID != "") callBacks.Add(eventName + "_" + callBackID, callBack);
    }

    /// <summary>
    /// 开始监听带有筛选条件的事件。当事件被触发并满足筛选条件时执行回调。可选参数 callBackID 可用于唯一标识。
    /// </summary>
    public static void StartListening(string eventName, GameObject target, UnityAction callBack, string callBackID = "")
    {
        if (target == null)
        {
            Debug.LogError("指定的 target 不是有效的 GameObject。");
            return;
        }

        StartListening(eventName, callBack);
        if (callBackID != "") callBacks.Add(eventName + "_" + callBackID, callBack);

        string newName = eventName + "__##name##" + target.name + "##" + "__##tag##" + target.tag + "##" + "__##layer##" + target.layer + "##";
        StartListening(newName, callBack);
        if (callBackID != "") callBacks.Add(eventName + "_" + callBackID + "_EXTRA", callBack);

    }

    #endregion

    #region " 停止监听 "

    /// <summary>
    /// 停止监听指定名称的事件，并清除该事件所占的内存。该回调函数必须在 StartListening() 中通过 callBackID 保存。
    /// </summary>
    public static void StopListening(string eventName, string callBackID)
    {
        if (eventDictionary.TryGetValue(eventName, out UnityEvent thisEvent))
        {
            if (callBackID != "")
            {
                if (callBacks.ContainsKey(eventName + "_" + callBackID))
                {
                    thisEvent.RemoveListener(callBacks[eventName + "_" + callBackID]);
                }
                if (callBacks.ContainsKey(eventName + "_" + callBackID + "_EXTRA"))
                {
                    thisEvent.RemoveListener(callBacks[eventName + "_" + callBackID + "_EXTRA"]);
                }
            }
        }
    }

    /// <summary>
    /// 停止监听指定名称的事件，必须明确指定回调函数。
    /// </summary>
    public static void StopListening(string eventName, UnityAction callBack)
    {
        if (eventDictionary.TryGetValue(eventName, out UnityEvent thisEvent))
        {
            thisEvent.RemoveListener(callBack);
        }
    }

    #endregion

    #region " 触发事件 "

    /// <summary>
    /// 立即触发指定名称的事件。
    /// </summary>
    public static void EmitEvent(string eventName)
    {
        if (isPaused(eventName)) return;

        if (eventDictionary.TryGetValue(eventName, out UnityEvent thisEvent))
        {
            thisEvent.Invoke();
        }
    }

    /// <summary>
    /// 触发指定名称的事件，并保存发送者信息。
    /// </summary>
    public static void EmitEvent(string eventName, object sender)
    {
        if (isPaused(eventName)) return;

        if (EasyCoreEventManager.sender.ContainsKey(eventName)) EasyCoreEventManager.sender[eventName] = sender; else EasyCoreEventManager.sender.Add(eventName, sender);

        EmitEvent(eventName);
    }

    /// <summary>
    /// 在指定延迟后触发事件。
    /// </summary>
    public static void EmitEvent(string eventName, float delay)
    {
        if (isPaused(eventName)) return;

        if (eventDictionary.TryGetValue(eventName, out UnityEvent thisEvent))
        {
            if (delay <= 0)
            {
                thisEvent.Invoke();
            }
            else
            {
                int d = (int)(delay * 1000);
                DelayedInvoke(thisEvent, d);
            }
        }
    }

    /// <summary>
    /// 在指定延迟后触发事件，并保存发送者信息。
    /// </summary>
    public static void EmitEvent(string eventName, float delay, object sender)
    {
        if (isPaused(eventName)) return;

        if (EasyCoreEventManager.sender.ContainsKey(eventName)) EasyCoreEventManager.sender[eventName] = sender; else EasyCoreEventManager.sender.Add(eventName, sender);

        EmitEvent(eventName, delay);
    }

    /// <summary>
    /// 根据筛选条件触发事件，可选延迟与发送者。
    /// </summary>
    public static void EmitEvent(string eventName, string filter, float delay = 0f, object sender = null)
    {
        if (sender != null)
        {
            if (EasyCoreEventManager.sender.ContainsKey(eventName)) EasyCoreEventManager.sender[eventName] = sender; else EasyCoreEventManager.sender.Add(eventName, sender);
        }

        // 解析筛选条件。
        var data = filter.Split(';');
        var filters = new Dictionary<string, SFilter>();

        foreach (string s in data)
        {
            var tmp = s.Split(':');
            if (tmp[0] == "name") filters.Add("name", new SFilter { value = tmp[1].Replace("*", ""), contains = tmp[1].StartsWith("*") && tmp[1].EndsWith("*"), starts = tmp[1].EndsWith("*"), ends = tmp[1].StartsWith("*"), exact = !tmp[1].Contains("*") });
            if (tmp[0] == "tag") filters.Add("tag", new SFilter { value = tmp[1].Replace("*", ""), contains = tmp[1].StartsWith("*") && tmp[1].EndsWith("*"), starts = tmp[1].EndsWith("*"), ends = tmp[1].StartsWith("*"), exact = !tmp[1].Contains("*") });
            if (tmp[0] == "layer") filters.Add("layer", new SFilter { value = tmp[1].Replace("*", ""), contains = tmp[1].StartsWith("*") && tmp[1].EndsWith("*"), starts = tmp[1].EndsWith("*"), ends = tmp[1].StartsWith("*"), exact = !tmp[1].Contains("*") });
        }

        int counter = filters.Count;
        int found = 0;

        // 查找符合条件的事件进行触发。
        foreach (KeyValuePair<string, UnityEvent> evnt in eventDictionary)
        {
            var key = evnt.Key;

            if (key.Contains("_") && key.StartsWith(eventName))
            {
                data = key.Split('_');

                var name = "";
                var tag = "";
                var layer = "";

                found = 0;

                foreach (string s in data)
                {
                    if (s.Contains("##name##")) name = s.Replace("##name##", "").Replace("#", "");
                    if (s.Contains("##tag##")) tag = s.Replace("##tag##", "").Replace("#", "");
                    if (s.Contains("##layer##")) layer = s.Replace("##layer##", "").Replace("#", "");
                }

                if (filters.ContainsKey("name") && name != "")
                {
                    if (FilterIsValidated(name, filters["name"])) found++;
                }
                if (filters.ContainsKey("tag") && tag != "")
                {
                    if (FilterIsValidated(tag, filters["tag"])) found++;
                }
                if (filters.ContainsKey("layer") && layer != "")
                {
                    if (FilterIsValidated(layer, filters["layer"])) found++;
                }

                if (found == counter) { EmitEvent(key, delay); }
            }

        }

    }

    private static bool FilterIsValidated(string value, SFilter rules)
    {
        if (rules.exact)
        {
            return value == rules.value;
        }
        else if (rules.contains)
        {
            return value.Contains(rules.value);
        }
        else if (rules.starts)
        {
            return value.StartsWith(rules.value);
        }
        else if (rules.ends)
        {
            return value.EndsWith(rules.value);
        }
        return false;
    }

    /// <summary>
    /// 触发指定事件并附带数据（可选延迟）。
    /// </summary>
    public static void EmitEventData(string eventName, object data, float delay = 0f)
    {
        SetData(eventName, data);
        EmitEvent(eventName, delay);
    }

    #endregion    #region " UTILS METHODS "

    /// <summary>
    /// 停止所有监听器。
    /// </summary>
    public static void StopAll()
    {
        foreach (KeyValuePair<string, UnityEvent> evnt in eventDictionary)
        {
            evnt.Value.RemoveAllListeners();
        }
        eventDictionary = new Dictionary<string, UnityEvent>();
    }

    private static async void DelayedInvoke(UnityEvent thisEvent, int delay)
    {
        await Task.Delay(delay);
        thisEvent.Invoke();
    }

    /// <summary>
    /// 如果当前至少存在一个监听器，则返回 true。
    /// </summary>
    public static bool IsListening()
    {
        return eventDictionary.Count > 0;
    }

    /// <summary>
    /// 暂停所有事件的监听。
    /// </summary>
    public static void PauseListening()
    {
        SetPaused(true);
    }

    /// <summary>
    /// 暂停指定事件名称的监听。
    /// </summary>
    public static void PauseListening(string eventName)
    {
        SetPaused(eventName, true);
    }

    /// <summary>
    /// 恢复所有事件的监听。
    /// </summary>
    public static void RestartListening()
    {
        SetPaused(false);
    }

    /// <summary>
    /// 恢复指定事件名称的监听。
    /// </summary>
    public static void RestartListening(string eventName)
    {
        SetPaused(eventName, false);
    }

    /// <summary>
    /// 如果指定事件已被暂停，则返回 true。
    /// </summary>
    public static bool isPaused(string eventName)
    {
        if (paused.ContainsKey(eventName)) return paused[eventName]; else return true;
    }

    private static void SetPaused(bool value)
    {
        Dictionary<string, bool> copy = new Dictionary<string, bool>();

        foreach (KeyValuePair<string, bool> eName in paused)
        {
            copy.Add(eName.Key, value);
        }

        paused = copy;
    }

    private static void SetPaused(string eventName, bool value)
    {
        Dictionary<string, bool> copy = new Dictionary<string, bool>();

        foreach (KeyValuePair<string, bool> eName in paused)
        {
            if (eName.Key == eventName) copy.Add(eName.Key, value); else copy.Add(eName.Key, eName.Value);
        }

        paused = copy;
    }

    /// <summary>
    /// 如果指定名称的事件存在，则返回 true。
    /// </summary>
    public static bool EventExists(string eventName)
    {
        return eventDictionary.ContainsKey(eventName);
    }

    /// <summary>
    /// 【已弃用】请改用 Dispose() 或 DisposeAll()。
    /// </summary>
    public static void ClearData()
    {
        storage = new Dictionary<string, object>();
        sender = new Dictionary<string, object>();
    }

    /// <summary>
    /// 清除指定事件名称所占的内存，仅清除数据，不会移除监听器。
    /// </summary>
    public static void Dispose(string eventName)
    {
        if (storage.ContainsKey(eventName)) storage.Remove(eventName);
        if (storage2.ContainsKey(eventName)) storage2.Remove(eventName);
        if (storage3.ContainsKey(eventName)) storage3.Remove(eventName);
    }

    /// <summary>
    /// 清除事件系统中所有存储数据，仅清除数据，不会移除监听器。
    /// </summary>
    public static void DisposeAll()
    {
        storage.Clear();
        storage2.Clear();
        storage3.Clear();
        sender.Clear();
    }


    #region " GET AND SET DATA "

    /// <summary>
    /// 保存指定事件名称的数据。
    /// </summary>
    public static void SetData(string eventName, object data)
    {
        if (storage.ContainsKey(eventName)) storage[eventName] = data; else storage.Add(eventName, data);
    }

    /// <summary>
    /// 获取指定事件名称的数据（如不存在则返回 null）。
    /// </summary>
    public static object GetData(string eventName)
    {
        try
        {
            if (storage.ContainsKey(eventName)) return storage[eventName]; else return null;
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// 获取指定事件名称的 GameObject 数据（如不存在则返回 null）。
    /// </summary>
    public static GameObject GetGameObject(string eventName)
    {
        try
        {
            if (storage.ContainsKey(eventName)) return (GameObject)storage[eventName]; else return null;
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// 获取指定事件名称的整数数据（如不存在则返回 0）。
    /// </summary>
    public static int GetInt(string eventName)
    {
        try
        {
            if (storage.ContainsKey(eventName)) return (int)storage[eventName]; else return 0;
        }
        catch (System.Exception)
        {
            return 0;
        }
    }

    /// <summary>
    /// 获取指定事件名称的布尔值数据（如不存在则返回 false）。
    /// </summary>
    public static bool GetBool(string eventName)
    {
        try
        {
            if (storage.ContainsKey(eventName)) return (bool)storage[eventName]; else return false;
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// 获取指定事件名称的浮点数数据（如不存在则返回 0）。
    /// </summary>
    public static float GetFloat(string eventName)
    {
        try
        {
            if (storage.ContainsKey(eventName)) return (float)storage[eventName]; else return 0f;
        }
        catch (System.Exception)
        {
            return 0f;
        }
    }

    /// <summary>
    /// 获取指定事件名称的字符串数据（如不存在则返回空字符串）。
    /// </summary>
    public static string GetString(string eventName)
    {
        try
        {
            if (storage.ContainsKey(eventName)) return (string)storage[eventName]; else return "";
        }
        catch (System.Exception)
        {
            return "";
        }
    }

    /// <summary>
    /// 获取指定事件名称的发送者（如不存在则返回 null）。
    /// </summary>
    public static object GetSender(string eventName)
    {
        try
        {
            if (sender.ContainsKey(eventName)) return sender[eventName]; else return null;
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    #endregion

    #region " GET AND SET DATA GROUP "

    public struct DataGroup
    {
        /// <summary>
        /// 原始数据对象。
        /// </summary>
        public object data;

        /// <summary>
        /// 该数据组的唯一标识符。
        /// </summary>
        public string id;

        /// <summary>
        /// 将对象转换为 GameObject。
        /// </summary>
        public GameObject ToGameObject()
        {
            try { return (GameObject)data; } catch { return null; }
        }

        /// <summary>
        /// 将对象转换为整数。
        /// </summary>
        public int ToInt()
        {
            try { return (int)data; } catch { return 0; }
        }

        /// <summary>
        /// 将对象转换为浮点数。
        /// </summary>
        public float ToFloat()
        {
            try { return (float)data; } catch { return 0f; }
        }

        /// <summary>
        /// 将对象转换为字符串。
        /// </summary>
        public override string ToString()
        {
            try { return (string)data; } catch { return ""; }
        }

        /// <summary>
        /// 将对象转换为布尔值。
        /// </summary>
        public bool ToBool()
        {
            try { return (bool)data; } catch { return false; }
        }
    }

    /// <summary>
    /// 保存一组事件数据，可通过 GetDataGroup 方法获取。
    /// </summary>
    public static void SetDataGroup(string eventName, params object[] data)
    {
        if (storage3.ContainsKey(eventName)) { Debug.LogWarning(eventName + " 已被用于 DataGroup。"); return; }
        if (storage2.ContainsKey(eventName)) storage2[eventName] = data; else storage2.Add(eventName, data);
    }

    /// <summary>
    /// 返回结构化的事件数据数组，如不存在则返回 null。
    /// </summary>
    public static DataGroup[] GetDataGroup(string eventName)
    {
        if (storage2.ContainsKey(eventName))
        {
            var strg = storage2[eventName];
            DataGroup[] objList = new DataGroup[strg.Length];
            for (var i = 0; i < strg.Length; i++) objList[i] = new DataGroup { data = strg[i] };
            return objList;
        }
        return null;
    }

    #endregion

    #region " GET AND SET INDEXED DATA GROUP "

    public struct IndexedDataGroup
    {
        public DataGroup[] data;
        private object objectData;

        /// <summary>
        /// 获取原始对象。
        /// </summary>
        public object GetObject(string id) { return null; }

        /// <summary>
        /// 将对象转换为 GameObject。
        /// </summary>
        public GameObject ToGameObject(string id)
        {
            objectData = Find(id);
            try { return (GameObject)objectData; } catch { return null; }
        }

        /// <summary>
        /// 将对象转换为整数。
        /// </summary>
        public int ToInt(string id)
        {
            objectData = Find(id);
            try { return (int)objectData; } catch { return 0; }
        }

        /// <summary>
        /// 将对象转换为浮点数。
        /// </summary>
        public float ToFloat(string id)
        {
            objectData = Find(id);
            try { return (float)objectData; } catch { return 0f; }
        }

        /// <summary>
        /// 将对象转换为字符串。
        /// </summary>
        public string ToString(string id)
        {
            objectData = Find(id);
            try { return (string)objectData; } catch { return ""; }
        }

        /// <summary>
        /// 将对象转换为布尔值。
        /// </summary>
        public bool ToBool(string id)
        {
            objectData = Find(id);
            try { return (bool)objectData; } catch { return false; }
        }

        /// <summary>
        /// 如果没有任何数据则返回 true。
        /// </summary>
        public bool IsEmpty() { return data.Length == 0; }

        private object Find(string id)
        {
            foreach (var obj in data) if (obj.id == id) return obj.data;
            return null;
        }
    }

    /// <summary>
    /// 保存一组带索引的数据组，可通过 GetIndexedDataGroup 获取。
    /// </summary>
    public static void SetIndexedDataGroup(string eventName, params DataGroup[] data)
    {
        if (storage2.ContainsKey(eventName)) { Debug.LogWarning(eventName + " 已被用于 DataGroup。"); return; }
        if (storage3.ContainsKey(eventName)) storage3[eventName] = data; else storage3.Add(eventName, data);
    }

    /// <summary>
    /// 返回结构化的索引数据组，如不存在则返回空结构。
    /// </summary>
    public static IndexedDataGroup GetIndexedDataGroup(string eventName)
    {
        if (storage3.ContainsKey(eventName))
        {
            var strg = storage3[eventName];
            IndexedDataGroup data = new IndexedDataGroup();
            data.data = strg;
            return data;
        }
        return new IndexedDataGroup();
    }

    #endregion
}

#region " EVENTS GROUP "

/// <summary>
/// 创建一个事件组，可统一开启与停止监听。
/// </summary>
public class EventsGroup
{
    private struct SEvent
    {
        public string name;
        public UnityAction callBack;
    }

    private List<SEvent> group = new List<SEvent>();

    /// <summary>
    /// 向事件组中添加一个新的监听器。
    /// </summary>
    public void Add(string eventName, UnityAction callBack)
    {
        group.Add(new SEvent { name = eventName, callBack = callBack });
    }

    /// <summary>
    /// 启动组内所有事件的监听。
    /// </summary>
    public void StartListening()
    {
        foreach (SEvent g in group)
        {
            EasyCoreEventManager.StartListening(g.name, g.callBack);
        }
    }

    /// <summary>
    /// 停止组内所有事件的监听；如果指定 eventName，则仅停止对应事件。
    /// </summary>
    public void StopListening(string eventName = "")
    {
        if (eventName == "")
        {
            foreach (SEvent g in group)
            {
                EasyCoreEventManager.StopListening(g.name, g.callBack);
            }
        }
        else
        {
            List<SEvent> newGroup = new List<SEvent>();
            foreach (SEvent g in group)
            {
                if (g.name != eventName) newGroup.Add(g);
                else EasyCoreEventManager.StopListening(g.name, g.callBack);
            }
            group = newGroup;
        }
    }

    /// <summary>
    /// 如果事件组中包含指定名称的事件，则返回 true。
    /// </summary>
    public bool Contains(string eventName)
    {
        foreach (SEvent g in group)
        {
            if (g.name == eventName) return true;
        }
        return false;
    }
}

#endregion
