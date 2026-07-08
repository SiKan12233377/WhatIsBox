using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 关卡配置数据结构，描述一个关卡的地图大小和初始实体布局
/// </summary>
[System.Serializable]
public class LevelConfig : ISaveDataSerialization
{
    [PreviewField(100, ObjectFieldAlignment.Left), HorizontalGroup(EditorLayoutGroups.Top_1, width: 100), HideLabel]
    public Sprite Icon;

    [VerticalGroup(EditorLayoutGroups.Top_Right), LabelText("关卡名")]
    public string LevelName = "默认关卡";

    [VerticalGroup(EditorLayoutGroups.Top_Right), LabelText("描述信息"), TextArea(4, 8)]
    public string LoreInfo = "默认描述";

    [HorizontalGroup(EditorLayoutGroups.Top_2), ReadOnly]
    public int ID = -1;

    [LabelText("地图宽度")]
    public int MapWidth = 10;

    [LabelText("地图高度")]
    public int MapHeight = 10;

    /// <summary>
    /// 关卡中所有格子的配置ID列表
    /// </summary>
    [LabelText("格子配置ID列表")]
    public List<int> CellConfigIds = new List<int>();

    public override string GetUrl(long id)
    {
        return $"Assets/Settings/LevelConfig/LevelConfig_{id}.asset";
    }
    public override long GetId() => ID;
    public override string GetTag() => this.GetType().ToString();
    public override string ToString() => $"{ID}_{LevelName}";
    public override IEnumerable<string> GetCategoryList() => new List<string>() { "关卡" };
}
