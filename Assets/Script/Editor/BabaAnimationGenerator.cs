using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class BabaAnimationGenerator
{
    private const string SpriteBase = "Assets/Arts/Icon/Baba is you/";
    private const string AnimOutput = "Assets/Arts/Animation/";
    private const string ControllerOutput = "Assets/Arts/Animation/Controller/";

    [MenuItem("Tools/Baba相关脚本/生成Baba动画资源")]
    public static void GenerateAll()
    {
        EnsureFolder(AnimOutput);
        EnsureFolder(ControllerOutput);

        int clipCount = 0;
        int ctrlCount = 0;

        // 图集1: BABA角色动画
        clipCount += GenerateBabaAnimations();
        ctrlCount++;

        // 图集2: 实体和文字块idle动画
        var sheet2Result = GenerateSheet2Animations();
        clipCount += sheet2Result.clipCount;
        ctrlCount += sheet2Result.controllerNames.Count;

        // 自动关联到EntityRoleConfig
        int linkedCount = LinkAnimationsToConfigs(ctrlCount > 0);

        AssetDatabase.Refresh();
        Debug.Log($"[BabaAnimGenerator] 完成: {clipCount}个AnimationClip, {ctrlCount}个AnimatorController, {linkedCount}个配置已关联");
    }

    #region 图集1: BABA角色动画
    private static int GenerateBabaAnimations()
    {
        string sheetPath = SpriteBase + "PC Computer - Baba Is You - Gameplay Sprites.png";
        var allSprites = LoadSpritesFromSheet(sheetPath);
        if (allSprites == null || allSprites.Length == 0)
        {
            Debug.LogWarning("[BabaAnimGenerator] 图集1未找到精灵，跳过BABA动画");
            return 0;
        }

        int count = 0;
        string[] directions = { "Right", "Up", "Left", "Down" };
        string[] prefixes = { "r", "u", "l", "d" };

        for (int dir = 0; dir < 4; dir++)
        {
            for (int row = 1; row <= 3; row++)
            {
                var frames = new List<Sprite>();
                string[] framePrefixes = GetBabaFramePrefixes(prefixes[dir], row);
                foreach (var fp in framePrefixes)
                {
                    var sprite = allSprites.FirstOrDefault(s => s.name == fp);
                    if (sprite != null) frames.Add(sprite);
                }

                if (frames.Count > 0)
                {
                    string clipName = row == 1 ? $"BABA_{directions[dir]}" : $"BABA_{directions[dir]}_{row}";
                    CreateAnimationClip(clipName, frames, 8, false);
                    count++;
                }
            }
        }

        if (count > 0) CreateAnimatorController("BABA", new[] { "Right", "Up", "Left", "Down" });
        return count;
    }

    private static string[] GetBabaFramePrefixes(string dirPrefix, int row)
    {
        return new[]
        {
            $"{dirPrefix}{row}",
            $"{dirPrefix}{dirPrefix}{row}",
            $"{dirPrefix}{dirPrefix}{dirPrefix}{row}",
            $"{dirPrefix}{dirPrefix}{dirPrefix}{dirPrefix}{row}",
            $"{dirPrefix}{dirPrefix}{dirPrefix}{dirPrefix}{dirPrefix}{row}"
        };
    }
    #endregion

    #region 图集2: 实体和文字块idle动画
    private static (int clipCount, List<string> controllerNames) GenerateSheet2Animations()
    {
        string sheetPath = SpriteBase + "PC Computer - Baba Is You - Gameplay Sprites 1.png";
        var allSprites = LoadSpritesFromSheet(sheetPath);
        if (allSprites == null || allSprites.Length == 0)
        {
            Debug.LogWarning("[BabaAnimGenerator] 图集2未找到命名精灵");
            return (0, new List<string>());
        }

        var groups = new Dictionary<string, List<Sprite>>();
        foreach (var sprite in allSprites)
        {
            string baseName = ExtractBaseName(sprite.name);
            if (string.IsNullOrEmpty(baseName)) continue;
            if (!groups.ContainsKey(baseName)) groups[baseName] = new List<Sprite>();
            groups[baseName].Add(sprite);
        }

        int count = 0;
        var controllerNames = new List<string>();

        foreach (var kv in groups)
        {
            if (kv.Value.Count < 2) continue;
            kv.Value.Sort((a, b) => ExtractTrailingNumber(a.name).CompareTo(ExtractTrailingNumber(b.name)));

            string entityName = kv.Key.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9', '0');
            string clipName = entityName + "_Idle";
            CreateAnimationClip(clipName, kv.Value, 6, true);
            count++;

            CreateAnimatorController(entityName, new[] { "Idle" });
            controllerNames.Add(entityName);
        }
        return (count, controllerNames);
    }

    private static string ExtractBaseName(string name)
    {
        int i = name.Length - 1;
        while (i >= 0 && char.IsDigit(name[i])) i--;
        if (i < 0 || i == name.Length - 1) return "";
        return name.Substring(0, i + 1);
    }

    private static int ExtractTrailingNumber(string name)
    {
        int i = name.Length - 1;
        while (i >= 0 && char.IsDigit(name[i])) i--;
        if (i == name.Length - 1) return 0;
        int result;
        int.TryParse(name.Substring(i + 1), out result);
        return result;
    }
    #endregion

    #region 自动关联到EntityRoleConfig
    private static int LinkAnimationsToConfigs(bool hasAnyController)
    {
        if (!hasAnyController) return 0;

        int linked = 0;
        var allConfigs = DataDict<EntityRoleConfig>.DataList;

        foreach (var config in allConfigs)
        {
            if (config.AnimatorController != null) continue;

            string searchName = config.CoreName;
            if (searchName.StartsWith("TEXT_")) searchName = searchName.Substring(5);

            string ctrlPath = ControllerOutput + searchName + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath);
            if (controller == null) continue;

            config.AnimatorController = controller;
            ISaveDataSerialization.CreateOrUpdate(config);
            linked++;
        }

        if (linked > 0) DataDict<EntityRoleConfig>.RenewData();
        return linked;
    }
    #endregion

    #region 通用工具
    private static Sprite[] LoadSpritesFromSheet(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .Where(s => !string.IsNullOrEmpty(s.name) && s.name.IndexOfAny(new[] { '_' }) != 0)
            .ToArray();
    }

    private static void CreateAnimationClip(string clipName, List<Sprite> frames, int sampleRate, bool loop)
    {
        string path = AnimOutput + clipName + ".anim";

        // 已存在则删除后重新创建，确保覆盖
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.Refresh();
        }

        var clip = new AnimationClip
        {
            frameRate = sampleRate,
            wrapMode = loop ? WrapMode.Loop : WrapMode.Once
        };

        var curveBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[frames.Count];
        for (int i = 0; i < frames.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = (float)i / sampleRate,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, curveBinding, keyframes);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        Debug.Log($"[BabaAnimGenerator] 创建动画: {clipName} ({frames.Count}帧, {(loop ? "循环" : "单次")})");
    }

    private static void CreateAnimatorController(string entityName, string[] stateNames)
    {
        string path = ControllerOutput + entityName + ".controller";

        // 已存在则删除后重新创建，确保覆盖
        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.Refresh();
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = controller.layers[0].stateMachine;

        foreach (var stateName in stateNames)
        {
            string clipPath = AnimOutput + $"{entityName}_{stateName}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) continue;

            var state = sm.AddState(stateName);
            state.motion = clip;

            if (sm.defaultState == null) sm.defaultState = state;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[BabaAnimGenerator] 创建控制器: {entityName}");
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path.TrimEnd('/')).Replace('\\', '/');
            string folder = Path.GetFileName(path.TrimEnd('/'));
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
    #endregion
}
