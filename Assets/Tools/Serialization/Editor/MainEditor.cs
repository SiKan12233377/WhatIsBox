using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public class MainEditor : OdinMenuEditorWindow
{
    [MenuItem("Tools/主编辑器")]
    public static void OpenWindow()
    {
        var window = GetWindow<MainEditor>();
        window.position = GUIHelper.GetEditorWindowRect().AlignCenter(900, 600);
        window.Show();
    }

    #region ID序列段定义

    public static readonly (int prefix, string name, string tag)[] ItemIdSegments = new[]
    {
        (1, "实体",       "实体"),
        (2, "文字-名词",  "文字/名词"),
        (3, "文字-连接词","文字/连接词"),
        (4, "文字-属性",  "文字/属性"),
    };

    #endregion

    #region 树构建，懒加载
    protected override OdinMenuTree BuildMenuTree()
    {
        var tree = new OdinMenuTree();
        tree.Config.DrawSearchToolbar = true;

        // 占位节点：选中时才加载具体项
        var thingList = new TableInfo("物品总览");
        tree.Add("物品总览", thingList);

        //懒加载
        tree.Selection.SelectionChanged += (obj) =>
        {
            var choice = tree.Selection.SelectedValue as TableInfo;
            if (choice == null) return;
            switch (choice.loadValue)
            {
                case "物品总览":
                    LoadInfoByTag<EntityRoleConfig>(tree, choice);
                    break;
            }
        };


        //暂时不需要懒加载
        LoadInfoByTag<EntityRoleConfig>(tree, thingList);

        return tree;
    }
    /// <summary>
    /// 选中时加载：按Tag分目录，过滤掉只出现一次的标签（无筛选意义）
    /// </summary>
    private void LoadInfoByTag<T>(OdinMenuTree tree, TableInfo tableInfo) where T : ISaveDataSerialization
    {
        if (tableInfo.isLoaded) return;
        tableInfo.isLoaded = true;

        var allItems = DataDict<T>.DataList;
        if (allItems.Count == 0) return;

        // 统计每个标签出现的次数，过滤掉只出现一次的标签（无筛选意义）
        var tagCount = new Dictionary<string, int>();
        foreach (var item in allItems)
        {
            foreach (var tag in item.GetCategoryList())
            {
                if (!tagCount.ContainsKey(tag)) tagCount[tag] = 0;
                tagCount[tag]++;
            }
        }

        // 按Tag分目录，取最深层叶子标签
        foreach (var item in allItems)
        {
            var tags = item.GetCategoryList()
                .Where(tag => tagCount.ContainsKey(tag) && tagCount[tag] > 1)
                .ToList();

            var leafTags = tags.Where(tag =>
                !tags.Any(other => other != tag && other.StartsWith(tag + "/"))
            ).ToList();

            foreach (var tag in leafTags)
            {
                tree.Add($"{tableInfo.loadValue}/{tag}/{item}", item);
            }

            // 没有可显示标签的item归入"其他"
            if (leafTags.Count == 0)
            {
                tree.Add($"{tableInfo.loadValue}/其他/{item}", item);
            }
        }
        // All目录：显示全部
        foreach (var item in allItems)
        {
            tree.Add($"{tableInfo.loadValue}/All/{item}", item);
        }

        // 为当前加载的菜单项设置Icon缩略图
        foreach (var menuItem in tree.EnumerateTree())
        {
            if (menuItem == null)
            {
                Debug.LogWarning($"{menuItem.Value}为空？");
                continue;
            }
            var value = menuItem.Value;
            // 使用AssetPreview获取单个精灵预览，而非Icon.texture（图集模式下.texture会返回整张图集）
            if (value is EntityRoleConfig roleConfig && roleConfig.Icon != null)
            {
                var preview = AssetPreview.GetAssetPreview(roleConfig.Icon);
                menuItem.Icon = preview != null ? preview : roleConfig.Icon.texture;
            }
        }
    }

    /// <summary>
    /// 占位对象：编辑器打开时不加载任何数据，选中时通过SelectionChanged回调触发加载
    /// </summary>
    public class TableInfo
    {
        public string loadValue;
        public bool isLoaded;
        [ReadOnly, LabelText("加载内容")]
        public TableInfo(string strin) { loadValue = strin; }
    }
    #endregion

    protected override void OnBeginDrawEditors()
    {
        base.OnBeginDrawEditors();

        SirenixEditorGUI.BeginHorizontalToolbar();
        {
            if (SirenixEditorGUI.ToolbarButton(EditorIcons.Refresh))
            {
                ReSelectCurrent();
            }

            GUILayout.Space(10);

            if (SirenixEditorGUI.ToolbarButton(new GUIContent("关卡编辑器")))
            {
                LevelEditorWindow.OpenWindow();
            }

            if (SirenixEditorGUI.ToolbarButton(new GUIContent("关卡映射")))
            {
                EntityLevelEditorWindow.OpenWindow();
            }

            GUILayout.Space(10);

            // 物品创建
            GUILayout.Label("物品:", GUILayout.Width(36));
            var itemSegmentNames = ItemIdSegments.Select(s => $"{s.prefix}-{s.name}").ToArray();
            selectedItemSegment = EditorGUILayout.Popup(selectedItemSegment, itemSegmentNames, EditorStyles.toolbarPopup, GUILayout.Width(90));

            if (SirenixEditorGUI.ToolbarButton(new GUIContent("➕ 创建物体")))
            {
                CreateNewItem(selectedItemSegment);
                ReSelectCurrent();
            }

            GUILayout.Space(10);
        }
        SirenixEditorGUI.EndHorizontalToolbar();
    }

    private void ReSelectCurrent()
    {
        ForceMenuTreeRebuild();
    }

    #region 创建新物体（按分类段）

    private int selectedItemSegment = 0;
    public static void CreateNewItem(int segmentIndex)
    {
        if (segmentIndex < 0 || segmentIndex >= ItemIdSegments.Length) return;

        var (prefix, segmentName, segmentTag) = ItemIdSegments[segmentIndex];
        var newId = GetNextIdInSegment<EntityRoleConfig>(prefix);

        if (DataDict<EntityRoleConfig>.IdToData.ContainsKey(newId))
        {
            Debug.LogError($"[MainEditor] ID {newId} 已存在，无法创建");
            return;
        }

        var newItem = new EntityRoleConfig();
        newItem.ID = newId;
        newItem.CoreName = $"新建{segmentName}_{newId}";
        newItem.LoreInfo = $"这是刚刚被创建的新建{segmentName}_{newId}";

        if (segmentTag.StartsWith("文字/"))
        {
            newItem.Category.Add("文字");
            newItem.Category.Add(segmentTag);
            newItem.Category.Add(segmentTag + "/" + newItem.CoreName);
        }
        else
        {
            newItem.Category.Add(segmentTag);
        }

        ISaveDataSerialization.CreateOrUpdate(newItem);
        Debug.Log($"[MainEditor] 创建新物品: ID={newId}, 分类={segmentName}, Tag={segmentTag}");

        DataDict<EntityRoleConfig>.RenewData();
    }

    /// <summary>
    /// 计算指定类型和前缀段内的下一个可用ID
    /// </summary>
    public static int GetNextIdInSegment<T>(int prefix) where T : ISaveDataSerialization
    {
        int segmentStart = prefix * 100000;
        int segmentEnd = (prefix + 1) * 100000;
        int maxIdInSegment = segmentStart;

        foreach (var item in DataDict<T>.DataList)
        {
            long id = item.GetId();
            if (id > segmentStart && id < segmentEnd)
            {
                if (id > maxIdInSegment)
                {
                    maxIdInSegment = (int)id;
                }
            }
        }

        return maxIdInSegment == segmentStart ? segmentStart + 1 : maxIdInSegment + 1;
    }

    #endregion


}
