/// <summary>
/// 规则属性特性基类
/// 所有由规则驱动的属性Feature（如YOU、STOP、PUSH等）必须继承此类
/// 与TextBlockFeature等功能性Feature区分，反射时只扫描此基类的子类
/// </summary>
public abstract class EntityRulePropertyFeature : Entity_FeatureBase
{
}
