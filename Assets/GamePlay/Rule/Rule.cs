using System;
using System.Collections.Generic;

/// <summary>
/// 规则类型：属性规则（NOUN IS PROPERTY）或 变换规则（NOUN IS NOUN）
/// </summary>
public enum RuleType
{
    /// <summary>属性规则，如 BABA IS YOU</summary>
    Property,
    /// <summary>变换规则，如 BABA IS ROCK</summary>
    Transform,
}

/// <summary>
/// 规则值对象，表示一条完整的Baba Is You规则
/// 格式：Subject(名词) + Operator(连接词IS) + Complement(属性或名词)
/// </summary>
public struct Rule : IEquatable<Rule>
{
    #region 特殊名词常量
    /// <summary>特殊名词ALL，代表地图上所有非文字块实体</summary>
    public const string NOUN_ALL = "ALL";
    #endregion

    #region 字段
    /// <summary>主语名词（如BABA、ROCK、WALL、ALL）</summary>
    public string Subject;
    /// <summary>补语：属性名（如YOU、STOP、PUSH）或变换目标名词</summary>
    public string Complement;
    /// <summary>规则类型</summary>
    public RuleType Type;
    #endregion

    #region 构造
    public Rule(string subject, string complement, RuleType type)
    {
        Subject = subject;
        Complement = complement;
        Type = type;
    }
    #endregion

    #region 相等比较
    public bool Equals(Rule other)
    {
        return Subject == other.Subject && Complement == other.Complement && Type == other.Type;
    }
    public override bool Equals(object obj) => obj is Rule other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Subject, Complement, Type);
    public static bool operator ==(Rule left, Rule right) => left.Equals(right);
    public static bool operator !=(Rule left, Rule right) => !left.Equals(right);
    #endregion

    public override string ToString() => $"{Subject} IS {Complement} ({Type})";
}
