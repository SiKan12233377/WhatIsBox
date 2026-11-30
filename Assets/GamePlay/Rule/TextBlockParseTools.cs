using System;
using System.Collections.Generic;

/// <summary>
/// 文字块解析工具，从EntityRoleConfig的Category中解析文字块信息
/// Category格式约定：
/// - "文字/名词/BABA" -> TextType=Noun, TextValue=BABA
/// - "文字/连接词/IS" -> TextType=Operator, TextValue=IS
/// - "文字/属性/YOU" -> TextType=Property, TextValue=YOU
/// 
/// 同时提供文字链→规则的核心解析逻辑，供RuleEngine和LevelEditorWindow共用
/// </summary>
public static class TextBlockParseTools
{
    #region 连接词分类常量
    /// <summary>谓语连接词：构成 A [PRED] B 规则骨架</summary>
    public static readonly HashSet<string> PredicateOps = new HashSet<string>
    {
        "IS", "HAS", "MAKE"
    };
    /// <summary>条件连接词：构成 A [COND] B IS C 条件规则</summary>
    public static readonly HashSet<string> ConditionOps = new HashSet<string>
    {
        "ON", "NEAR", "FACING", "BESIDE", "ABOVE", "BELOW"
    };
    /// <summary>并列修饰连接词</summary>
    public const string Op_AND = "AND";
    /// <summary>否定修饰连接词</summary>
    public const string Op_NOT = "NOT";
    #endregion

    #region EntityRoleConfig → TextBlockInfo
    /// <summary>
    /// 判断实体配置是否为文字块
    /// </summary>
    public static bool IsTextBlock(EntityRoleConfig config)
    {
        if (config == null) return false;
        foreach (var cat in config.Category)
        {
            if (cat == "文字" || cat.StartsWith("文字/")) return true;
        }
        return false;
    }

    /// <summary>
    /// 从EntityRoleConfig的Category解析文字块信息
    /// 返回null表示不是文字块或格式不正确
    /// </summary>
    public static TextBlockInfo ParseFromCategory(EntityRoleConfig config)
    {
        if (config == null) return null;
        foreach (var cat in config.Category)
        {
            if (!cat.StartsWith("文字/")) continue;
            var parts = cat.Split('/');
            if (parts.Length < 3) continue;

            TextType textType = parts[1] switch
            {
                "名词" => TextType.Noun,
                "连接词" => TextType.Operator,
                "属性" => TextType.Property,
                _ => TextType.Noun
            };
            string textValue = parts[2].ToUpperInvariant();
            return new TextBlockInfo { TextType = textType, TextValue = textValue };
        }
        return null;
    }
    #endregion

    #region 文字链 → 规则解析
    /// <summary>
    /// 将文字链解析为规则集合
    /// 
    /// 支持的模式：
    /// - 基本规则：NOUN IS PROPERTY / NOUN IS NOUN
    /// - AND并列：WALL AND ROCK IS STOP → WALL IS STOP + ROCK IS STOP
    /// - AND并列（补语侧）：BABA IS YOU AND STOP → BABA IS YOU + BABA IS STOP
    /// - NOT否定：BABA IS NOT ROCK
    /// - 条件规则：BABA ON ROCK IS YOU
    /// - HAS/MAKE：BABA HAS ROCK / BABA MAKE ROCK
    /// 
    /// 解析策略：
    /// 1. 找到谓语连接词(IS/HAS/MAKE)的位置，将文字链分为左侧(名词段)和右侧(补语段)
    /// 2. 左侧名词段：收集所有名词(AND连接)，遇到条件连接词则记录条件
    /// 3. 右侧补语段：收集所有属性/名词(AND连接)，检测NOT否定
    /// 4. 对名词列表 × 补语列表做笛卡尔展开，生成所有规则
    /// </summary>
    public static void ParseTextChainToRules(List<TextBlockInfo> chain, HashSet<Rule> rules)
    {
        ParseTextChainToRulesWithSpans(chain, rules, null);
    }

