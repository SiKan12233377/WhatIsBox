using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 实体关卡映射编辑器窗口
/// 可视化管理实体名词到目标关卡ID的映射关系，以及关卡前置条件配置
/// </summary>
public class EntityLevelEditorWindow : EditorWindow
{
    #region 菜单入口
    [MenuItem("Tools/关卡/实体关卡映射编辑器")]
    public static void OpenWindow()
    {
        var window = GetWindow<EntityLevelEditorWindow>("实体关卡映射");
        window.minSize = new Vector2(420, 350);
        window.Show();
    }
    #endregion

    #region 状态
    private int tabIndex;
    private EntityLevelConfig config;
    private Vector2 scrollPos;
    private List<EntityRoleConfig> entityConfigs = new List<EntityRoleConfig>();
    private List<LevelConfig> levelConfigs = new List<LevelConfig>();
    private string[] levelOptions;
    private int[] levelIds;
    #endregion

    #region 生命周期
    private void OnEnable()
    {
        RefreshData();
    }

    /// <summary>
    /// 刷新配置和下拉选项数据
    /// </summary>
    private void RefreshData()
    {
        config = EntityLevelConfig.GetOrCreate();

        entityConfigs = DataDict<EntityRoleConfig>.DataList
            .Where(c => !TextBlockParseTools.IsTextBlock(c))
            .ToList();

        levelConfigs = DataDict<LevelConfig>.DataList
            .OrderBy(l => l.LevelName, System.StringComparer.OrdinalIgnoreCase)
            .ToList();
        levelOptions = levelConfigs
            .Select(l => l.LevelName)
            .ToArray();
        levelIds = levelConfigs
            .Select(l => (int)l.GetId())
            .ToArray();
    }
    #endregion

