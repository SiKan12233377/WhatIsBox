using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 规则引擎，负责扫描棋盘上的文字链、解析规则、增量比对、规则变更通知
/// 
/// Baba Is You的规则由棋盘上的文字块组成：
/// - 名词文字（如TEXT_BABA、TEXT_ROCK）
/// - 连接词文字（如TEXT_IS、TEXT_AND、TEXT_NOT）
/// - 属性文字（如TEXT_YOU、TEXT_STOP、TEXT_PUSH）
/// 
/// 连接词分类：
/// - 谓语连接词(Predicate)：IS、HAS、MAKE — 构成 A [PRED] B 规则骨架
/// - 条件连接词(Condition)：ON、NEAR、FACING、BESIDE、ABOVE、BELOW — 构成 A [COND] B IS C 条件规则
/// - 修饰连接词(Modifier)：AND（并列）、NOT（否定）— 不独立构成规则，修饰名词或补语
/// 
/// 扫描方式：横向从左到右、纵向从下到上，连续的文字链构成规则
/// </summary>
public class RuleEngine : ManagerBase<RuleEngine>
{
    #region 当前生效规则
    /// <summary>当前生效的规则集合</summary>
    private HashSet<Rule> activeRules = new HashSet<Rule>();
    /// <summary>规则变更事件</summary>
    public static event Action<RuleChangeInfo> OnRuleChanged;
    #endregion

    #region 调试信息
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("生效规则数")]
    public int DebugActiveRuleCount => activeRules.Count;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("当前生效规则")]
    public List<string> DebugActiveRules
    {
        get
        {
            var list = new List<string>();
            foreach (var rule in activeRules) list.Add(rule.ToString());
            return list;
        }
    }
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

    #region 文字链解析核心
    /// <summary>
    /// 将文字链解析为规则（委托给TextBlockParseTools共享方法）
    /// </summary>
    private void ParseTextChainToRules(List<TextBlockInfo> chain, HashSet<Rule> rules)
    {
        TextBlockParseTools.ParseTextChainToRules(chain, rules);
    }
    #endregion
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
    /// 查询指定名词当前拥有的所有属性（排除被NOT否定的属性）
    /// 同时检查ALL规则：ALL IS X 也会为该名词赋予属性X
    /// </summary>
    public List<string> GetPropertiesOf(string noun)
    {
        var properties = new List<string>();
        var negatedProps = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Property) continue;
            if (rule.Subject != noun && rule.Subject != Rule.NOUN_ALL) continue;

            if (rule.IsNegated)
                negatedProps.Add(rule.Complement);
            else
                properties.Add(rule.Complement);
        }

        // 移除被否定的属性
        properties.RemoveAll(p => negatedProps.Contains(p));
        return properties;
    }

    /// <summary>
    /// 查询指定名词是否拥有某属性（考虑NOT否定）
    /// 同时检查ALL规则：ALL IS X 也算该名词拥有属性X
    /// </summary>
    public bool HasProperty(string noun, string property)
    {
        bool hasPositive = false;
        bool hasNegative = false;

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Property) continue;
            if (rule.Complement != property) continue;
            if (rule.Subject != noun && rule.Subject != Rule.NOUN_ALL) continue;

            if (rule.IsNegated)
                hasNegative = true;
            else
                hasPositive = true;
        }

        // 有肯定且没有被否定才返回true
        return hasPositive && !hasNegative;
    }

    /// <summary>
    /// 查询指定名词的变换目标（排除被NOT否定的变换）
    /// 同时检查ALL规则：ALL IS X 也算该名词的变换目标
    /// </summary>
    public List<string> GetTransformTargets(string noun)
    {
        var targets = new List<string>();
        var negatedTargets = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Transform) continue;
            if (rule.Subject != noun && rule.Subject != Rule.NOUN_ALL) continue;

            if (rule.IsNegated)
                negatedTargets.Add(rule.Complement);
            else
                targets.Add(rule.Complement);
        }

        targets.RemoveAll(t => negatedTargets.Contains(t));
        return targets;
    }

    /// <summary>
    /// 查询指定名词的HAS目标（如 BABA HAS ROCK → BABA被销毁时生成ROCK）
    /// 排除被NOT否定的HAS规则，同时检查ALL规则
    /// </summary>
    public List<string> GetHasTargets(string noun)
    {
        var targets = new List<string>();
        var negatedTargets = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Has) continue;
            if (rule.Subject != noun && rule.Subject != Rule.NOUN_ALL) continue;

            if (rule.IsNegated)
                negatedTargets.Add(rule.Complement);
            else
                targets.Add(rule.Complement);
        }

        targets.RemoveAll(t => negatedTargets.Contains(t));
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
