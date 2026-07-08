/// <summary>
/// 空属性特性，仅作为FeatureTypeName下拉框的默认占位项
/// 选中此项等同于未绑定任何Feature，不产生任何效果
/// </summary>
public class Feature_None : EntityRulePropertyFeature
{
    public override string GetDisplayName() => "无: 不绑定任何特性";
}
