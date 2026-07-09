
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 配置初始数据结构
/// </summary>
[System.Serializable]
public class EntityRoleConfig : ISaveDataSerialization
{
    [PreviewField(100, ObjectFieldAlignment.Left), HorizontalGroup("Top", width: 100), HideLabel]
    public Sprite Icon; // 编辑器中的图

    [VerticalGroup("Top/Right"), LabelText("名")]
    public string CoreName = "默认名";
    [VerticalGroup("Top/Right"), LabelText("描述信息"), TextArea(4, 8)]
    public string LoreInfo = "默认描述";

    [HorizontalGroup("Row1"), ReadOnly]
    public int ID = -1;
    [HorizontalGroup("Row1"), LabelText("预制体")]
    public GameObject EntityRoleParefab;

    [HorizontalGroup("Row1"), LabelText("显示颜色")]
    public Color DisplayColor = Color.yellow;

    [HorizontalGroup("Row1"), LabelText("动画控制器")]
    public RuntimeAnimatorController AnimatorController;

    /// <summary>
    /// 高级的Tag,这个包含了限制、类型、标注等内容
    /// </summary>
    [HorizontalGroup("Row1"), LabelText("标签")]
    public List<string> Category = new List<string>();

    /// <summary>
    /// 属性文字实体绑定的Feature类名
    /// 仅当Category包含"文字/属性"时有效
    /// 例如：文字/属性/YOU 对应 Feature_You
    /// 运行时RuleApplier会自动从所有属性文字实体配置中构建映射
    /// </summary>
    [ShowIf("@IsPropertyTextBlock()")]
    [FoldoutGroup("属性绑定"), LabelText("绑定Feature类"), PropertySpace(4)]
    [ValueDropdown("GetAllFeatureTypeNames")]
    [InfoBox("此属性文字生效时，会给对应名词的实体挂载选中的Feature", InfoMessageType.None, VisibleIf = "IsPropertyTextBlock")]
    public string FeatureTypeName = nameof(Feature_None);

    #region 文字实体关联选取（非序列化，仅编辑器使用）
    /// <summary>
    /// 选中列表的内部存储
    /// </summary>
    [NonSerialized]
    private List<EntityRoleConfig> _selectedTextBlocks;

    /// <summary>
    /// 选中的文字名词实体列表，仅编辑器使用
    /// 首次访问时根据已有Category标签自动回填
    /// </summary>
    [ShowIf("@Category.Contains(\"实体\")")]
    [FoldoutGroup("文字实体关联"), LabelText("选择文字名词实体"), PropertySpace(4)]
    [ValueDropdown("GetNounTextBlockConfigs", IsUniqueList = true)]
    [InfoBox("选择文字名词实体后点击应用，会自动将对应名词标签添加到Category\n例如选择TEXT_BABA，会添加\"BABA\"标签", InfoMessageType.None)]
    [ShowInInspector]
    private List<EntityRoleConfig> SelectedTextBlocks
    {
        get => GetOrInitSelectedTextBlocks();
        set => _selectedTextBlocks = value;
    }

    /// <summary>
    /// 获取selectedTextBlocks，首次访问时根据已有Category自动回填匹配的文字名词实体
    /// </summary>
    private List<EntityRoleConfig> GetOrInitSelectedTextBlocks()
    {
        if (_selectedTextBlocks != null) return _selectedTextBlocks;
        _selectedTextBlocks = new List<EntityRoleConfig>();

        var allNounConfigs = GetNounTextBlockConfigs();
        foreach (var nounConfig in allNounConfigs)
        {
            var textInfo = TextBlockParseTools.ParseFromCategory(nounConfig);
            if (textInfo == null) continue;
            if (Category.Contains(textInfo.TextValue))
            {
                _selectedTextBlocks.Add(nounConfig);
            }
        }
        return _selectedTextBlocks;
    }

    /// <summary>
    /// 获取所有文字/名词类型的实体配置列表（供ValueDropdown使用）
    /// </summary>
    private IEnumerable<EntityRoleConfig> GetNounTextBlockConfigs()
    {
        var allConfigs = DataDict<EntityRoleConfig>.DataList;
        return allConfigs.Where(c =>
        {
            if (!TextBlockParseTools.IsTextBlock(c)) return false;
            var info = TextBlockParseTools.ParseFromCategory(c);
            return info != null && info.TextType == TextType.Noun;
        });
    }

    /// <summary>
    /// 当选择文字实体后，自动将对应名词标签添加到Category
    /// 已存在的标签不会重复添加
    /// </summary>
    [FoldoutGroup("文字实体关联"), HorizontalGroup("文字实体关联/BtnRow"), Button("应用选择到Category")]
    [ShowIf("@Category.Contains(\"实体\")")]
    private void ApplyTextBlockSelection()
    {
        var blocks = GetOrInitSelectedTextBlocks();
        if (blocks == null) return;
        foreach (var textConfig in blocks)
        {
            if (textConfig == null) continue;
            var textInfo = TextBlockParseTools.ParseFromCategory(textConfig);
            if (textInfo == null) continue;

            if (textInfo.TextType == TextType.Noun && !Category.Contains(textInfo.TextValue))
            {
                Category.Add(textInfo.TextValue);
            }
        }
    }

