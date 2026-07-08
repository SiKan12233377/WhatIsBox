using System;
using UnityEngine;

/// <summary>
/// 文字块特性，标识此实体是规则文字块
/// 所有文字实体（如TEXT_BABA、TEXT_IS、TEXT_YOU）必须拥有此特性
/// </summary>
public class TextBlockFeature : Entity_FeatureBase
{
    #region 文字块数据
    /// <summary>文字类型</summary>
    public TextType TextType;
    /// <summary>文字值（如"BABA"、"YOU"、"IS"）</summary>
    public string TextValue;
    #endregion

    #region 初始化
    /// <summary>
    /// 设置文字块信息
    /// </summary>
    public void SetTextInfo(TextType textType, string textValue)
    {
        TextType = textType;
        TextValue = textValue;
    }

    public override void Initialize(EmptyEntityBase SelfThing)
    {
        base.Initialize(SelfThing);
        SelfEntity.SelfTagManger.TagSet("IsTextBlock", "1");
        SelfEntity.SelfTagManger.TagSet("TextType", TextType.ToString());
        SelfEntity.SelfTagManger.TagSet("TextValue", TextValue);
    }

    public override void DeInitialize()
    {
        if (SelfEntity != null)
        {
            SelfEntity.SelfTagManger.TagRemove("IsTextBlock");
            SelfEntity.SelfTagManger.TagRemove("TextType");
            SelfEntity.SelfTagManger.TagRemove("TextValue");
        }
        base.DeInitialize();
    }
    #endregion
}
