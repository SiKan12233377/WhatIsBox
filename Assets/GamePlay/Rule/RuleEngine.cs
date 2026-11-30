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
    /// <summary>当前参与构成生效规则的网格坐标集合（用于文字块高亮/变暗表现）</summary>
    private HashSet<Vector2Int> activeRulePositions = new HashSet<Vector2Int>();
    /// <summary>规则变更事件</summary>
    public static event Action<RuleChangeInfo> OnRuleChanged;
    /// <summary>生效规则格子刷新事件（每次扫描后触发，供视觉系统刷新文字块亮度）</summary>
    public static event Action<HashSet<Vector2Int>> OnActiveRulePositionsUpdated;
    /// <summary>防止WORD固定点迭代无限循环的最大扫描轮次</summary>
    private const int MAX_SCAN_ITERATIONS = 4;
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
    /// 支持WORD特性的固定点迭代：若本轮新增或移除了WORD规则，则自动再扫描直到规则稳定
    /// </summary>
    public void ScanAndApplyAllRules()
    {
        for (int iter = 0; iter < MAX_SCAN_ITERATIONS; iter++)
        {
            var newPositions = new HashSet<Vector2Int>();
            var newRules = ScanAllRules(newPositions);
            var changeInfo = ComputeRuleDiff(activeRules, newRules);
            activeRules = newRules;
            activeRulePositions = newPositions;

            if (changeInfo.HasChange)
            {
                OnRuleChanged?.Invoke(changeInfo);
                EventCenter.GlobalEventManager.Dispatch(MapEventType.RuleChanged, changeInfo);

                // 如果WORD规则发生变化（例如新增或取消了 ROCK IS WORD），需要再次扫描以让物理实体参与或退出文字链
                if (HasWordRuleChange(changeInfo))
                {
                    continue;
                }
            }
            break;
        }

        OnActiveRulePositionsUpdated?.Invoke(activeRulePositions);
    }

    /// <summary>
    /// 检查规则变更中是否涉及WORD特性
    /// </summary>
    private static bool HasWordRuleChange(RuleChangeInfo changeInfo)
    {
        foreach (var r in changeInfo.AddedRules)
        {
            if (r.Complement == "WORD") return true;
        }
        foreach (var r in changeInfo.RemovedRules)
        {
            if (r.Complement == "WORD") return true;
        }
        return false;
    }

    /// <summary>
    /// 移动后重新扫描规则（增量更新）
    /// </summary>
    public void RescanRules()
    {
        ScanAndApplyAllRules();
    }

    /// <summary>
    /// 扫描全图所有规则，同时收集参与构成生效规则的坐标集合
    /// 优化：只从每条连续文字链的起点（左端或顶端）开始扫描
    /// </summary>
    private HashSet<Rule> ScanAllRules(HashSet<Vector2Int> matchedPositions)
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
                if (GetTextBlockAt(pos) == null) continue;

                // 仅当左侧无文字块时作为横向链起点
                if (x == 0 || GetTextBlockAt(new Vector2Int(x - 1, y)) == null)
                {
                    ScanHorizontal(pos, rules, matchedPositions);
                }

                // 仅当上方无文字块时作为纵向链起点
                if (y == h - 1 || GetTextBlockAt(new Vector2Int(x, y + 1)) == null)
                {
                    ScanVertical(pos, rules, matchedPositions);
                }
            }
        }
        return rules;
    }

    /// <summary>
    /// 从指定位置向右扫描横向规则（左→右）
    /// </summary>
    private void ScanHorizontal(Vector2Int startPos, HashSet<Rule> rules, HashSet<Vector2Int> matchedPositions)
    {
        var textChain = new List<TextBlockInfo>();
        var posChain = new List<Vector2Int>();
        int x = startPos.x;
        int maxLen = GridManager.Instance.MapWidth;

        while (x < maxLen)
        {
            var pos = new Vector2Int(x, startPos.y);
            var textBlock = GetTextBlockAt(pos);
            if (textBlock == null) break;
            textChain.Add(textBlock);
            posChain.Add(pos);
            x++;
        }

        ParseTextChainToRules(textChain, posChain, rules, matchedPositions);
    }

    /// <summary>
    /// 从指定位置向下扫描纵向规则（上→下）
    /// </summary>
    private void ScanVertical(Vector2Int startPos, HashSet<Rule> rules, HashSet<Vector2Int> matchedPositions)
    {
        var textChain = new List<TextBlockInfo>();
        var posChain = new List<Vector2Int>();
        int y = startPos.y;

        while (y >= 0)
        {
            var pos = new Vector2Int(startPos.x, y);
            var textBlock = GetTextBlockAt(pos);
            if (textBlock == null) break;
            textChain.Add(textBlock);
            posChain.Add(pos);
            y--;
        }

        ParseTextChainToRules(textChain, posChain, rules, matchedPositions);
    }

    /// <summary>
    /// 获取指定坐标上的文字块信息
    /// 优先级：
    /// 1. 拥有TextBlockFeature的标准文字块实体
    /// 2. 拥有Feature_Word特性的普通实体（视为对应名词的文字块，如 ROCK IS WORD 让ROCK实体充当TEXT_ROCK）
    /// </summary>
    private TextBlockInfo GetTextBlockAt(Vector2Int pos)
    {
        var entities = GridManager.Instance.GetEntitiesAtPos(pos);
        EmptyEntityBase wordEntity = null;

        foreach (var entity in entities)
        {
            if (entity == null) continue;
            var textFeature = entity.GetFeature<TextBlockFeature>();
            if (textFeature != null)
            {
                return new TextBlockInfo
                {
                    TextType = textFeature.TextType,
                    TextValue = textFeature.TextValue
                };
            }
            if (wordEntity == null && entity.GetFeature<Feature_Word>() != null)
            {
                wordEntity = entity;
            }
        }

        if (wordEntity != null)
        {
            string noun = RuleApplier.GetEntityNoun(wordEntity);
            if (!string.IsNullOrEmpty(noun))
            {
                return new TextBlockInfo
                {
                    TextType = TextType.Noun,
                    TextValue = noun.ToUpperInvariant()
                };
            }
        }

        return null;
    }

    #region 文字链解析核心
    /// <summary>
    /// 将文字链解析为规则（委托给TextBlockParseTools共享方法，同时记录生效格子坐标）
    /// </summary>
    private void ParseTextChainToRules(List<TextBlockInfo> chain, List<Vector2Int> posChain,
        HashSet<Rule> rules, HashSet<Vector2Int> matchedPositions)
    {
        var matchedIndices = matchedPositions != null ? new HashSet<int>() : null;
        TextBlockParseTools.ParseTextChainToRulesWithSpans(chain, rules, matchedIndices);
        if (matchedIndices != null && matchedPositions != null)
        {
            foreach (int idx in matchedIndices)
            {
                if (idx >= 0 && idx < posChain.Count)
                {
                    matchedPositions.Add(posChain[idx]);
                }
            }
        }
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
    /// 判断指定规则的主语是否匹配目标名词
    /// ALL匹配所有非TEXT的实体名词，TEXT只匹配TEXT
    /// </summary>
    public static bool SubjectMatchesNoun(string ruleSubject, string noun)
    {
        if (ruleSubject == noun) return true;
        if (ruleSubject == Rule.NOUN_ALL && noun != Rule.NOUN_TEXT) return true;
        return false;
    }

    /// <summary>
    /// 查询指定名词当前拥有的所有属性（排除被NOT否定的属性）
    /// 同时检查ALL规则：ALL IS X 也会为该名词赋予属性X（TEXT除外）
    /// </summary>
    public List<string> GetPropertiesOf(string noun)
    {
        var properties = new HashSet<string>();
        var negatedProps = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Property) continue;
            if (!SubjectMatchesNoun(rule.Subject, noun)) continue;

            if (rule.IsNegated)
                negatedProps.Add(rule.Complement);
            else
                properties.Add(rule.Complement);
        }

        properties.ExceptWith(negatedProps);
        return new List<string>(properties);
    }

    /// <summary>
    /// 查询指定名词是否拥有某属性（考虑NOT否定）
    /// 同时检查ALL规则：ALL IS X 也算该名词拥有属性X（TEXT除外）
    /// </summary>
    public bool HasProperty(string noun, string property)
    {
        bool hasPositive = false;
        bool hasNegative = false;

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Property) continue;
            if (rule.Complement != property) continue;
            if (!SubjectMatchesNoun(rule.Subject, noun)) continue;

            if (rule.IsNegated)
                hasNegative = true;
            else
                hasPositive = true;
        }

        // 有肯定且没有被否定才返回true
        return hasPositive && !hasNegative;
    }

    /// <summary>
    /// 查询指定名词是否被自身变换锁定（例如 BABA IS BABA 防止 BABA 被变换为其他实体）
    /// </summary>
    public bool HasTransformLock(string noun)
    {
        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Transform) continue;
            if (rule.IsNegated) continue;
            if (rule.Subject == noun && rule.Complement == noun)
                return true;
        }
        return false;
    }

    /// <summary>
    /// 查询指定名词的变换目标（排除被NOT否定的变换、排除自身锁定和自变换）
    /// 同时检查ALL规则：ALL IS X 也算该名词的变换目标
    /// </summary>
    public List<string> GetTransformTargets(string noun)
    {
        // X IS X 锁定自身，阻止任何其他变换（经典Baba Is You机制）
        if (HasTransformLock(noun)) return new List<string>();

        var targets = new List<string>();
        var negatedTargets = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Transform) continue;
            if (!SubjectMatchesNoun(rule.Subject, noun)) continue;

            if (rule.IsNegated)
            {
                negatedTargets.Add(rule.Complement);
            }
            else if (rule.Complement != noun && !targets.Contains(rule.Complement))
            {
                targets.Add(rule.Complement);
            }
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
            if (!SubjectMatchesNoun(rule.Subject, noun)) continue;

            if (rule.IsNegated)
                negatedTargets.Add(rule.Complement);
            else if (!targets.Contains(rule.Complement))
                targets.Add(rule.Complement);
        }

        targets.RemoveAll(t => negatedTargets.Contains(t));
        return targets;
    }

    /// <summary>
    /// 查询指定名词的MAKE目标（如 BABA MAKE ROCK → 每回合在BABA位置生成ROCK）
    /// 排除被NOT否定的MAKE规则，同时检查ALL规则
    /// </summary>
    public List<string> GetMakeTargets(string noun)
    {
        var targets = new List<string>();
        var negatedTargets = new HashSet<string>();

        foreach (var rule in activeRules)
        {
            if (rule.Type != RuleType.Make) continue;
            if (!SubjectMatchesNoun(rule.Subject, noun)) continue;

            if (rule.IsNegated)
                negatedTargets.Add(rule.Complement);
            else if (!targets.Contains(rule.Complement))
                targets.Add(rule.Complement);
        }

        targets.RemoveAll(t => negatedTargets.Contains(t));
        return targets;
    }

    /// <summary>
    /// 获取所有当前生效的条件规则（ConditionalProperty 和 ConditionalTransform）
    /// </summary>
    public List<Rule> GetConditionalRules()
    {
        var list = new List<Rule>();
        foreach (var rule in activeRules)
        {
            if (rule.Type == RuleType.ConditionalProperty || rule.Type == RuleType.ConditionalTransform)
            {
                list.Add(rule);
            }
        }
        return list;
    }

    /// <summary>
    /// 判断指定格子是否正参与构成至少一条生效规则
    /// </summary>
    public bool IsPositionInActiveRule(Vector2Int pos) => activeRulePositions.Contains(pos);

    /// <summary>
    /// 获取当前所有参与构成生效规则的格子坐标
    /// </summary>
    public HashSet<Vector2Int> GetActiveRulePositions() => new HashSet<Vector2Int>(activeRulePositions);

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
        activeRulePositions.Clear();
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
