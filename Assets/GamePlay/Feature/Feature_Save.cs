using UnityEngine;

/// <summary>
/// 存档特性：此特性无实际游戏逻辑
/// 存档功能是时刻生效的，此对象只是为了提示玩家游戏有存档功能
/// 规则 "X IS SAVE" 会让X类型的实体获得此特性
/// </summary>
public class Feature_Save : EntityRulePropertyFeature
{
    #region 初始化
    public override string GetDisplayName() => "SAVE: 存档提示（无实际逻辑，只是提醒玩家游戏有存档功能）";
    #endregion
}
