#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using System.Linq;
    using UnityEngine;

    // 
    // 这是所有物品的基类。它包含使用各种布局组属性的大量布局。
    // 我们还在常量变量中定义了一些相关的组，派生类可以利用这些组。
    // 
    // 还要注意，每个从该类派生的物品都需要通过 SupportedItemTypes 属性指定支持的物品类型。
    // 然后这在 Type 字段的 ValueDropdown 属性中被引用，这样当用户只能指定支持的物品类型时。
    //

    public abstract class Item : ScriptableObject
    {
        protected const string LEFT_VERTICAL_GROUP             = "Split/Left";
        protected const string STATS_BOX_GROUP                 = "Split/Left/Stats";
        protected const string GENERAL_SETTINGS_VERTICAL_GROUP = "Split/Left/General Settings/Split/Right";

        [HideLabel, PreviewField(55)]
        [VerticalGroup(LEFT_VERTICAL_GROUP)]
        [HorizontalGroup(LEFT_VERTICAL_GROUP + "/General Settings/Split", 55, LabelWidth = 67)]
        public Texture Icon;

        [BoxGroup(LEFT_VERTICAL_GROUP + "/General Settings")]
        [VerticalGroup(GENERAL_SETTINGS_VERTICAL_GROUP)]
        public string Name;

        [BoxGroup("Split/Right/Description")]
        [HideLabel, TextArea(4, 14)]
        public string Description;

        [HorizontalGroup("Split", 0.5f, MarginLeft = 5, LabelWidth = 130)]
        [BoxGroup("Split/Right/Notes")]
        [HideLabel, TextArea(4, 9)]
        public string Notes;

        [VerticalGroup(GENERAL_SETTINGS_VERTICAL_GROUP)]
        [ValueDropdown("SupportedItemTypes")]
        [ValidateInput("IsSupportedType")]
        public ItemTypes Type;

        [VerticalGroup("Split/Right")]
        public StatList Requirements;

        [AssetsOnly]
        [VerticalGroup(GENERAL_SETTINGS_VERTICAL_GROUP)]
        public GameObject Prefab;

        [BoxGroup(STATS_BOX_GROUP)]
        public int ItemStackSize = 1;

        [BoxGroup(STATS_BOX_GROUP)]
        public float ItemRarity;

        public abstract ItemTypes[] SupportedItemTypes { get; }

        private bool IsSupportedType(ItemTypes type)
        {
            return this.SupportedItemTypes.Contains(type);
        }
    }
}
#endif
