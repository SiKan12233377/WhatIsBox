#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using UnityEngine;

#if UNITY_EDITOR
    using Sirenix.OdinInspector.Editor;
    using Sirenix.Utilities;
    using System.Collections;
#endif

    // 
    // StatList 是一个类似字典的 StatValue 列表，它包含一个 StatType 和一个值。
    // 这可以被系统中的许多事物使用。在这种情况下，StatList 被角色和物品用于定义需求和修改器。
    // 但可以想象，游戏中的许多事物都可以有 StatLists。
    // 
    // 它是一个列表而不是字典的原因是，大多数情况下 StatLists 不包含很多属性。
    // 例如，一个盾牌可能会增加一些防御力，以及其他一些随机奖励，如果优化的话，迭代十几个值实际上比字典查找更快。
    // 
    // StatList 然后通过 ValueDropdown 属性进行自定义，我们在其中覆盖如何添加元素，
    // 并使用 OdinSelectors 为用户提供要选择的类型列表。查看此脚本底部的 CustomAddStatsButton。
    //

    [Serializable]
    public class StatList
    {
        [SerializeField]
        [ValueDropdown("CustomAddStatsButton", IsUniqueList = true, DrawDropdownForListElements = false, DropdownTitle = "Modify Stats")]
        [ListDrawerSettings(DraggableItems = false, ShowFoldout = true)]
        private List<StatValue> stats = new List<StatValue>();

        public StatValue this[int index]
        {
            get { return this.stats[index]; }
            set { this.stats[index] = value; }
        }

        public int Count
        {
            get { return this.stats.Count; }
        }

        public float this[StatType type]
        {
            get
            {
                for (int i = 0; i < this.stats.Count; i++)
                {
                    if (this.stats[i].Type == type)
                    {
                        return this.stats[i].Value;
                    }
                }

                return 0;
            }
            set
            {
                for (int i = 0; i < this.stats.Count; i++)
                {
                    if (this.stats[i].Type == type)
                    {
                        var val = this.stats[i];
                        val.Value = value;
                        this.stats[i] = val;
                        return;
                    }
                }

                this.stats.Add(new StatValue(type, value));
            }
        }

#if UNITY_EDITOR
        // 查找所有可用的属性类型，并排除 StatList 已包含的类型，这样我们就不会得到多个相同类型的条目。
        private IEnumerable CustomAddStatsButton()
        {
            return Enum.GetValues(typeof(StatType)).Cast<StatType>()
                .Except(this.stats.Select(x => x.Type))
                .Select(x => new StatValue(x))
                .AppendWith(this.stats)
                .Select(x => new ValueDropdownItem(x.Type.ToString(), x));
        }
#endif
    }

#if UNITY_EDITOR

    // 
    // 由于 StatList 只是一个包含列表的类，所有 StatLists 在检查器中都会包含一个额外的标签和一个折叠按钮，这是我们不想要的。
    // 
    // 因此，使用这个绘制器，我们只需要获取持有 StatsList 的成员的标签，并使用该标签渲染实际的列表。
    //
    // 所以，不是 "private List<StatValue> stats" 字段获得一个名为 "Stats" 的标签，
    // 它现在获得的是持有实际 StatsList 的任何成员的标签。
    // 
    // 如果这让你困惑，试着注释下面的绘制器，并在 RPGEditor 中查看一个物品，看看区别。
    //

    internal class StatListValueDrawer : OdinValueDrawer<StatList>
    {
        protected override void DrawPropertyLayout(GUIContent label)
        {
            // 这将是 "private List<StatValue> stats" 字段。
            this.Property.Children[0].Draw(label);
        }
    }

#endif
}
#endif