    /// <summary>
    /// 将文字链解析为规则集合，并记录参与构成有效规则的文字块下标（用于视觉高亮）
    /// </summary>
    public static void ParseTextChainToRulesWithSpans(List<TextBlockInfo> chain, HashSet<Rule> rules, HashSet<int> matchedIndices)
    {
        if (chain == null || chain.Count < 3) return;

        for (int start = 0; start <= chain.Count - 3; start++)
        {
            int consumed = ParseFromPosition(chain, start, rules);
            if (consumed > 0 && matchedIndices != null)
            {
                for (int i = start; i < start + consumed && i < chain.Count; i++)
                {
                    matchedIndices.Add(i);
                }
            }
        }
    }

    /// <summary>
    /// 将文字链解析为规则列表（List版本，供编辑器使用）
    /// </summary>
    public static void ParseTextChainToRules(List<TextBlockInfo> chain, List<Rule> rules)
    {
        if (chain == null || chain.Count < 3) return;

        var ruleSet = new HashSet<Rule>();
        for (int start = 0; start <= chain.Count - 3; start++)
        {
            ParseFromPosition(chain, start, ruleSet);
        }
        rules.AddRange(ruleSet);
    }

    /// <summary>
    /// 从指定位置开始尝试解析一条规则
    /// </summary>
    private static int ParseFromPosition(List<TextBlockInfo> chain, int start, HashSet<Rule> rules)
    {
        if (chain[start].TextType != TextType.Noun) return 0;

        var subjects = new List<string>();
        string conditionOp = null;
        string conditionNoun = null;
        int pos = start;

        // 阶段1：收集主语名词段（可能含AND并列和条件连接词）
        pos = CollectSubjectsWithConditions(chain, pos, subjects, ref conditionOp, ref conditionNoun);
        if (subjects.Count == 0) return 0;
        // 如果存在条件连接词但后面没有跟有效条件名词，则无效
        if (!string.IsNullOrEmpty(conditionOp) && string.IsNullOrEmpty(conditionNoun)) return 0;

        // 阶段2：查找谓语连接词(IS/HAS/MAKE)
        if (pos >= chain.Count) return 0;
        var predBlock = chain[pos];
        if (predBlock.TextType != TextType.Operator || !PredicateOps.Contains(predBlock.TextValue))
            return 0;

        string predicate = predBlock.TextValue;
        pos++;

        // 阶段3：收集右侧补语段（可能含NOT否定和AND并列）
        var complements = ParseComplementList(chain, ref pos);
        if (complements.Count == 0) return 0;

        // 阶段4：笛卡尔展开生成规则
        int addedCount = 0;
        foreach (var subject in subjects)
        {
            foreach (var comp in complements)
            {
                var rule = BuildRule(subject, predicate, comp, conditionOp, conditionNoun);
                if (rule != null)
                {
                    rules.Add(rule.Value);
                    addedCount++;
                }
            }
        }

        return addedCount > 0 ? pos - start : 0;
    }

    /// <summary>
    /// 收集主语名词段，支持AND并列和条件连接词
    /// 模式：NOUN [AND NOUN]* [[COND NOUN [AND NOUN]*]]
    /// </summary>
    private static int CollectSubjectsWithConditions(List<TextBlockInfo> chain, int pos,
        List<string> subjects, ref string conditionOp, ref string conditionNoun)
    {
        if (pos >= chain.Count || chain[pos].TextType != TextType.Noun) return pos;
        subjects.Add(chain[pos].TextValue);
        pos++;

        // 持续收集 AND + 名词
        while (pos + 1 < chain.Count
            && chain[pos].TextType == TextType.Operator
            && chain[pos].TextValue == Op_AND
            && chain[pos + 1].TextType == TextType.Noun)
        {
            subjects.Add(chain[pos + 1].TextValue);
            pos += 2;
        }

        // 检查是否有条件连接词
        if (pos < chain.Count
            && chain[pos].TextType == TextType.Operator
            && ConditionOps.Contains(chain[pos].TextValue))
        {
            conditionOp = chain[pos].TextValue;
            pos++;

            var condNouns = new List<string>();
            if (pos < chain.Count && chain[pos].TextType == TextType.Noun)
            {
                condNouns.Add(chain[pos].TextValue);
                pos++;

                while (pos + 1 < chain.Count
                    && chain[pos].TextType == TextType.Operator
                    && chain[pos].TextValue == Op_AND
                    && chain[pos + 1].TextType == TextType.Noun)
                {
                    condNouns.Add(chain[pos + 1].TextValue);
                    pos += 2;
                }
            }

            conditionNoun = condNouns.Count > 0 ? string.Join("+", condNouns) : null;
        }

        return pos;
    }