    /// <summary>
    /// 刷新回填：重新根据当前Category初始化选中列表
    /// </summary>
    [FoldoutGroup("文字实体关联"), HorizontalGroup("文字实体关联/BtnRow"), Button("刷新回填")]
    [ShowIf("@Category.Contains(\"实体\")")]
    private void RefreshTextBlockSelection()
    {
        _selectedTextBlocks = null;
        GetOrInitSelectedTextBlocks();
    }
    #endregion

    #region 属性绑定辅助（编辑器使用）
    /// <summary>
    /// 判断当前配置是否为文字/属性类型
    /// </summary>
    private bool IsPropertyTextBlock()
    {
        var info = TextBlockParseTools.ParseFromCategory(this);
        return info != null && info.TextType == TextType.Property;
    }

    /// <summary>
    /// 缓存的Feature下拉列表，首次调用时构建，后续直接返回缓存
    /// </summary>
    private static ValueDropdownList<string> _cachedFeatureTypeNames;

    /// <summary>
    /// 反射获取所有EntityRulePropertyFeature子类的类名，供ValueDropdown使用
    /// 只列出规则属性Feature，过滤掉TextBlockFeature等功能性Feature
    /// 下拉项显示格式为"描述"，如"YOU: 玩家控制移动"
    /// 结果在首次调用后缓存，避免每次绘制Inspector都创建/销毁临时GameObject
    /// </summary>
    private static ValueDropdownList<string> GetAllFeatureTypeNames()
    {
        if (_cachedFeatureTypeNames != null) return _cachedFeatureTypeNames;

        var list = new ValueDropdownList<string>();
        var tempGO = new GameObject("FeatureTypeTemp");
        tempGO.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    foreach (var type in assembly.GetTypes())
                    {
                        if (!type.IsSubclassOf(typeof(EntityRulePropertyFeature)) || type.IsAbstract) continue;

                        var instance = tempGO.AddComponent(type) as EntityRulePropertyFeature;
                        string display = instance != null ? instance.GetDisplayName() : type.Name;
                        list.Add($"{display}", type.Name);
                        Object.DestroyImmediate(instance);
                    }
                }
                catch { }
            }
        }
        finally
        {
            Object.DestroyImmediate(tempGO);
        }
        list.Sort((a, b) => a.Text.CompareTo(b.Text));
        _cachedFeatureTypeNames = list;
        return list;
    }
    #endregion

    #region 文字名词实体-关联物体展示（非序列化，只读）
    /// <summary>
    /// 关联实体的内部存储
    /// </summary>
    [NonSerialized]
    private List<EntityRoleConfig> _linkedEntities;

    /// <summary>
    /// 当前文字名词实体所关联的普通实体列表（只读展示）
    /// 使用ValueDropdown渲染为紧凑单行，与文字实体关联选取风格一致
    /// </summary>
    [ShowIf("@IsNounTextBlock()")]
    [FoldoutGroup("关联物体"), LabelText("关联的实体"), PropertySpace(4)]
    [ValueDropdown("GetLinkedEntityConfigs", IsUniqueList = true)]
    [DisableIf("@true")]
    [ShowInInspector]
    private List<EntityRoleConfig> LinkedEntities
    {
        get => GetOrInitLinkedEntities();
        set => _linkedEntities = value;
    }

    /// <summary>
    /// 获取linkedEntities，首次访问时自动填充
    /// </summary>
    private List<EntityRoleConfig> GetOrInitLinkedEntities()
    {
        if (_linkedEntities != null) return _linkedEntities;
        _linkedEntities = new List<EntityRoleConfig>();

        var textInfo = TextBlockParseTools.ParseFromCategory(this);
        if (textInfo == null) return _linkedEntities;

        string nounValue = textInfo.TextValue;
        var allConfigs = DataDict<EntityRoleConfig>.DataList;
        foreach (var config in allConfigs)
        {
            if (TextBlockParseTools.IsTextBlock(config)) continue;
            if (config.Category.Contains(nounValue))
            {
                _linkedEntities.Add(config);
            }
        }
        return _linkedEntities;
    }

    /// <summary>
    /// 获取关联实体候选列表（供ValueDropdown使用，实际就是已关联的那些）
    /// </summary>
    private IEnumerable<EntityRoleConfig> GetLinkedEntityConfigs()
    {
        var textInfo = TextBlockParseTools.ParseFromCategory(this);
        if (textInfo == null) return Enumerable.Empty<EntityRoleConfig>();

        string nounValue = textInfo.TextValue;
        return DataDict<EntityRoleConfig>.DataList.Where(c =>
            !TextBlockParseTools.IsTextBlock(c) && c.Category.Contains(nounValue));
    }

    /// <summary>
    /// 判断当前配置是否为文字/名词类型
    /// </summary>
    private bool IsNounTextBlock()
    {
        var info = TextBlockParseTools.ParseFromCategory(this);
        return info != null && info.TextType == TextType.Noun;
    }
    #endregion

    public override string GetUrl(long id)
    {
        return $"Assets/Settings/EntityRoleConfig/EntityRoleConfig_{id}.asset";
    }
    public override long GetId()
    {
        return ID;
    }
    public override string GetTag()
    {
        return this.GetType().ToString();
    }
    public override string ToString()
    {
        return $"{ID}_{CoreName}";
    }
    public override IEnumerable<string> GetCategoryList()
    {
        return Category;
    }
}

