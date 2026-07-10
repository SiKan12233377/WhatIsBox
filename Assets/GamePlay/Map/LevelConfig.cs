using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 关卡配置数据结构，描述一个关卡的地图大小和初始实体布局
/// </summary>
[System.Serializable]
public class LevelConfig : ISaveDataSerialization
{
    [PreviewField(100, ObjectFieldAlignment.Left), HorizontalGroup("Top", width: 100), HideLabel]
    public Sprite Icon;

    [VerticalGroup("Top/Right"), LabelText("关卡名")]
    public string LevelName = "默认关卡";

    [VerticalGroup("Top/Right"), LabelText("描述信息"), TextArea(4, 8)]
    public string LoreInfo = "默认描述";

    [HorizontalGroup("Row1"), ReadOnly]
    public int ID = -1;

    [LabelText("地图宽度")]
    public int MapWidth = 10;

    [LabelText("地图高度")]
    public int MapHeight = 10;

    /// <summary>
    /// 前置关卡ID列表，所有前置关卡通关后才能进入此关卡
    /// 为空表示无前置条件，可直接进入
    /// </summary>
    [FoldoutGroup("前置条件"), LabelText("前置关卡ID列表")]
    [ListDrawerSettings(DefaultExpandedState = true, ShowItemCount = true)]
    public List<int> PrerequisiteLevelIds = new List<int>();

    /// <summary>
    /// 关卡中所有格子的配置列表（内嵌，不再依赖独立SO）
    /// </summary>
    [LabelText("格子配置列表")]
    public List<MapCellConfig> CellConfigs = new List<MapCellConfig>();

    public override string GetUrl(long id)
    {
        return $"Assets/Settings/LevelConfig/LevelConfig_{id}.asset";
    }
    public override long GetId() => ID;
    public override string GetTag() => this.GetType().ToString();
    public override string ToString() => $"{LevelName} ({ID})";
    public override IEnumerable<string> GetCategoryList() => new List<string>() { "关卡" };
}
