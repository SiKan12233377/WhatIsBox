using EventCenter.Base;
using System;
using System.Threading;

namespace EventCenter
{
    public static partial class GlobalEventManager
    {
        private static readonly Base.EventCenter MDEventSystem = new();

        #region AddListener

        public static Action AddListener(Enum eventName, Action action)
        {
            return MDEventSystem.AddListener(eventName, action);
        }

        public static Action<T> AddListener<T>(Enum eventName, Action<T> action)
        {
            return MDEventSystem.AddListener<T>(eventName, action);
        }

        public static Action<T1, T2> AddListener<T1, T2>(Enum eventName, Action<T1, T2> action)
        {
            return MDEventSystem.AddListener<T1, T2>(eventName, action);
        }

        public static Action<T1, T2, T3> AddListener<T1, T2, T3>(Enum eventName, Action<T1, T2, T3> action)
        {
            return MDEventSystem.AddListener<T1, T2, T3>(eventName, action);
        }

        public static Action<T1, T2, T3, T4> AddListener<T1, T2, T3, T4>(Enum eventName, Action<T1, T2, T3, T4> action)
        {
            return MDEventSystem.AddListener<T1, T2, T3, T4>(eventName, action);
        }

        #endregion

        #region RemoveListener

        public static Action RemoveListener(Enum eventName, Action action)
        {
            return MDEventSystem.RemoveListener(eventName, action);
        }

        public static Action<T> RemoveListener<T>(Enum eventName, Action<T> action)
        {
            return MDEventSystem.RemoveListener<T>(eventName, action);
        }

        public static Action<T1, T2> RemoveListener<T1, T2>(Enum eventName, Action<T1, T2> action)
        {
            return MDEventSystem.RemoveListener<T1, T2>(eventName, action);
        }

        public static Action<T1, T2, T3> RemoveListener<T1, T2, T3>(Enum eventName, Action<T1, T2, T3> action)
        {
            return MDEventSystem.RemoveListener<T1, T2, T3>(eventName, action);
        }

        public static Action<T1, T2, T3, T4> RemoveListener<T1, T2, T3, T4>(Enum eventName, Action<T1, T2, T3, T4> action)
        {
            return MDEventSystem.RemoveListener<T1, T2, T3, T4>(eventName, action);
        }

        #endregion

        #region RemoveAllListener

        public static void RemoveAllListeners(Enum eventName)
        {
            MDEventSystem.RemoveAllListener(eventName);
        }

        #endregion

        #region Dispatch

        public static void Dispatch(Enum eventName)
        {
            MDEventSystem.Dispatch(eventName);
        }

        public static void Dispatch<T>(Enum eventName, T arg)
        {
            MDEventSystem.Dispatch<T>(eventName, arg);
        }

        public static void Dispatch<T1, T2>(Enum eventName, T1 arg1, T2 arg2)
        {
            MDEventSystem.Dispatch<T1, T2>(eventName, arg1, arg2);
        }

        public static void Dispatch<T1, T2, T3>(Enum eventName, T1 arg1, T2 arg2, T3 arg3)
        {
            MDEventSystem.Dispatch<T1, T2, T3>(eventName, arg1, arg2, arg3);
        }

        public static void Dispatch<T1, T2, T3, T4>(Enum eventName, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            MDEventSystem.Dispatch<T1, T2, T3, T4>(eventName, arg1, arg2, arg3, arg4);
        }

        #endregion
    }
}
