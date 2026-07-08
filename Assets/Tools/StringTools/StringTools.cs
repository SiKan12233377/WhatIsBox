using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

public class StringTools
{
    /// <summary>
    /// 返回输入字符串中首个在follows后的内容
    /// </summary>
    /// <param name="input"></param>
    /// <param name="follows"></param>
    /// <returns></returns>
    public static string GetContentAfterFirstStr(string input, string follows)
    {
        int colonIndex = input.IndexOf(follows);
        if (colonIndex >= 0)
        {
            return input.Substring(colonIndex + 1).Trim();
        }
        return string.Empty;
    }
    /// <summary>
    /// 返回输入字符串中首个在follows前面的内容，含有
    /// </summary>
    /// <param name="input"></param>
    /// <param name="follows"></param>
    /// <returns></returns>
    public static string GetContentBeforeFirstStr(string input, string follows)
    {
        int colonIndex = input.IndexOf(follows);
        if (colonIndex >= 0)
        {
            return input.Substring(0, colonIndex).Trim();
        }
        return string.Empty;
    }
    /// <summary>
    /// 该函数移除左括号以后的内容
    /// 用以移除(clone)(Instance)这种玩意
    /// </summary>
    /// <param name="originalName"></param>
    /// <returns></returns>
    public static string GetTrueName(string originalName)
    {
        int openParenIndex = originalName.IndexOf("(");
        if (openParenIndex != -1)
        {
            originalName = originalName.Substring(0, openParenIndex).Trim(); //这玩意后面还会有空格，Trim移除首位空格
        }
        return originalName;
    }
    /// <summary>
    /// 将数组转化成list，并且移除""和null
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    public static List<string> ToListRemoveEmpty(string[] source)
    {
        if (source == null || source.Length == 0)
        {
            return new List<string>();
        }

        List<string> result = new List<string>();
        foreach (string s in source)
        {
            if (s != null && s != "")
            {
                result.Add(s.Trim());
            }
        }
        return result;
    }


    public static List<string> ToListRemoveEmpty(string source, string s = ",")
    {
        if (source == null || source.Length == 0)
        {
            return new List<string>();
        }

        List<string> result = new List<string>();
        var arrary = source.Split(s);
        foreach (var item in arrary)
        {
            if (item != null && item != "")
            {
                result.Add(item.Trim());
            }
        }

        return result;
    }

    public static string ListToString(List<string> list, string s = ",")
    {
        if (list == null || list.Count == 0)
        {
            return "";
        }
        StringBuilder stringBuilder = new StringBuilder();
        foreach (var item in list)
        {
            stringBuilder.Append(item.ToString());
            stringBuilder.Append(s);
        }
        if (stringBuilder.Length > 1)
        {
            stringBuilder.Remove(stringBuilder.Length - 1, 1);
        }

        return stringBuilder.ToString();
    }
    public static string ListToString(List<int> list, string s = ",")
    {
        if (list == null || list.Count == 0)
        {
            return "";
        }
        StringBuilder stringBuilder = new StringBuilder();
        foreach (var item in list)
        {
            stringBuilder.Append(item.ToString());
            stringBuilder.Append(s);
        }

        if (stringBuilder.Length > 1)
        {
            stringBuilder.Remove(stringBuilder.Length - 1, 1);
        }
        return stringBuilder.ToString();
    }
    /// <summary>
    /// 清除不可见字符串，比Trim更强力
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    public static string Trim_Invisible(string input)
    {

        if (string.IsNullOrEmpty(input)) return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            // 过滤掉 Format 类字符（零宽空格、BOM、ZWJ 等）和控制字符
            if (cat == UnicodeCategory.Format || cat == UnicodeCategory.Control)
                continue;

            // 可选：如果你不想保留其它空白（比如制表符），也可以跳过 UnicodeCategory.SpaceSeparator
            sb.Append(c);
        }

        return sb.ToString().Trim(); // 保留普通空格再 Trim 一下
    }
}