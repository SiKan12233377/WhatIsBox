using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// 文字链规则解析器单元测试（TextBlockParseTools）
/// </summary>
public class RuleParserTests
{
    private static TextBlockInfo N(string v) => new TextBlockInfo { TextType = TextType.Noun, TextValue = v };
    private static TextBlockInfo O(string v) => new TextBlockInfo { TextType = TextType.Operator, TextValue = v };
    private static TextBlockInfo P(string v) => new TextBlockInfo { TextType = TextType.Property, TextValue = v };

    [Test]
    public void ParseBasicPropertyAndTransformRules()
    {
        var rules = new HashSet<Rule>();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("BABA"), O("IS"), P("YOU") }, rules);
        Assert.IsTrue(rules.Contains(new Rule("BABA", "YOU", RuleType.Property)));

        rules.Clear();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("ROCK"), O("IS"), N("FLAG") }, rules);
        Assert.IsTrue(rules.Contains(new Rule("ROCK", "FLAG", RuleType.Transform)));
    }

    [Test]
    public void ParseAndCartesianExpansion()
    {
        var rules = new HashSet<Rule>();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo>
        {
            N("BABA"), O("AND"), N("KEKE"), O("IS"), P("YOU"), O("AND"), P("WIN")
        }, rules);

        Assert.AreEqual(4, rules.Count);
        Assert.IsTrue(rules.Contains(new Rule("BABA", "YOU", RuleType.Property)));
        Assert.IsTrue(rules.Contains(new Rule("BABA", "WIN", RuleType.Property)));
        Assert.IsTrue(rules.Contains(new Rule("KEKE", "YOU", RuleType.Property)));
        Assert.IsTrue(rules.Contains(new Rule("KEKE", "WIN", RuleType.Property)));
    }

    [Test]
    public void ParseNotAndDoubleNotRules()
    {
        var rules = new HashSet<Rule>();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("LAVA"), O("IS"), O("NOT"), P("HOT") }, rules);
        Assert.IsTrue(rules.Contains(new Rule("LAVA", "HOT", RuleType.Property, isNegated: true)));

        rules.Clear();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("LAVA"), O("IS"), O("NOT"), O("NOT"), P("HOT") }, rules);
        Assert.IsTrue(rules.Contains(new Rule("LAVA", "HOT", RuleType.Property, isNegated: false)));
    }

    [Test]
    public void ParseConditionalAndHasMakeRules()
    {
        var rules = new HashSet<Rule>();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo>
        {
            N("ROCK"), O("ON"), N("GRASS"), O("IS"), P("WIN")
        }, rules);
        Assert.IsTrue(rules.Contains(new Rule("ROCK", "WIN", RuleType.ConditionalProperty, false, "ON", "GRASS")));

        rules.Clear();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo>
        {
            N("BABA"), O("FACING"), N("WALL"), O("IS"), N("FLAG")
        }, rules);
        Assert.IsTrue(rules.Contains(new Rule("BABA", "FLAG", RuleType.ConditionalTransform, false, "FACING", "WALL")));

        rules.Clear();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("KEKE"), O("MAKE"), N("ROCK") }, rules);
        Assert.IsTrue(rules.Contains(new Rule("KEKE", "ROCK", RuleType.Make)));

        // MAKE / HAS 不应接受属性词作为补语
        rules.Clear();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("KEKE"), O("MAKE"), P("WIN") }, rules);
        Assert.AreEqual(0, rules.Count);
    }

    [Test]
    public void ParseSpansExcludeUnusedLeadingAndDanglingBlocks()
    {
        var chain = new List<TextBlockInfo> { N("ROCK"), N("BABA"), O("IS"), P("YOU"), O("AND") };
        var rules = new HashSet<Rule>();
        var spans = new HashSet<int>();

        TextBlockParseTools.ParseTextChainToRulesWithSpans(chain, rules, spans);

        Assert.AreEqual(1, rules.Count);
        Assert.IsFalse(spans.Contains(0), "未参与规则的前导ROCK不应高亮");
        Assert.IsTrue(spans.Contains(1));
        Assert.IsTrue(spans.Contains(2));
        Assert.IsTrue(spans.Contains(3));
        Assert.IsFalse(spans.Contains(4), "末尾悬空的AND不应高亮");
    }

    [Test]
    public void IncompleteConditionIsRejected()
    {
        var rules = new HashSet<Rule>();
        TextBlockParseTools.ParseTextChainToRules(new List<TextBlockInfo> { N("BABA"), O("ON"), O("IS"), P("WIN") }, rules);
        Assert.AreEqual(0, rules.Count);
    }
}
