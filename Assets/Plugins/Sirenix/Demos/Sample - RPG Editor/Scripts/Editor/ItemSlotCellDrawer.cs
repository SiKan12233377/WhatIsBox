#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using UnityEngine;
    using Sirenix.OdinInspector.Editor;
    using Sirenix.OdinInspector.Editor.Drawers;
    using Sirenix.Utilities.Editor;
    using Sirenix.Utilities;
    using UnityEditor;

    // 
    // 在 Character.cs 中，我们有一个 ItemSlot 的二维数组，这是我们的物品栏。
    // 与其在 Character.cs 中使用 TableMatrix 属性来自定义它，我们在这里创建了一个自定义绘制器，
    // 它适用于所有二维 ItemSlot 数组，这样我们就不必通过 TableMatrix 属性一次又一次地创建相同的 CustomDrawer。
    //

    internal sealed class ItemSlotCellDrawer<TArray> : TwoDimensionalArrayDrawer<TArray, ItemSlot>
        where TArray : System.Collections.IList
    {
        protected override TableMatrixAttribute GetDefaultTableMatrixAttributeSettings()
        {
            return new TableMatrixAttribute()
            {
                SquareCells = true,
                HideColumnIndices = true,
                HideRowIndices = true,
                ResizableColumns = false
            };
        }

        protected override ItemSlot DrawElement(Rect rect, ItemSlot value)
        {
            var id = DragAndDropUtilities.GetDragAndDropId(rect);
            DragAndDropUtilities.DrawDropZone(rect, value.Item ? value.Item.Icon : null, null, id); // 使用物品图标绘制拖放区域。

            if (value.Item != null)
            {
                // 物品数量
                var countRect = rect.Padding(2).AlignBottom(16);
                value.ItemCount = EditorGUI.IntField(countRect, Mathf.Max(1, value.ItemCount));
                GUI.Label(countRect, "/ " + value.Item.ItemStackSize, SirenixGUIStyles.RightAlignedGreyMiniLabel);
            }

            value = DragAndDropUtilities.DropZone(rect, value);                                     // ItemSlot 结构体的拖放区域。
            value.Item = DragAndDropUtilities.DropZone<Item>(rect, value.Item);                     // Item 类型的拖放区域。
            value = DragAndDropUtilities.DragZone(rect, value, true, true);                         // 启用 ItemSlot 的拖拽。

            return value;
        }

        protected override void DrawPropertyLayout(GUIContent label)
        {
            base.DrawPropertyLayout(label);

            // 绘制一个拖放区域，我们可以在这里销毁物品。
            var rect = GUILayoutUtility.GetRect(0, 40).Padding(2);
            var id = DragAndDropUtilities.GetDragAndDropId(rect);
            DragAndDropUtilities.DrawDropZone(rect, null as UnityEngine.Object, null, id);
            DragAndDropUtilities.DropZone<ItemSlot>(rect, new ItemSlot(), false, id);
        }
    }

}
#endif
