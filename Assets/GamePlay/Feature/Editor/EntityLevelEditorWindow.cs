using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 实体关卡映射编辑器窗口
/// 可视化管理实体名词到目标关卡ID的映射关系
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
    private EntityLevelConfig config;
    private Vector2 scrollPos;
    private List<EntityRoleConfig> entityConfigs = new List<EntityRoleConfig>();
    private List<LevelConfig> levelConfigs = new List<LevelConfig>();
    private string[] entityNounOptions;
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

        // 收集非文字实体配置（只有实体对象才需要映射关卡）
        entityConfigs = DataDict<EntityRoleConfig>.DataList
            .Where(c => !TextBlockParseTools.IsTextBlock(c))
            .ToList();
        entityNounOptions = entityConfigs
            .Select(c => c.CoreName)
            .ToArray();

        // 收集所有关卡配置
        levelConfigs = DataDict<LevelConfig>.DataList;
        levelOptions = levelConfigs
            .Select(l => $"{l.ID}_{l.LevelName}")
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

        // 标题栏
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("实体关卡映射配置", EditorStyles.boldLabel);
        if (GUILayout.Button("刷新", GUILayout.Width(50)))
        {
            DataDict<EntityRoleConfig>.RenewData();
            DataDict<LevelConfig>.RenewData();
            DataDict<EntityLevelConfig>.RenewData();
            RefreshData();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox("配置拥有LEVEL特性的实体碰触YOU时跳转的目标关卡\n例如：DOOR映射到500002 → BABA(YOU)碰到DOOR(LEVEL)时加载关卡500002", MessageType.Info);
        EditorGUILayout.Space(4);

        // 映射列表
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

        // 底部操作栏
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("添加映射", GUILayout.Width(80)))
        {
            config.Mappings.Add(new EntityLevelMapping());
        }
        GUILayout.Space(10);
        if (GUILayout.Button("保存配置", GUILayout.Width(80)))
        {
            SaveConfig();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// 绘制单条映射条目
    /// </summary>
    private void DrawMappingItem(int index)
    {
        var mapping = config.Mappings[index];

        EditorGUILayout.BeginHorizontal("box");

        // 实体名词：带icon的选择按钮，点击弹出GenericMenu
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
            ShowEntityPickerMenu(mapping);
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

        // 删除按钮
        if (GUILayout.Button("×", GUILayout.Width(20)))
        {
            config.Mappings.RemoveAt(index);
        }

        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 弹出带icon的实体选择菜单
    /// </summary>
    private void ShowEntityPickerMenu(EntityLevelMapping mapping)
    {
        var menu = new GenericMenu();
        for (int i = 0; i < entityConfigs.Count; i++)
        {
            var cfg = entityConfigs[i];
            Texture2D preview = cfg.Icon != null ? AssetPreview.GetAssetPreview(cfg.Icon) : null;
            var content = new GUIContent(cfg.CoreName, preview);
            bool isSelected = cfg.CoreName == mapping.EntityNoun;
            int capturedIndex = i;
            menu.AddItem(content, isSelected, () =>
            {
                mapping.EntityNoun = entityConfigs[capturedIndex].CoreName;
                Repaint();
            });
        }
        menu.ShowAsContext();
    }
    #endregion

    #region 保存
    /// <summary>
    /// 保存配置到SO
    /// </summary>
    private void SaveConfig()
    {
        ISaveDataSerialization.CreateOrUpdate(config);
        DataDict<EntityLevelConfig>.RenewData();
        Debug.Log("[EntityLevelEditor] 配置已保存");
    }
    #endregion
}
