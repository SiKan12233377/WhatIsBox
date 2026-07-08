
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 配置初始数据结构
/// </summary>
[System.Serializable]
public class EntityRoleConfig : ISaveDataSerialization
{
    [PreviewField(100, ObjectFieldAlignment.Left), HorizontalGroup(EditorLayoutGroups.Top_1, width: 100), HideLabel]
    public Sprite Icon; // 编辑器中的图

    [VerticalGroup(EditorLayoutGroups.Top_Right), LabelText("名")]
    public string CoreName = "默认名";
    [VerticalGroup(EditorLayoutGroups.Top_Right), LabelText("描述信息"), TextArea(4, 8)]
    public string LoreInfo = "默认描述";

    [HorizontalGroup(EditorLayoutGroups.Top_2), ReadOnly]
    public int ID = -1;
    [HorizontalGroup(EditorLayoutGroups.Top_2), LabelText("预制体")]
    public GameObject EntityRoleParefab;

    /// <summary>
    /// 高级的Tag,这个包含了限制、类型、标注等内容
    /// </summary>
    public List<string> Category = new List<string>();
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

