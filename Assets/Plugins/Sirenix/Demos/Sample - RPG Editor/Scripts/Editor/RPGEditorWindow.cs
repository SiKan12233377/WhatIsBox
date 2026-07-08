#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using Sirenix.OdinInspector.Editor;
    using Sirenix.Utilities;
    using Sirenix.Utilities.Editor;
    using UnityEditor;
    using UnityEngine;
    using System.Linq;

    // 
    // 这是主要的 RPG 编辑器，它展示了此示例项目中包含的所有内容。
    // 
    // 这个编辑器窗口允许用户编辑和创建角色和物品。为了实现这一点，我们继承自 OdinMenuEditorWindow，
    // 它可以快速地为各种对象添加菜单项。这些对象中的每一个都通过 Odin 属性进行自定义，
    // 使编辑器对用户友好。
    // 
    // 为了让用户创建物品和角色，我们实际上没有使用 [CreateAssetMenu] 属性
    // 对于任何 ScriptableObject，而是创建了一个自定义的 ScriptableObjectCreator，
    // 我们在下方的 OnBeginDrawEditors 方法中绘制的自定义工具栏中使用它。
    // 
    // 在各种类中进行冒险探索，看看如何实现这些功能。
    //

    public class RPGEditorWindow : OdinMenuEditorWindow
    {
        [MenuItem("Tools/Odin/Demos/RPG Editor")]
        private static void Open()
        {
            var window = GetWindow<RPGEditorWindow>();
            window.position = GUIHelper.GetEditorWindowRect().AlignCenter(800, 500);
        }

        protected override OdinMenuTree BuildMenuTree()
        {
            var tree = new OdinMenuTree(true);
            tree.DefaultMenuStyle.IconSize = 28.00f;
            tree.Config.DrawSearchToolbar = true;

            // 添加角色概览表格。
            CharacterOverview.Instance.UpdateCharacterOverview();
            tree.Add("Characters", new CharacterTable(CharacterOverview.Instance.AllCharacters));

            // 添加所有角色。
            tree.AddAllAssetsAtPath("Characters", "Assets/Plugins/Sirenix", typeof(Character), true, true);

            // 添加所有 ScriptableObject 物品。
            tree.AddAllAssetsAtPath("", "Assets/Plugins/Sirenix/Demos/SAMPLE - RPG Editor/Items", typeof(Item), true)
                .ForEach(this.AddDragHandles);

            // 为物品添加拖拽手柄，这样它们可以轻松地拖入角色的物品栏等...
            tree.EnumerateTree().Where(x => x.Value as Item).ForEach(AddDragHandles);

            // 为角色和物品添加图标。
            tree.EnumerateTree().AddIcons<Character>(x => x.Icon);
            tree.EnumerateTree().AddIcons<Item>(x => x.Icon);

            return tree;
        }

        private void AddDragHandles(OdinMenuItem menuItem)
        {
            menuItem.OnDrawItem += x => DragAndDropUtilities.DragZone(menuItem.Rect, menuItem.Value, false, false);
        }

        protected override void OnBeginDrawEditors()
        {
            var selected = this.MenuTree.Selection.FirstOrDefault();
            var toolbarHeight = this.MenuTree.Config.SearchToolbarHeight;

            // 绘制一个工具栏，显示当前选中的菜单项名称。
            SirenixEditorGUI.BeginHorizontalToolbar(toolbarHeight);
            {
                if (selected != null)
                {
                    GUILayout.Label(selected.Name);
                }

                if (SirenixEditorGUI.ToolbarButton(new GUIContent("Create Item")))
                {
                    ScriptableObjectCreator.ShowDialog<Item>("Assets/Plugins/Sirenix/Demos/Sample - RPG Editor/Items", obj =>
                    {
                        obj.Name = obj.name;
                        base.TrySelectMenuItemWithObject(obj); // 在编辑器中选中新创建的物品
                    });
                }

                if (SirenixEditorGUI.ToolbarButton(new GUIContent("Create Character")))
                {
                    ScriptableObjectCreator.ShowDialog<Character>("Assets/Plugins/Sirenix/Demos/Sample - RPG Editor/Character", obj =>
                    {
                        obj.Name = obj.name;
                        base.TrySelectMenuItemWithObject(obj); // 在编辑器中选中新创建的物品
                    });
                }
            }
            SirenixEditorGUI.EndHorizontalToolbar();
        }
    }
}
#endif