    /// <summary>
    /// 补语信息，包含值、是否否定、文本类型
    /// </summary>
    private struct ComplementInfo
    {
        public string Value;
        public bool IsNegated;
        public TextType TextType;
    }

    /// <summary>
    /// 解析右侧补语段
    /// 模式：[NOT] COMPLEMENT [AND [NOT] COMPLEMENT]*
    /// </summary>
    private static List<ComplementInfo> ParseComplementList(List<TextBlockInfo> chain, ref int pos)
    {
        var result = new List<ComplementInfo>();

        var first = ParseSingleComplement(chain, ref pos);
        if (first == null) return result;
        result.Add(first.Value);

        while (pos + 1 < chain.Count
            && chain[pos].TextType == TextType.Operator
            && chain[pos].TextValue == Op_AND)
        {
            int savedPos = pos;
            pos++;
            var next = ParseSingleComplement(chain, ref pos);
            if (next == null)
            {
                pos = savedPos;
                break;
            }
            result.Add(next.Value);
        }

        return result;
    }

    /// <summary>
    /// 解析单个补语（可能带NOT前缀，支持多重NOT翻转）
    /// 模式：[NOT]* PROPERTY 或 [NOT]* NOUN
    /// </summary>
    private static ComplementInfo? ParseSingleComplement(List<TextBlockInfo> chain, ref int pos)
    {
        if (pos >= chain.Count) return null;

        int savedPos = pos;
        bool negated = false;

        while (pos < chain.Count && chain[pos].TextType == TextType.Operator && chain[pos].TextValue == Op_NOT)
        {
            negated = !negated;
            pos++;
        }

        if (pos >= chain.Count)
        {
            pos = savedPos;
            return null;
        }

        var block = chain[pos];
        if (block.TextType != TextType.Property && block.TextType != TextType.Noun)
        {
            pos = savedPos;
            return null;
        }

        pos++;
        return new ComplementInfo
        {
            Value = block.TextValue,
            IsNegated = negated,
            TextType = block.TextType
        };
    }

    /// <summary>
    /// 根据谓语、补语信息构建Rule
    /// </summary>
    private static Rule? BuildRule(string subject, string predicate, ComplementInfo comp,
        string conditionOp, string conditionNoun)
    {
        RuleType type;
        bool hasCondition = !string.IsNullOrEmpty(conditionOp);

        if (predicate == "IS")
        {
            if (comp.TextType == TextType.Property)
                type = hasCondition ? RuleType.ConditionalProperty : RuleType.Property;
            else
                type = hasCondition ? RuleType.ConditionalTransform : RuleType.Transform;
        }
        else if (predicate == "HAS")
        {
            // HAS只接受名词作为补语（如 BABA HAS ROCK）
            if (comp.TextType != TextType.Noun) return null;
            type = RuleType.Has;
        }
        else if (predicate == "MAKE")
        {
            // MAKE只接受名词作为补语（如 BABA MAKE ROCK）
            if (comp.TextType != TextType.Noun) return null;
            type = RuleType.Make;
        }
        else
        {
            return null;
        }

        return new Rule(subject, comp.Value, type, comp.IsNegated, conditionOp, conditionNoun);
    }
    #endregion
}
