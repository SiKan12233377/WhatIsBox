using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 规则引擎，负责扫描棋盘上的文字链、解析规则、增量比对、规则变更通知
/// 
/// Baba Is You的规则由棋盘上的文字块组成：
/// - 名词文字（如TEXT_BABA、TEXT_ROCK）
/// - 连接词文字（如TEXT_IS）
/// - 属性文字（如TEXT_YOU、TEXT_STOP、TEXT_PUSH）
/// 
/// 扫描方式：横向从左到右、纵向从下到上，连续的文字链构成规则
/// </summary>
public class RuleEngine : ManagerBaseCore<RuleEngine>
{
    #region 当前生效规则
    /// <summary>当前生效的规则集合</summary>
    private HashSet<Rule> activeRules = new HashSet<Rule>();
    /// <summary>规则变更事件</summary>
    public static event Action<RuleChangeInfo> OnRuleChanged;
    #endregion

    #region 初始化
    public override void Initizlizairon() { }
    #endregion

    #region 规则扫描
    /// <summary>
    /// 扫描全图并应用所有规则
    /// </summary>
    public void ScanAndApplyAllRules()
    {
        var newRules = ScanAllRules();
        var changeInfo = ComputeRuleDiff(activeRules, newRules);
        activeRules = newRules;

        // Debug.Log($"[RuleEngine] 扫描完成: 发现{newRules.Count}条规则, 变更: +{changeInfo.AddedRules.Count} -{changeInfo.RemovedRules.Count}");
        // foreach (var rule in newRules)
        // {
        //     Debug.Log($"[RuleEngine] 规则: {rule}");
        // }

        if (changeInfo.HasChange)
        {
            OnRuleChanged?.Invoke(changeInfo);
            EventCenter.GlobalEventManager.Dispatch(MapEventType.RuleChanged, changeInfo);
        }
    }

    /// <summary>
    /// 移动后重新扫描规则（增量更新）
    /// </summary>
    public void RescanRules()
    {
        ScanAndApplyAllRules();
    }

