#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using UnityEngine;

    //
    // 我们没有添加 [CreateAssetMenu] 属性，而是使用 Odin 选择器创建了一个 ScriptableObject 创建器。
    // 角色可以在 RPG 编辑器窗口中轻松创建，这也有助于确保它们位于正确的文件夹中。
    //
    // 通过继承 SerializedScriptableObject，我们还可以利用 Odin 带来的额外序列化能力。
    // 在这个例子中，Odin 序列化了 Inventory，它是一个二维数组。其他所有内容都由 Unity 序列化。
    //

    public class Character : SerializedScriptableObject
    {
        [HorizontalGroup("Split", 55, LabelWidth = 70)]
        [HideLabel, PreviewField(55, ObjectFieldAlignment.Left)]
        public Texture Icon;

        [VerticalGroup("Split/Meta")]
        public string Name;

        [VerticalGroup("Split/Meta")]
        public string Surname;

        [VerticalGroup("Split/Meta"), Range(0, 100)]
        public int Age;

        [HorizontalGroup("Split", 290), EnumToggleButtons, HideLabel]
        public CharacterAlignment CharacterAlignment;

        [TabGroup("Starting Inventory")]
        public ItemSlot[,] Inventory = new ItemSlot[12, 6];

        [TabGroup("Starting Stats"), HideLabel]
        public CharacterStats Skills = new CharacterStats();

        [HideLabel]
        [TabGroup("Starting Equipment")]
        public CharacterEquipment StartingEquipment;
    }
}
#endif
