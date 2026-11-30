using System;
using System.Collections.Generic;

/// <summary>
/// 规则类型枚举
/// 
/// 连接词分类：
/// - 谓语连接词(Predicate)：IS、HAS、MAKE — 构成 A [PRED] B 规则骨架
/// - 条件连接词(Condition)：ON、NEAR、FACING、BESIDE、ABOVE、BELOW — 构成 A [COND] B IS C 条件规则
/// - 修饰连接词(Modifier)：AND（并列）、NOT（否定）— 不独立构成规则，修饰名词或补语
/// </summary>
public enum RuleType
{
    /// <summary>属性规则，如 BABA IS YOU</summary>
    Property,
    /// <summary>变换规则，如 BABA IS ROCK</summary>
    Transform,
    /// <summary>包含规则，如 BABA HAS ROCK（BABA所在格子包含ROCK实体时触发）</summary>
    Has,
    /// <summary>生成规则，如 BABA MAKE ROCK（BABA产生ROCK）</summary>
    Make,
    /// <summary>条件属性规则，如 BABA ON ROCK IS YOU（条件满足时BABA具有YOU属性）</summary>
    ConditionalProperty,
    /// <summary>条件变换规则，如 BABA ON ROCK IS FLAG（条件满足时BABA变成FLAG）</summary>
    ConditionalTransform,
}

/// <summary>
/// 规则值对象，表示一条完整的Baba Is You规则
/// 
/// 基本格式：Subject(名词) + Operator(谓语连接词) + Complement(属性或名词)
/// 扩展格式支持：
/// - 否定：Subject IS NOT Complement（IsNegated=true）
/// - 条件：Subject + ConditionNoun + ConditionOp + IS + Complement
///   如 BABA ON ROCK IS YOU → Subject=BABA, ConditionOp=ON, ConditionNoun=ROCK, Complement=YOU
/// </summary>
public struct Rule : IEquatable<Rule>
{
    #region 特殊名词常量
    /// <summary>特殊名词ALL，代表地图上所有非文字块实体</summary>
    public const string NOUN_ALL = "ALL";
    /// <summary>特殊名词TEXT，代表地图上所有文字块实体</summary>
    public const string NOUN_TEXT = "TEXT";
    #endregion

    #region 字段
    /// <summary>主语名词（如BABA、ROCK、WALL、ALL）</summary>
    public string Subject;
    /// <summary>补语：属性名（如YOU、STOP、PUSH）或变换目标名词</summary>
    public string Complement;
    /// <summary>规则类型</summary>
    public RuleType Type;
    /// <summary>是否为否定规则（如 BABA IS NOT ROCK）</summary>
    public bool IsNegated;
    /// <summary>条件连接词（如ON、NEAR、FACING等），为空表示无条件</summary>
    public string ConditionOp;
    /// <summary>条件名词（条件连接词后的名词，如 BABA ON ROCK 中的ROCK）</summary>
    public string ConditionNoun;
    #endregion

    #region 构造
    /// <summary>
    /// 基本规则构造（无否定、无条件）
    /// </summary>
    public Rule(string subject, string complement, RuleType type)
    {
        Subject = subject;
        Complement = complement;
        Type = type;
        IsNegated = false;
        ConditionOp = null;
        ConditionNoun = null;
    }

    /// <summary>
    /// 带否定的规则构造
    /// </summary>
    public Rule(string subject, string complement, RuleType type, bool isNegated)
    {
        Subject = subject;
        Complement = complement;
        Type = type;
        IsNegated = isNegated;
        ConditionOp = null;
        ConditionNoun = null;
    }

    /// <summary>
    /// 带条件的规则构造（如 BABA ON ROCK IS YOU）
    /// </summary>
    public Rule(string subject, string complement, RuleType type, bool isNegated, string conditionOp, string conditionNoun)
    {
        Subject = subject;
        Complement = complement;
        Type = type;
        IsNegated = isNegated;
        ConditionOp = conditionOp;
        ConditionNoun = conditionNoun;
    }
    #endregion

    #region 相等比较
    public bool Equals(Rule other)
    {
        return Subject == other.Subject
            && Complement == other.Complement
            && Type == other.Type
            && IsNegated == other.IsNegated
            && ConditionOp == other.ConditionOp
            && ConditionNoun == other.ConditionNoun;
    }
    public override bool Equals(object obj) => obj is Rule other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Subject, Complement, Type, IsNegated, ConditionOp, ConditionNoun);
    public static bool operator ==(Rule left, Rule right) => left.Equals(right);
    public static bool operator !=(Rule left, Rule right) => !left.Equals(right);
    #endregion

    /// <summary>
    /// 面向玩家显示的可读规则文本（如 BABA ON GRASS IS WIN / BABA HAS ROCK）
    /// </summary>
    public string ToDisplayString()
    {
        string neg = IsNegated ? "NOT " : "";
        string cond = !string.IsNullOrEmpty(ConditionOp) ? $" {ConditionOp} {ConditionNoun}" : "";
        string pred = Type switch
        {
            RuleType.Has => "HAS",
            RuleType.Make => "MAKE",
            _ => "IS"
        };
        return $"{Subject}{cond} {pred} {neg}{Complement}";
    }

    public override string ToString()
    {
        return $"{ToDisplayString()} ({Type})";
    }
}
