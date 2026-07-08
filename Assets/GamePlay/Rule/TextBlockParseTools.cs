using System.Collections.Generic;

/// <summary>
/// 文字块解析工具，从EntityRoleConfig的Category中解析文字块信息
/// Category格式约定：
/// - "文字/名词/BABA" -> TextType=Noun, TextValue=BABA
/// - "文字/连接词/IS" -> TextType=Operator, TextValue=IS
/// - "文字/属性/YOU" -> TextType=Property, TextValue=YOU
/// </summary>
public static class TextBlockParseTools
{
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
}
