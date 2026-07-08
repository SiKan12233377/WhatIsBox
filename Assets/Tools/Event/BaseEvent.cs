using System.Collections.Generic;
using System;

namespace EventCenter.Base
{
    /// <summary>
    /// 事件基类，定义了管理事件的数据结构，派生出不同参数数量的核心事件 
    /// </summary>
    public class BaseEvent
    {
        /// <summary>
        /// 事件块
        /// </summary>
        public class EventData
        {
            public int LeftCallCount; // 剩余调用次数
            public Delegate CallFunc; // 事件封装的委托

            public void SetNull() //清空封装的函数
            {
                CallFunc = null;
            }

            public bool IsNull()
            {
                return CallFunc == null;
            }

            /// <summary>
            /// 函数剩余调用次数衰减
            /// </summary>
            public void ReduceLeftCallCount(int reduceCount = 1)
            {
                if (LeftCallCount > 0)
                {
                    LeftCallCount -= reduceCount;
                    if (LeftCallCount < 0) //对调用次数<0情况的处理，增加鲁棒性
                    {
                        LeftCallCount = 0;
                        SetNull();
                    }
                }
                else if (LeftCallCount == 0 && !IsNull()) //调用次数耗尽时，删除事件封装的函数
                {
                    SetNull();
                }
            }
        }

        protected List<EventData> mListMethods; //激活事件块列表
        private int mRemovedCount = 0; //移除的数量

        /// <summary>
        /// 最大脏数据百分比，超过该值进行一次清理
        /// </summary>
        private const float mMaxDirty = 0.5f;

        /// <summary>
        /// 事件块对象池，用于回收利用事件块
        /// </summary>
        private Stack<EventData> mEventDataPool; //未激活的事件块对象池

        public int Count
        {
            get { return mListMethods.Count; }
        }


        public BaseEvent() //构造器
        {
            mListMethods = new List<EventData>();
            mEventDataPool = new Stack<EventData>();
        }

        /// <summary>
        /// 监听事件
        /// </summary>
        /// <param name="del">要塞进事件的委托</param>
        /// <param name="callCount">调用次数，-1 无限</param>
        protected void AddListener(Delegate del, int callCount = -1)
        {
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];

                if (!eventData.IsNull() && eventData.CallFunc == del)
                {
                    UnityEngine.Debug.LogError("事件不存在");
                    return;
                }
            }

            EventData newEventData = AllocateEventData();
            newEventData.CallFunc = del;
            if (callCount < 0 && callCount != -1)
            {
                callCount = -1;
            }

            newEventData.LeftCallCount = callCount;
            mListMethods.Add(newEventData);
        }

        /// <summary>
        /// 移除事件
        /// </summary>
        /// <param name="del"></param>
        protected void RemoveListener(Delegate del)
        {
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];
                if (!eventData.IsNull() && eventData.CallFunc == del)
                {
                    eventData.SetNull(); //置空，该位置依然保留，尚未丢回闲置对象池，在clear中攒够了才一次性丢回去
                    mRemovedCount++; //记录被移除的事件数量
                }
            }
        }

        /// <summary>
        /// 移除所有事件
        /// </summary>
        public void RemoveAllListener()
        {
            if (mListMethods.Count > 0)
            {
                for (int i = 0; i < mListMethods.Count; i++)
                {
                    RecoveryEventData(mListMethods[i]);
                }

                mListMethods.Clear();
            }
        }

        /// <summary>
        /// 清空事件，当脏数据超过限额时，移除空的数据
        /// </summary>
        protected void ClearEvent()
        {
            if (mListMethods.Count == 0 || mRemovedCount / mListMethods.Count < mMaxDirty)
            {
                //激活池对象数为0  或   mRemovedCount:被移除的事件数量的记录 / 激活数量 < 最大脏数据比例
                return; //未达到脏数据限额，不操作
            }

            int count = mListMethods.Count - 1;
            for (int i = count - 1; i >= 0; i--)
            {
                EventData eventData = mListMethods[i];
                if (eventData.IsNull())
                {
                    RecoveryEventData(eventData); //事件块清空，丢进闲置池
                    mListMethods.RemoveAt(i); //真正将该位置移除
                }
            }

            mRemovedCount = 0; //清空后记录归零,重新开始攒
        }

        /// <summary>
        /// 调用
        /// </summary>
        public void Invoke()
        {
            ClearEvent();
            int count = mListMethods.Count;
            for (int i = 0; i < count; i++)
            {
                EventData eventData = mListMethods[i];
                if (!eventData.IsNull())
                {
                    (eventData.CallFunc as Action)?.Invoke();
                    eventData.ReduceLeftCallCount();
                }
            }
        }

        /// <summary>
        /// 从闲置池分配事件块
        /// </summary>
        private EventData AllocateEventData()
        {
            if (mEventDataPool.Count > 0) //闲置池不空时，返回栈顶
            {
                return mEventDataPool.Pop();
            }
            else
            {
                return new EventData(); //闲置池空，创建一个新事件块并返回
            }
        }

        /// <summary>
        /// 重置事件块，丢进闲置池
        /// </summary>
        /// <param name="eventData"></param>
        private void RecoveryEventData(EventData eventData)
        {
            eventData.CallFunc = null; //清空封装的委托
            eventData.LeftCallCount = 0; //调用次数归零
            mEventDataPool.Push(eventData); //塞进闲置池
        }
    }
}