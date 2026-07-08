#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using System;
    using UnityEngine;

    // 
    // 这些 StatValue 被 StatList 使用，设置为 StatType 在添加到列表后不能被更改。
    // 这是通过给 Type 一个 HideInInspector 属性来实现的，然后我们将 Value 标签重命名为类型的名称，
    // 并设置 LabelWidth 使其更紧凑。
    //

    [Serializable]
    public struct StatValue : IEquatable<StatValue>
    {
        [HideInInspector]
        public StatType Type;

        [Range(-100, 100)]
        [LabelWidth(70)]
        [LabelText("$Type")]
        public float Value;

        public StatValue(StatType type, float value)
        {
            this.Type = type;
            this.Value = value;
        }

        public StatValue(StatType type)
        {
            this.Type = type;
            this.Value = 0;
        }

        public bool Equals(StatValue other)
        {
            return this.Type == other.Type && this.Value == other.Value;
        }
    }
}
#endif
