using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace EventCenter.Base
{
    /// <summary>
    /// 事件流中心，组件可以放心往上挂。
    /// 从流中监听并不关心流的发起者存不存在，不用防御式编程了
    /// 发起和接收方都不需要知道对方是否存在了
    /// </summary>
    public class EventCenter
    {
        // 核心字典，Type = Enum类型，BaseEvent[] = 对应事件数组
        private readonly Dictionary<Type, BaseEvent[]> mEventDict = new();

        #region AddListener

        // 0 参数
        public Action AddListener(Enum eventName, Action action)
        {
            var evt = GetOrCreateEvent<CoreEvent>(eventName);
            evt += action;
            return action;
        }

        // 1 参数
        public Action<T> AddListener<T>(Enum eventName, Action<T> action)
        {
            var evt = GetOrCreateEvent<CoreEvent<T>>(eventName);
            evt += action;
            return action;
        }

        // 2 参数
        public Action<T1, T2> AddListener<T1, T2>(Enum eventName, Action<T1, T2> action)
        {
            var evt = GetOrCreateEvent<CoreEvent<T1, T2>>(eventName);
            evt += action;
            return action;
        }

        // 3 参数
        public Action<T1, T2, T3> AddListener<T1, T2, T3>(Enum eventName, Action<T1, T2, T3> action)
        {
            var evt = GetOrCreateEvent<CoreEvent<T1, T2, T3>>(eventName);
            evt += action;
            return action;
        }

        // 4 参数
        public Action<T1, T2, T3, T4> AddListener<T1, T2, T3, T4>(Enum eventName, Action<T1, T2, T3, T4> action)
        {
            var evt = GetOrCreateEvent<CoreEvent<T1, T2, T3, T4>>(eventName);
            evt += action;
            return action;
        }

        #endregion

        #region RemoveListener

        public Action RemoveListener(Enum eventName, Action action)
        {
            var evt = GetEvent<CoreEvent>(eventName);
            if (evt != null) evt -= action;
            return action;
        }

        public Action<T> RemoveListener<T>(Enum eventName, Action<T> action)
        {
            var evt = GetEvent<CoreEvent<T>>(eventName);
            if (evt != null) evt -= action;
            return action;
        }

        public Action<T1, T2> RemoveListener<T1, T2>(Enum eventName, Action<T1, T2> action)
        {
            var evt = GetEvent<CoreEvent<T1, T2>>(eventName);
            if (evt != null) evt -= action;
            return action;
        }

        public Action<T1, T2, T3> RemoveListener<T1, T2, T3>(Enum eventName, Action<T1, T2, T3> action)
        {
            var evt = GetEvent<CoreEvent<T1, T2, T3>>(eventName);
            if (evt != null) evt -= action;
            return action;
        }

        public Action<T1, T2, T3, T4> RemoveListener<T1, T2, T3, T4>(Enum eventName, Action<T1, T2, T3, T4> action)
        {
            var evt = GetEvent<CoreEvent<T1, T2, T3, T4>>(eventName);
            if (evt != null) evt -= action;
            return action;
        }

        #endregion

        #region RemoveAll

        public void RemoveAllListener(Enum eventName)
        {
            Type type = eventName.GetType();
            if (mEventDict.TryGetValue(type, out var arr))
            {
                arr[EnumToInt(eventName)]?.RemoveAllListener();
            }
        }

        #endregion

        #region Dispatch

        public void Dispatch(Enum eventName)
        {
            GetEvent<CoreEvent>(eventName)?.Invoke();
        }

        public void Dispatch<T>(Enum eventName, T arg)
        {
            GetEvent<CoreEvent<T>>(eventName)?.Invoke(arg);
        }

        public void Dispatch<T1, T2>(Enum eventName, T1 arg1, T2 arg2)
        {
            GetEvent<CoreEvent<T1, T2>>(eventName)?.Invoke(arg1, arg2);
        }

        public void Dispatch<T1, T2, T3>(Enum eventName, T1 arg1, T2 arg2, T3 arg3)
        {
            GetEvent<CoreEvent<T1, T2, T3>>(eventName)?.Invoke(arg1, arg2, arg3);
        }

        public void Dispatch<T1, T2, T3, T4>(Enum eventName, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            GetEvent<CoreEvent<T1, T2, T3, T4>>(eventName)?.Invoke(arg1, arg2, arg3, arg4);
        }

        #endregion

        #region Internal Helpers

        private TEvent GetOrCreateEvent<TEvent>(Enum eventName) where TEvent : BaseEvent, new()
        {
            Type type = eventName.GetType();
            int index = EnumToInt(eventName);

            if (!mEventDict.TryGetValue(type, out var arr))
            {
                int count = Enum.GetValues(type).Length;
                arr = new BaseEvent[count];
                mEventDict[type] = arr; // 修复：将新创建的数组添加到字典中
            }

            if (arr[index] == null)
                arr[index] = new TEvent();
            TEvent ans = arr[index] as TEvent;

            if (ans == null) Debug.LogError($"{eventName}事件检测失败：{type}.{index},存在定义函数入参错误：{arr[index]}");
            return ans;
        }

        private TEvent GetEvent<TEvent>(Enum eventName) where TEvent : BaseEvent
        {
            Type type = eventName.GetType();
            if (mEventDict.TryGetValue(type, out var arr))
            {
                return arr[EnumToInt(eventName)] as TEvent;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int EnumToInt(Enum value)
        {
            return Convert.ToInt32(value);
        }

        #endregion
    }
}
