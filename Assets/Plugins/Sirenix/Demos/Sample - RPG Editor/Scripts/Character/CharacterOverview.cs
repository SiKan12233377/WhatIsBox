#if UNITY_EDITOR
namespace Sirenix.OdinInspector.Demos.RPGEditor
{
    using Sirenix.Utilities;
    using System.Linq;

#if UNITY_EDITOR
    using UnityEditor;
#endif

    // 
    // 这是一个 ScriptableObject，包含 Unity 项目中所有可用角色的列表。
    // 当从 RPG 编辑器添加角色时，列表会通过 UpdateCharacterOverview 自动更新。
    //
    // 如果在检查器中检查角色概览，你会注意到列表不能直接修改。
    // 相反，我们自定义了它，使其包含一个刷新按钮，扫描项目并自动填充列表。
    //
    // CharacterOverview 继承自 GlobalConfig，GlobalConfig 只是一个 ScriptableObject 单例，
    // 被 Odin Inspector 用于配置文件等，但它也可以只是一个简单的 ScriptableObject。
    //

    [GlobalConfig("Plugins/Sirenix/Demos/RPG Editor/Characters")]
    public class CharacterOverview : GlobalConfig<CharacterOverview> 
    {
        [ReadOnly]
        [ListDrawerSettings(ShowFoldout = true)]
        public Character[] AllCharacters;

#if UNITY_EDITOR
        [Button(ButtonSizes.Medium), PropertyOrder(-1)]
        public void UpdateCharacterOverview()
        {
            // 查找并分配所有 Character 类型的 ScriptableObject
            this.AllCharacters = AssetDatabase.FindAssets("t:Character")
                .Select(guid => AssetDatabase.LoadAssetAtPath<Character>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
        }
#endif
    }
}
#endif
