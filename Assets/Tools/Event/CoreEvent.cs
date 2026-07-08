using System.Collections.Generic;
using System;

namespace EventCenter.Base
{
    /// <summary>
    /// 核心事件(无参数)
    /// </summary>
    public class CoreEvent : BaseEvent
    {
        public static CoreEvent operator +(CoreEvent p1, Action p2)
        {
            p1.AddListener(p2);
            return p1;
        }

        public static CoreEvent operator -(CoreEvent p1, Action p2)
        {
            p1.RemoveListener(p2);
            return p1;
        }

        public void AddListener(Action a, int callCount = -1)
        {
            base.AddListener(a, callCount);
        }

        public void RemoveListener(Action a)
        {
            base.RemoveListener(a);
        }
    }

    /// <summary>
    /// 核心事件(单参数)
    /// </summary>
    public class CoreEvent<T> : BaseEvent
    {
        public static CoreEvent<T> operator +(CoreEvent<T> p1, Action<T> p2)
        {
            p1.AddListener(p2);
            return p1;
        }

        public static CoreEvent<T> operator -(CoreEvent<T> p1, Action<T> p2)
        {
            p1.RemoveListener(p2);
            return p1;
        }

        public void AddListener(Action<T> a, int callCount = -1)
        {
            base.AddListener(a, callCount);
        }

        public void RemoveListener(Action<T> a)
        {
            base.RemoveListener(a);
        }

        public void Invoke(T t)
        {
            ClearEvent();
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];
                if (!eventData.IsNull())
                {
                    (eventData.CallFunc as Action<T>)?.Invoke(t);
                    eventData.ReduceLeftCallCount();
                }
            }
        }
    }

    /// <summary>
    /// 核心事件(双参数)
    /// </summary>
    public class CoreEvent<T1, T2> : BaseEvent
    {
        public static CoreEvent<T1, T2> operator +(CoreEvent<T1, T2> p1, Action<T1, T2> p2)
        {
            p1.AddListener(p2);
            return p1;
        }

        public static CoreEvent<T1, T2> operator -(CoreEvent<T1, T2> p1, Action<T1, T2> p2)
        {
            p1.RemoveListener(p2);
            return p1;
        }

        public void AddListener(Action<T1, T2> a, int callCount = -1)
        {
            base.AddListener(a, callCount);
        }

        public void RemoveListener(Action<T1, T2> a)
        {
            base.RemoveListener(a);
        }

        public void Invoke(T1 t1, T2 t2)
        {
            ClearEvent();
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];
                if (!eventData.IsNull())
                {
                    (eventData.CallFunc as Action<T1, T2>)?.Invoke(t1, t2);
                    eventData.ReduceLeftCallCount();
                }
            }
        }
    }

    /// <summary>
    /// 核心事件(三参数)
    /// </summary>
    public class CoreEvent<T1, T2, T3> : BaseEvent
    {
        public static CoreEvent<T1, T2, T3> operator +(CoreEvent<T1, T2, T3> p1, Action<T1, T2, T3> p2)
        {
            p1.AddListener(p2);
            return p1;
        }

        public static CoreEvent<T1, T2, T3> operator -(CoreEvent<T1, T2, T3> p1, Action<T1, T2, T3> p2)
        {
            p1.RemoveListener(p2);
            return p1;
        }

        public void AddListener(Action<T1, T2, T3> a, int callCount = -1)
        {
            base.AddListener(a, callCount);
        }

        public void RemoveListener(Action<T1, T2, T3> a)
        {
            base.RemoveListener(a);
        }

        public void Invoke(T1 t1, T2 t2, T3 t3)
        {
            ClearEvent();
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];
                if (!eventData.IsNull())
                {
                    (eventData.CallFunc as Action<T1, T2, T3>)?.Invoke(t1, t2, t3);
                    eventData.ReduceLeftCallCount();
                }
            }
        }
    }

    /// <summary>
    /// 核心事件(四参数)
    /// </summary>
    public class CoreEvent<T1, T2, T3, T4> : BaseEvent
    {
        public static CoreEvent<T1, T2, T3, T4> operator +(CoreEvent<T1, T2, T3, T4> p1, Action<T1, T2, T3, T4> p2)
        {
            p1.AddListener(p2);
            return p1;
        }

        public static CoreEvent<T1, T2, T3, T4> operator -(CoreEvent<T1, T2, T3, T4> p1, Action<T1, T2, T3, T4> p2)
        {
            p1.RemoveListener(p2);
            return p1;
        }

        public void AddListener(Action<T1, T2, T3, T4> a, int callCount = -1)
        {
            base.AddListener(a, callCount);
        }

        public void RemoveListener(Action<T1, T2, T3, T4> a)
        {
            base.RemoveListener(a);
        }

        public void Invoke(T1 t1, T2 t2, T3 t3, T4 t4)
        {
            ClearEvent();
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];
                if (!eventData.IsNull())
                {
                    (eventData.CallFunc as Action<T1, T2, T3, T4>)?.Invoke(t1, t2, t3, t4);
                    eventData.ReduceLeftCallCount();
                }
            }
        }
    }

    public class CoreEventTable<TEvent> where TEvent : BaseEvent, new()
    {
        private Dictionary<string, TEvent> mMapEvents;

        /// <summary>
        /// 获取Type所指定的ModuleEvent（它其实是一个EventTable）
        /// 如果不存在，则实例化一个
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public TEvent GetEvent(string type)
        {
            if (mMapEvents == null)
            {
                mMapEvents = new Dictionary<string, TEvent>();
            }

            if (!mMapEvents.ContainsKey(type))
            {
                mMapEvents.Add(type, new TEvent());
            }

            return mMapEvents[type] as TEvent;
        }

        /// <summary>
        /// 清空
        /// </summary>
        public void Clear()
        {
            if (mMapEvents != null)
            {
                foreach (var @event in mMapEvents)
                {
                    @event.Value.RemoveAllListener();
                }

                mMapEvents.Clear();
            }
        }
    }
}