    #region OnGUI
    private void OnGUI()
    {
        EditorGUILayout.BeginVertical("box");

        // 顶部工具栏
        EditorGUILayout.BeginHorizontal();
        string[] tabs = { "实体关卡映射", "关卡前置条件" };
        tabIndex = GUILayout.Toolbar(tabIndex, tabs);
        if (GUILayout.Button("刷新", GUILayout.Width(50)))
        {
            DataDict<EntityRoleConfig>.RenewData();
            DataDict<LevelConfig>.RenewData();
            DataDict<EntityLevelConfig>.RenewData();
            RefreshData();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        if (tabIndex == 0)
            DrawMappingTab();
        else
            DrawPrerequisiteTab();

        EditorGUILayout.EndVertical();
    }
    #endregion

    #region Tab1: 实体关卡映射
    private void DrawMappingTab()
    {
        EditorGUILayout.HelpBox("配置拥有LEVEL特性的实体碰触YOU时跳转的目标关卡\n例如：DOOR映射到500002 → BABA(YOU)碰到DOOR(LEVEL)时加载关卡500002", MessageType.Info);
        EditorGUILayout.Space(4);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        if (config.Mappings == null || config.Mappings.Count == 0)
        {
            EditorGUILayout.HelpBox("暂无映射，点击下方\"添加映射\"按钮添加", MessageType.Info);
        }
        else
        {
            for (int i = 0; i < config.Mappings.Count; i++)
            {
                DrawMappingItem(i);
            }
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("添加映射", GUILayout.Width(80)))
        {
            config.Mappings.Add(new EntityLevelMapping());
            SortMappings();
        }
        GUILayout.Space(10);
        if (GUILayout.Button("排序", GUILayout.Width(50)))
        {
            SortMappings();
        }
        if (GUILayout.Button("保存配置", GUILayout.Width(80)))
        {
            SaveMappingConfig();
        }
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 绘制单条映射条目
    /// </summary>
    private void DrawMappingItem(int index)
    {
        var mapping = config.Mappings[index];

        EditorGUILayout.BeginHorizontal("box");

        // 实体名词：带icon的选择按钮，点击弹出带搜索的选择弹窗
        EditorGUILayout.LabelField("实体:", GUILayout.Width(36));
        var currentEntityConfig = entityConfigs.FirstOrDefault(c => c.CoreName == mapping.EntityNoun);
        Texture2D iconPreview = currentEntityConfig?.Icon != null
            ? AssetPreview.GetAssetPreview(currentEntityConfig.Icon) ?? currentEntityConfig.Icon.texture
            : null;
        string entityLabel = string.IsNullOrEmpty(mapping.EntityNoun) ? "请选择..." : mapping.EntityNoun;
        if (iconPreview != null)
        {
            GUILayout.Label(iconPreview, GUILayout.Width(20), GUILayout.Height(20));
        }
        if (GUILayout.Button(entityLabel, EditorStyles.popup, GUILayout.Width(90)))
        {
            EntitySearchPopup.Show(new Rect(Event.current.mousePosition, Vector2.zero), entityConfigs, mapping.EntityNoun, noun =>
            {
                mapping.EntityNoun = noun;
                Repaint();
            });
        }

        EditorGUILayout.LabelField("→", GUILayout.Width(16));

        // 目标关卡：下拉选择
        EditorGUILayout.LabelField("关卡:", GUILayout.Width(36));
        int selectedLevel = System.Array.IndexOf(levelIds, mapping.TargetLevelId);
        int newLevelSelected = EditorGUILayout.Popup(selectedLevel, levelOptions, GUILayout.Width(140));
        if (newLevelSelected >= 0 && newLevelSelected != selectedLevel)
        {
            mapping.TargetLevelId = levelIds[newLevelSelected];
        }

        if (GUILayout.Button("×", GUILayout.Width(20)))
        {
            config.Mappings.RemoveAt(index);
        }

        EditorGUILayout.EndHorizontal();
    }
    #endregion

    #region Tab2: 关卡前置条件
    private void DrawPrerequisiteTab()
    {
        EditorGUILayout.HelpBox("配置关卡的解锁条件：所有前置关卡通关后才能进入此关卡\nLEVEL实体颜色反馈：未解锁=红色，已解锁=蓝色", MessageType.Info);
        EditorGUILayout.Space(4);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        foreach (var level in levelConfigs)
        {
            DrawPrerequisiteItem(level);
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(4);

        if (GUILayout.Button("保存所有关卡配置", GUILayout.Width(140)))
        {
            SaveLevelConfigs();
        }
    }

    /// <summary>
    /// 绘制单个关卡的前置条件配置
    /// </summary>
    private void DrawPrerequisiteItem(LevelConfig level)
    {
        EditorGUILayout.BeginVertical("box");

        // 标题行：关卡ID + 关卡名 + 前置数量
        EditorGUILayout.BeginHorizontal();
        if (level.Icon != null)
        {
            var preview = AssetPreview.GetAssetPreview(level.Icon);
            if (preview != null) GUILayout.Label(preview, GUILayout.Width(20), GUILayout.Height(20));
        }
        EditorGUILayout.LabelField($"{level.ID}", GUILayout.Width(50));
        EditorGUILayout.LabelField(level.LevelName, EditorStyles.boldLabel, GUILayout.Width(100));
        int prereqCount = level.PrerequisiteLevelIds?.Count ?? 0;
        var countStyle = prereqCount > 0 ? EditorStyles.helpBox : new GUIStyle(EditorStyles.label);
        EditorGUILayout.LabelField($"前置: {prereqCount}", countStyle, GUILayout.Width(60));
        EditorGUILayout.EndHorizontal();

        // 前置关卡列表
        if (level.PrerequisiteLevelIds == null)
            level.PrerequisiteLevelIds = new List<int>();

        for (int i = 0; i < level.PrerequisiteLevelIds.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(30);
            EditorGUILayout.LabelField("→", GUILayout.Width(16));

            // 前置关卡下拉选择（排除自身）
            int currentPrereqId = level.PrerequisiteLevelIds[i];
            int selectedIdx = System.Array.IndexOf(levelIds, currentPrereqId);
            int newIdx = EditorGUILayout.Popup(selectedIdx, levelOptions, GUILayout.Width(140));
            if (newIdx >= 0 && newIdx != selectedIdx)
            {
                level.PrerequisiteLevelIds[i] = levelIds[newIdx];
            }

            if (GUILayout.Button("×", GUILayout.Width(20)))
            {
                level.PrerequisiteLevelIds.RemoveAt(i);
                EditorGUILayout.EndHorizontal();
                break;
            }

            EditorGUILayout.EndHorizontal();
        }

        // 添加前置按钮
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(30);
        if (GUILayout.Button("+ 添加前置关卡", GUILayout.Width(120)))
        {
            level.PrerequisiteLevelIds.Add(-1);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }
    #endregion

    #region 保存
    private void SaveMappingConfig()
    {
        SortMappings();
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityLevelConfig>.RenewData();
        Debug.Log("[EntityLevelEditor] 映射配置已保存");
    }

    private void SaveLevelConfigs()
    {
        foreach (var level in levelConfigs)
        {
            // 移除无效的前置ID（-1或指向自身）
            level.PrerequisiteLevelIds?.RemoveAll(id => id <= 0 || id == level.ID);
            ISaveDataSerialization.CreateOrUpdate(level);
        }
        DataDict<LevelConfig>.RenewData();
        Debug.Log("[EntityLevelEditor] 所有关卡配置已保存");
    }

    /// <summary>
    /// 按EntityNoun名称排序映射列表，空名称排最后
    /// </summary>
    private void SortMappings()
    {
        if (config.Mappings == null) return;
        config.Mappings.Sort((a, b) =>
        {
            bool aEmpty = string.IsNullOrEmpty(a.EntityNoun);
            bool bEmpty = string.IsNullOrEmpty(b.EntityNoun);
            if (aEmpty && bEmpty) return 0;
            if (aEmpty) return 1;
            if (bEmpty) return -1;
            return string.Compare(a.EntityNoun, b.EntityNoun, System.StringComparison.OrdinalIgnoreCase);
        });
    }
    #endregion

    #region 带搜索的实体选择弹窗
    /// <summary>
    /// 可搜索的实体选择弹窗
    /// 顶部搜索框 + 带icon的实体列表，点击选择后自动关闭
    /// </summary>
    private class EntitySearchPopup : PopupWindowContent
    {
        private List<EntityRoleConfig> configs;
        private string searchText = "";
        private Vector2 scrollPos;
        private string currentSelection;
        private System.Action<string> onSelected;

        public static void Show(Rect activatorRect, List<EntityRoleConfig> configs, string currentSelection, System.Action<string> onSelected)
        {
            PopupWindow.Show(activatorRect, new EntitySearchPopup
            {
                configs = configs,
                currentSelection = currentSelection,
                onSelected = onSelected
            });
        }

        public override Vector2 GetWindowSize() => new Vector2(280, 320);

        public override void OnGUI(Rect rect)
        {
            // 搜索框
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            var newText = EditorGUILayout.TextField(searchText, EditorStyles.toolbarSearchField);
            if (newText != searchText)
            {
                searchText = newText;
            }
            if (GUILayout.Button("×", EditorStyles.toolbarButton, GUILayout.Width(20)))
            {
                searchText = "";
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);

            // 实体列表
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            string keyword = searchText.Trim().ToLower();
            foreach (var cfg in configs)
            {
                // 搜索过滤
                if (!string.IsNullOrEmpty(keyword)
                    && !cfg.CoreName.ToLower().Contains(keyword)
                    && !cfg.ID.ToString().Contains(keyword))
                {
                    continue;
                }

                EditorGUILayout.BeginHorizontal("box");

                // Icon预览
                if (cfg.Icon != null)
                {
                    var preview = AssetPreview.GetAssetPreview(cfg.Icon);
                    if (preview != null)
                    {
                        GUILayout.Label(preview, GUILayout.Width(24), GUILayout.Height(24));
                    }
                }

                // 选中高亮
                bool isSelected = cfg.CoreName == currentSelection;
                var style = new GUIStyle(isSelected ? "Button" : GUI.skin.button.name)
                {
                    alignment = TextAnchor.MiddleLeft
                };
                if (GUILayout.Button($"{cfg.CoreName} (ID:{cfg.ID})", style))
                {
                    currentSelection = cfg.CoreName;
                    onSelected?.Invoke(cfg.CoreName);
                    editorWindow.Close();
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }
    }
    #endregion
}
