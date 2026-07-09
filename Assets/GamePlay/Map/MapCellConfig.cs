using System.Collections.Generic;
using Sirenix.OdinInspector;

/// <summary>
/// 格子配置数据结构，描述地图上单个格子的初始内容
/// 内嵌于LevelConfig中，不再作为独立SO存在
/// </summary>
[System.Serializable]
public class MapCellConfig
{
    [HorizontalGroup("Row1"), ReadOnly]
    public int ID = -1;

    [LabelText("格子坐标X")]
    public int PosX;

    [LabelText("格子坐标Y")]
    public int PosY;

    /// <summary>
    /// 该格子上放置的实体配置ID列表（一个格子可以放多个实体）
    /// </summary>
    [LabelText("实体配置ID列表")]
    public List<int> EntityConfigIds = new List<int>();

    public override string ToString() => $"{ID}_格子({PosX},{PosY})";
}