    /// <summary>
    /// 扫描全图所有规则
    /// </summary>
    private HashSet<Rule> ScanAllRules()
    {
        var rules = new HashSet<Rule>();
        var grid = GridManager.Instance;
        int w = grid.MapWidth;
        int h = grid.MapHeight;

        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = 0; x < w; x++)
            {
                var pos = new Vector2Int(x, y);
                ScanHorizontal(pos, rules);
                ScanVertical(pos, rules);
            }
        }
        return rules;
    }

    /// <summary>
    /// 从指定位置向右扫描横向规则（左→右）
    /// </summary>
    private void ScanHorizontal(Vector2Int startPos, HashSet<Rule> rules)
    {
        var textChain = new List<TextBlockInfo>();
        int x = startPos.x;
        int maxLen = GridManager.Instance.MapWidth;

        while (x < maxLen)
        {
            var pos = new Vector2Int(x, startPos.y);
            var textBlock = GetTextBlockAt(pos);
            if (textBlock == null) break;
            textChain.Add(textBlock);
            x++;
        }

        ParseTextChainToRules(textChain, rules);
    }

    /// <summary>
    /// 从指定位置向下扫描纵向规则（上→下）
    /// </summary>
    private void ScanVertical(Vector2Int startPos, HashSet<Rule> rules)
    {
        var textChain = new List<TextBlockInfo>();
        int y = startPos.y;

        while (y >= 0)
        {
            var pos = new Vector2Int(startPos.x, y);
            var textBlock = GetTextBlockAt(pos);
            if (textBlock == null) break;
            textChain.Add(textBlock);
            y--;
        }

        ParseTextChainToRules(textChain, rules);
    }

    /// <summary>
    /// 获取指定坐标上的文字块信息
    /// 文字块是Category包含"文字"的实体，且拥有TextBlockFeature
    /// </summary>
    private TextBlockInfo GetTextBlockAt(Vector2Int pos)
    {
        var entities = GridManager.Instance.GetEntitiesAtPos(pos);
        foreach (var entity in entities)
        {
            var textFeature = entity.GetFeature<TextBlockFeature>();
            if (textFeature != null)
            {
                return new TextBlockInfo
                {
                    TextType = textFeature.TextType,
                    TextValue = textFeature.TextValue
                };
            }
        }
        return null;
    }

    /// <summary>
    /// 将文字链解析为规则
    /// 有效模式：NOUN + IS + PROPERTY / NOUN + IS + NOUN
    /// 支持链式：NOUN IS PROPERTY1 AND PROPERTY2
    /// </summary>
    private void ParseTextChainToRules(List<TextBlockInfo> chain, HashSet<Rule> rules)
    {
        if (chain.Count < 3) return;

        int i = 0;
        while (i <= chain.Count - 3)
        {
            var first = chain[i];
            var second = chain[i + 1];
            var third = chain[i + 2];

            if (first.TextType == TextType.Noun
                && second.TextType == TextType.Operator
                && second.TextValue == "IS")
            {
                if (third.TextType == TextType.Property)
                {
                    rules.Add(new Rule(first.TextValue, third.TextValue, RuleType.Property));
                    i += 3;
                }
                else if (third.TextType == TextType.Noun)
                {
                    rules.Add(new Rule(first.TextValue, third.TextValue, RuleType.Transform));
                    i += 3;
                }
                else
                {
                    i++;
                }
            }
            else
            {
                i++;
            }
        }
    }
    #endregion

    #region 规则Diff
    /// <summary>
    /// 计算新旧规则的差异
    /// </summary>
    private RuleChangeInfo ComputeRuleDiff(HashSet<Rule> oldRules, HashSet<Rule> newRules)
    {
        var added = new List<Rule>();
        var removed = new List<Rule>();

        foreach (var rule in newRules)
        {
            if (!oldRules.Contains(rule)) added.Add(rule);
        }
        foreach (var rule in oldRules)
        {
            if (!newRules.Contains(rule)) removed.Add(rule);
        }

        return new RuleChangeInfo { AddedRules = added, RemovedRules = removed };
    }
    #endregion

    #region 规则查询
    /// <summary>
    /// 查询指定名词当前拥有的所有属性
    /// 同时检查ALL规则：ALL IS X 也会为该名词赋予属性X
    /// </summary>
    public List<string> GetPropertiesOf(string noun)
    {
        var properties = new List<string>();
        foreach (var rule in activeRules)
        {
            if (rule.Type == RuleType.Property
                && (rule.Subject == noun || rule.Subject == Rule.NOUN_ALL))
                properties.Add(rule.Complement);
        }
        return properties;
    }

    /// <summary>
    /// 查询指定名词是否拥有某属性
    /// 同时检查ALL规则：ALL IS X 也算该名词拥有属性X
    /// </summary>
    public bool HasProperty(string noun, string property)
    {
        foreach (var rule in activeRules)
        {
            if (rule.Type == RuleType.Property
                && rule.Complement == property
                && (rule.Subject == noun || rule.Subject == Rule.NOUN_ALL))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 查询指定名词的变换目标
    /// 同时检查ALL规则：ALL IS X 也算该名词的变换目标
    /// </summary>
    public List<string> GetTransformTargets(string noun)
    {
        var targets = new List<string>();
        foreach (var rule in activeRules)
        {
            if (rule.Type == RuleType.Transform
                && (rule.Subject == noun || rule.Subject == Rule.NOUN_ALL))
                targets.Add(rule.Complement);
        }
        return targets;
    }

    /// <summary>
    /// 获取所有当前生效规则
    /// </summary>
    public HashSet<Rule> GetActiveRules() => new HashSet<Rule>(activeRules);
    #endregion

    #region 清理
    /// <summary>
    /// 清空所有规则
    /// </summary>
    public void ClearAllRules()
    {
        activeRules.Clear();
    }
    #endregion
}

#region 辅助数据结构
/// <summary>
/// 文字块信息，用于规则扫描时的中间表示
/// </summary>
public class TextBlockInfo
{
    /// <summary>文字类型</summary>
    public TextType TextType;
    /// <summary>文字值（如"BABA"、"YOU"、"IS"）</summary>
    public string TextValue;
}

/// <summary>
/// 文字类型枚举
/// </summary>
public enum TextType
{
    /// <summary>名词文字（BABA、ROCK、WALL等）</summary>
    Noun,
    /// <summary>连接词文字（IS、AND等）</summary>
    Operator,
    /// <summary>属性文字（YOU、STOP、PUSH、WIN、DEFEAT、HOT、MELT、SINK、OPEN、SHUT、MOVE等）</summary>
    Property,
}

/// <summary>
/// 规则变更信息
/// </summary>
public class RuleChangeInfo
{
    /// <summary>新增的规则</summary>
    public List<Rule> AddedRules = new List<Rule>();
    /// <summary>移除的规则</summary>
    public List<Rule> RemovedRules = new List<Rule>();
    /// <summary>是否有变化</summary>
    public bool HasChange => AddedRules.Count > 0 || RemovedRules.Count > 0;
}
#endregion
