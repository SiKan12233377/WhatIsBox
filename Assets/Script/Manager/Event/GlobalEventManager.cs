using System.Collections.Generic;
using UnityEngine;

public class UnityTimeEventManager : ManagerBase<UnityTimeEventManager>
{
    #region 关卡加载前事件

    #endregion
    #region 时间
    // Update和FixedUpdate事件
    void Update()
    {
        for (int index = updates.Count - 1; index >= 0; index--)
        {
            IUpdate item = updates[index];
            item.Tick();
        }
    }
    void FixedUpdate()
    {
        for (int index = fixedUpdates.Count - 1; index >= 0; index--)
        {
            IFixedUpdatable item = fixedUpdates[index];
            item.FixedTick();
        }
    }

    #region Update控制器
    private static List<IUpdate> updates = new();
    private static List<IFixedUpdatable> fixedUpdates = new();
    public static void UpdateRegister(object obj)
    {
        if (obj is IUpdate u) updates.Add(u);
        if (obj is IFixedUpdatable f) fixedUpdates.Add(f);
    }
    public static void UnUpdateregister(object obj)
    {
        if (obj is IUpdate u) updates.Remove(u);
        if (obj is IFixedUpdatable f) fixedUpdates.Remove(f);
    }
    #endregion

    #endregion
}
