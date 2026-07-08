using Sirenix.OdinInspector;

/// <summary>
/// 编辑器布局组路径常量，供所有数据模型的Odin布局特性引用
/// 集中管理避免硬编码，修改一处全局生效
/// </summary>
public static class EditorLayoutGroups
{
    /// <summary>顶部水平分割（左侧Icon + 右侧信息）</summary>
    public const string Top_1 = "Top";
    /// <summary>顶部右侧纵向信息区</summary>
    public const string Top_Right = "Top/Right";
    /// <summary>第一行水平区（ID+等级/分类等）</summary>
    public const string Top_2 = "Row1";
}
