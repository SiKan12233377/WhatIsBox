using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Baba美术资产导入器
///
/// 命名规范（文件名决定一切，子文件夹仅用于组织，不影响解析）：
///
///   {EntityName}.png             → 单帧图标（无动画）
///   {EntityName}_{N}.png         → idle动画第N帧（N从0开始）
///   {EntityName}_{dir}_{N}.png   → 方向动画第N帧
///     dir可选: idle, right, up, left, down
///
/// 示例：
///   WALL.png               → WALL单帧图标
///   BABA_0.png             → BABA idle帧0
///   BABA_right_0.png       → BABA向右走帧0
///   TEXT_YOU_0.png         → TEXT_YOU idle帧0
///
/// 导入流程：
/// 1. 扫描外部文件夹中所有PNG，按文件名解析分组
/// 2. 用户为每个实体选择ItemIdSegments类型（实体/文字-名词/文字-连接词/文字-属性）
/// 3. 复制到项目指定路径，配置精灵导入设置
/// 4. 自动创建AnimationClip和AnimatorController
/// 5. 自动生成EntityRoleConfig（已存在时可选覆盖或跳过）
/// </summary>
public class BabaAssetImporterWindow : EditorWindow
{
    #region 常量
    private const string DefaultTargetPath = "Assets/Arts/Icon/OtherIcon/";
    private const string AnimOutputPath = "Assets/Arts/Animation/";
    private const string ControllerOutputPath = "Assets/Arts/Animation/Controller/";

    private static readonly HashSet<string> DirectionKeywords = new HashSet<string>
    {
        "idle", "right", "up", "left", "down"
    };

    private static readonly string[] SegmentDisplayNames = MainEditor.ItemIdSegments
        .Select(s => $"{s.prefix}-{s.name}").ToArray();
    #endregion

    #region 字段
    private const int PixelsPerUnit = 100;
    private string sourcePath = "";
    private string targetPath = DefaultTargetPath;
    private FilterMode filterMode = FilterMode.Point;
    private Vector2 scrollPos;
    private List<EntityImportGroup> scanResults = new List<EntityImportGroup>();
    private bool hasScanned;
    #endregion

    #region 窗口初始化
    [MenuItem("Tools/Baba相关脚本/美术资产导入")]
    public static void ShowWindow()
    {
        var window = GetWindow<BabaAssetImporterWindow>("Baba资产导入");
        window.minSize = new Vector2(560, 500);
    }
    #endregion

    #region UI绘制
    private void OnGUI()
    {
        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField("源文件夹（外部PNG所在目录）", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        sourcePath = EditorGUILayout.TextField(sourcePath);
        if (GUILayout.Button("浏览", GUILayout.Width(60)))
        {
            var selected = EditorUtility.OpenFolderPanel("选择美术资产文件夹", sourcePath, "");
            if (!string.IsNullOrEmpty(selected))
                sourcePath = selected;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        EditorGUILayout.LabelField("目标路径（项目内）", EditorStyles.boldLabel);
        targetPath = EditorGUILayout.TextField(targetPath);

        EditorGUILayout.Space(4);

        filterMode = (FilterMode)EditorGUILayout.EnumPopup("过滤模式", filterMode);

        EditorGUILayout.Space(8);

        EditorGUILayout.HelpBox(
            "命名规范：\n" +
            "• {Name}.png → 单帧图标\n" +
            "• {Name}_{N}.png → idle动画第N帧\n" +
            "• {Name}_{dir}_{N}.png → 方向动画帧\n" +
            "  dir可选: idle / right / up / left / down\n" +
            "• 子文件夹仅用于组织，不影响解析\n\n" +
            "示例：WALL.png / BABA_0.png / BABA_right_0.png / TEXT_YOU_0.png",
            MessageType.Info);

        EditorGUILayout.Space(8);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = !string.IsNullOrEmpty(sourcePath);
        if (GUILayout.Button("扫描", GUILayout.Height(28)))
            ScanFolder();
        GUI.enabled = hasScanned && scanResults.Count > 0;
        if (GUILayout.Button("导入", GUILayout.Height(28)))
            ImportAssets();
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);

        if (!hasScanned) return;

        EditorGUILayout.LabelField(
            scanResults.Count > 0
                ? $"扫描结果 ({scanResults.Count} 个实体)  —  请为每个实体选择类型后导入"
                : "扫描结果：未发现有效PNG文件",
            EditorStyles.boldLabel);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        for (int i = 0; i < scanResults.Count; i++)
        {
            var group = scanResults[i];
            EditorGUILayout.BeginHorizontal("box");

            // 预览图
            var preview = GetPreview(group);
            if (preview != null)
            {
                GUILayout.Label(preview, GUILayout.Width(40), GUILayout.Height(40));
            }
            else
            {
                GUILayout.Label("?", EditorStyles.boldLabel, GUILayout.Width(40), GUILayout.Height(40));
            }

            // 实体信息
            EditorGUILayout.BeginVertical();
            string info = group.EntityName;
            if (group.IsSingleIcon)
                info += "  [单帧图标]";
            else
            {
                var animInfos = group.Animations
                    .OrderBy(kv => kv.Key)
                    .Select(kv => $"{kv.Key}:{kv.Value.Count}帧");
                info += $"  [{string.Join(", ", animInfos)}]";
            }

            if (group.HasExistingConfig)
                info += "  [已存在配置]";

            EditorGUILayout.LabelField(info, EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("类型:", GUILayout.Width(36));
            group.SelectedSegmentIndex = EditorGUILayout.Popup(group.SelectedSegmentIndex, SegmentDisplayNames, GUILayout.Width(120));

            if (group.HasExistingConfig)
            {
                EditorGUILayout.LabelField("已存在:", GUILayout.Width(48));
                group.ConflictResolution = (ConflictResolution)EditorGUILayout.Popup(
                    (int)group.ConflictResolution,
                    new[] { "覆盖(删旧建新)", "跳过(只更新美术资产)" },
                    GUILayout.Width(130));
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    /// <summary>
    /// 获取实体预览图：每次从外部文件重新读取
    /// </summary>
    private Texture2D GetPreview(EntityImportGroup group)
    {
        string previewPath = group.IsSingleIcon
            ? group.SingleIconSourcePath
            : group.Animations.Values.FirstOrDefault()?.FirstOrDefault()?.SourcePath;

        if (string.IsNullOrEmpty(previewPath) || !File.Exists(previewPath))
            return null;

        var bytes = File.ReadAllBytes(previewPath);
        var tex = new Texture2D(40, 40);
        tex.LoadImage(bytes);
        return tex;
    }
    #endregion

    #region 扫描逻辑
    private void ScanFolder()
    {
        scanResults.Clear();
        hasScanned = false;

        if (string.IsNullOrEmpty(sourcePath) || !Directory.Exists(sourcePath))
        {
            EditorUtility.DisplayDialog("错误", "源文件夹路径无效", "确定");
            return;
        }

        var pngFiles = Directory.GetFiles(sourcePath, "*.png", SearchOption.AllDirectories);
        if (pngFiles.Length == 0)
        {
            hasScanned = true;
            return;
        }

        var parsedList = new List<ParsedSpriteInfo>();
        foreach (var file in pngFiles)
        {
            var parsed = ParseFileName(file);
            if (parsed != null)
                parsedList.Add(parsed);
        }

        var groups = parsedList.GroupBy(p => p.EntityName);
        foreach (var g in groups)
        {
            var group = new EntityImportGroup
            {
                EntityName = g.Key,
                HasExistingConfig = ConfigExists(g.Key)
            };

            // 默认全部为实体类型

            var singleIcons = g.Where(p => p.IsSingleIcon).ToList();
            var animated = g.Where(p => !p.IsSingleIcon).ToList();

            if (animated.Count > 0)
            {
                foreach (var item in animated)
                {
                    if (!group.Animations.ContainsKey(item.Direction))
                        group.Animations[item.Direction] = new List<ParsedSpriteInfo>();
                    group.Animations[item.Direction].Add(item);
                }

                foreach (var kv in group.Animations)
                    kv.Value.Sort((a, b) => a.FrameIndex.CompareTo(b.FrameIndex));
            }
            else if (singleIcons.Count > 0)
            {
                group.IsSingleIcon = true;
                group.SingleIconSourcePath = singleIcons.OrderBy(p => p.FileName).First().SourcePath;
            }

            scanResults.Add(group);
        }

        scanResults.Sort((a, b) => string.Compare(a.EntityName, b.EntityName, StringComparison.Ordinal));
        hasScanned = true;
    }

    /// <summary>
    /// 解析文件名，提取实体名、方向、帧号
    /// </summary>
    private ParsedSpriteInfo ParseFileName(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        if (string.IsNullOrEmpty(fileName)) return null;

        fileName = fileName.ToUpperInvariant();

        var parts = fileName.Split('_');

        string entityName;
        string direction = "idle";
        int frameIndex = -1;
        bool isSingleIcon = false;

        if (parts.Length == 1)
        {
            entityName = parts[0];
            isSingleIcon = true;
        }
        else if (parts.Length == 2)
        {
            if (int.TryParse(parts[1], out int idx))
            {
                entityName = parts[0];
                direction = "idle";
                frameIndex = idx;
            }
            else
            {
                entityName = fileName;
                isSingleIcon = true;
            }
        }
        else
        {
            var lastPart = parts[parts.Length - 1];
            var secondLast = parts[parts.Length - 2];

            if (int.TryParse(lastPart, out int idx))
            {
                frameIndex = idx;

                if (DirectionKeywords.Contains(secondLast.ToLower()))
                {
                    direction = secondLast.ToLower();
                    entityName = string.Join("_", parts.Take(parts.Length - 2));
                }
                else
                {
                    direction = "idle";
                    entityName = string.Join("_", parts.Take(parts.Length - 1));
                }
            }
            else
            {
                entityName = fileName;
                isSingleIcon = true;
            }
        }

        return new ParsedSpriteInfo
        {
            SourcePath = filePath,
            FileName = fileName,
            EntityName = entityName,
            Direction = direction,
            FrameIndex = frameIndex,
            IsSingleIcon = isSingleIcon
        };
    }

    private bool ConfigExists(string coreName)
    {
        foreach (var c in DataDict<EntityRoleConfig>.DataList)
            if (c.CoreName == coreName) return true;
        return false;
    }
    #endregion

    #region 导入逻辑
    private void ImportAssets()
    {
        if (scanResults.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先扫描文件", "确定");
            return;
        }

        // 检查是否有未选择类型的实体
        var unselected = scanResults.Where(g => g.SelectedSegmentIndex < 0).ToList();
        if (unselected.Count > 0)
        {
            EditorUtility.DisplayDialog("提示", $"以下实体未选择类型：{string.Join(", ", unselected.Select(g => g.EntityName))}", "确定");
            return;
        }

        int spriteCount = 0;
        int animCount = 0;
        int configCount = 0;

        try
        {
            // ===== 阶段1: 复制文件到项目 =====
            var copiedAssetPaths = new List<string>();

            for (int i = 0; i < scanResults.Count; i++)
            {
                var group = scanResults[i];
                if (EditorUtility.DisplayCancelableProgressBar("导入美术资产", $"复制 {group.EntityName}...", (float)i / scanResults.Count))
                    break;

                string entityFolder = targetPath + group.EntityName + "/";
                EnsureFolder(entityFolder);

                if (group.IsSingleIcon)
                {
                    var destPath = CopyFile(group.SingleIconSourcePath, entityFolder);
                    if (destPath != null) copiedAssetPaths.Add(destPath);
                    spriteCount++;
                }
                else
                {
                    foreach (var kv in group.Animations)
                    {
                        foreach (var frame in kv.Value)
                        {
                            var destPath = CopyFile(frame.SourcePath, entityFolder);
                            if (destPath != null) copiedAssetPaths.Add(destPath);
                            spriteCount++;
                        }
                    }
                }
            }

            // ===== 阶段2: 刷新并配置精灵导入设置 =====
            EditorUtility.DisplayProgressBar("导入美术资产", "配置精灵导入设置...", 0.3f);
            AssetDatabase.Refresh();

            foreach (var assetPath in copiedAssetPaths)
                ConfigureSpriteImportSettings(assetPath);

            // ===== 阶段3: 创建动画和控制器 =====
            EnsureFolder(AnimOutputPath);
            EnsureFolder(ControllerOutputPath);

            for (int i = 0; i < scanResults.Count; i++)
            {
                var group = scanResults[i];
                if (EditorUtility.DisplayCancelableProgressBar("导入美术资产", $"创建动画 {group.EntityName}...", 0.3f + 0.3f * i / scanResults.Count))
                    break;

                if (!group.IsSingleIcon)
                    animCount += CreateAnimationsForEntity(group);
            }

            // ===== 阶段4: 生成或更新EntityRoleConfig =====
            EditorUtility.DisplayProgressBar("导入美术资产", "生成配置...", 0.7f);

            for (int i = 0; i < scanResults.Count; i++)
            {
                configCount += CreateOrUpdateConfig(scanResults[i]);
            }

            if (configCount > 0)
                DataDict<EntityRoleConfig>.RenewData();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.Refresh();
        }

        Debug.Log($"[BabaAssetImporter] 导入完成: {spriteCount}个精灵, {animCount}个动画, {configCount}个配置已生成/更新");
    }

    private string CopyFile(string sourceFilePath, string targetFolder)
    {
        string fileName = Path.GetFileName(sourceFilePath);
        string destPath = (targetFolder + fileName).Replace('\\', '/');
        File.Copy(sourceFilePath, destPath, true);
        return destPath;
    }

    private void ConfigureSpriteImportSettings(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = filterMode;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;

        importer.SaveAndReimport();
    }
    #endregion

    #region 动画创建
    private int CreateAnimationsForEntity(EntityImportGroup group)
    {
        string entityFolder = (targetPath + group.EntityName + "/").Replace('\\', '/');
        int count = 0;
        var stateNames = new List<string>();

        foreach (var kv in group.Animations.OrderBy(kv => kv.Key))
        {
            string direction = kv.Key;
            var frames = kv.Value;

            var spriteList = new List<Sprite>();
            foreach (var frame in frames)
            {
                string spritePath = (entityFolder + Path.GetFileName(frame.SourcePath)).Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null) spriteList.Add(sprite);
            }

            if (spriteList.Count == 0) continue;

            string clipName = $"{group.EntityName}_{direction}";
            string clipPath = AnimOutputPath + clipName + ".anim";

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
            {
                AssetDatabase.DeleteAsset(clipPath);
                AssetDatabase.Refresh();
            }

            var clip = new AnimationClip
            {
                frameRate = 6,
                wrapMode = WrapMode.Loop
            };

            var curveBinding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            var keyframes = new ObjectReferenceKeyframe[spriteList.Count];
            for (int i = 0; i < spriteList.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = (float)i / 6f,
                    value = spriteList[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, curveBinding, keyframes);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, clipPath);

            string stateName = direction == "idle" ? "Idle" : char.ToUpper(direction[0]) + direction.Substring(1).ToLower();
            stateNames.Add(stateName);
            count++;
        }

        if (stateNames.Count > 0)
            CreateAnimatorController(group.EntityName, stateNames);

        return count;
    }

    private void CreateAnimatorController(string entityName, List<string> stateNames)
    {
        string ctrlPath = ControllerOutputPath + entityName + ".controller";

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath) != null)
        {
            AssetDatabase.DeleteAsset(ctrlPath);
            AssetDatabase.Refresh();
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var sm = controller.layers[0].stateMachine;

        foreach (var stateName in stateNames)
        {
            string clipPath = AnimOutputPath + $"{entityName}_{stateName.ToLower()}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) continue;

            var state = sm.AddState(stateName);
            state.motion = clip;

            if (sm.defaultState == null) sm.defaultState = state;
        }

        AssetDatabase.SaveAssets();
    }
    #endregion

    #region 配置生成
    /// <summary>
    /// 根据用户选择的ItemIdSegments类型，生成或更新EntityRoleConfig
    /// 
    /// 冲突处理：
    /// - 覆盖(Overwrite)：删除旧配置，用新ID段前缀重建（类型变更时ID和文件路径都会变）
    /// - 跳过(Skip)：不修改已有配置，但精灵复制和动画创建仍会执行（动画资源始终更新）
    /// </summary>
    private int CreateOrUpdateConfig(EntityImportGroup group)
    {
        if (group.SelectedSegmentIndex < 0 || group.SelectedSegmentIndex >= MainEditor.ItemIdSegments.Length)
            return 0;

        var (prefix, segmentName, segmentTag) = MainEditor.ItemIdSegments[group.SelectedSegmentIndex];
        string entityFolder = (targetPath + group.EntityName + "/").Replace('\\', '/');

        // 查找已有配置
        var existingConfig = FindConfig(group.EntityName);

        if (existingConfig != null)
        {
            if (group.ConflictResolution == ConflictResolution.Skip)
                return 0;

            // 覆盖模式：删除旧配置，用新ID重建
            // 因为类型变更会导致ID段前缀变化（如4xxxxx→1xxxxx），.asset文件路径也会变
            existingConfig.DelInfo();

            int overwriteId = MainEditor.GetNextIdInSegment<EntityRoleConfig>(prefix);
            var overwriteConfig = new EntityRoleConfig
            {
                ID = overwriteId,
                CoreName = group.EntityName,
                LoreInfo = $"{segmentName}-{group.EntityName}",
                DisplayColor = segmentTag.StartsWith("文字/") ? Color.yellow : Color.green,
            };

            if (segmentTag.StartsWith("文字/"))
            {
                overwriteConfig.Category = new List<string>
                {
                    "文字",
                    segmentTag,
                    segmentTag + "/" + group.EntityName
                };
            }
            else
            {
                overwriteConfig.Category = new List<string> { segmentTag, group.EntityName };
            }

            ApplyAssetsToConfig(overwriteConfig, group, entityFolder);
            ISaveDataSerialization.CreateOrUpdate(overwriteConfig);
            return 1;
        }

        // 新建配置
        int newId = MainEditor.GetNextIdInSegment<EntityRoleConfig>(prefix);
        var config = new EntityRoleConfig
        {
            ID = newId,
            CoreName = group.EntityName,
            LoreInfo = $"{segmentName}-{group.EntityName}",
            DisplayColor = segmentTag.StartsWith("文字/") ? Color.yellow : Color.green,
        };

        // 设置Category
        if (segmentTag.StartsWith("文字/"))
        {
            config.Category = new List<string>
            {
                "文字",
                segmentTag,
                segmentTag + "/" + group.EntityName
            };
        }
        else
        {
            config.Category = new List<string> { segmentTag, group.EntityName };
        }

        // 设置Icon和AnimatorController
        ApplyAssetsToConfig(config, group, entityFolder);

        ISaveDataSerialization.CreateOrUpdate(config);
        return 1;
    }

    /// <summary>
    /// 将导入的精灵/动画资源应用到EntityRoleConfig
    /// </summary>
    private void ApplyAssetsToConfig(EntityRoleConfig config, EntityImportGroup group, string entityFolder)
    {
        // 设置AnimatorController
        string ctrlPath = ControllerOutputPath + group.EntityName + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath);
        if (controller != null)
            config.AnimatorController = controller;

        // 设置Icon
        if (group.IsSingleIcon)
        {
            string spritePath = entityFolder + Path.GetFileName(group.SingleIconSourcePath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite != null)
                config.Icon = sprite;
        }
        else
        {
            // 动画实体：用首帧作为Icon
            var firstFrame = group.Animations.Values.FirstOrDefault()?.FirstOrDefault();
            if (firstFrame != null)
            {
                string spritePath = entityFolder + Path.GetFileName(firstFrame.SourcePath);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null)
                    config.Icon = sprite;
            }
        }
    }

    private EntityRoleConfig FindConfig(string coreName)
    {
        foreach (var c in DataDict<EntityRoleConfig>.DataList)
            if (c.CoreName == coreName) return c;
        return null;
    }
    #endregion

    #region 工具方法
    private void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path.TrimEnd('/')).Replace('\\', '/');
        string folder = Path.GetFileName(path.TrimEnd('/'));

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, folder);
    }
    #endregion

    #region 数据结构
    public class EntityImportGroup
    {
        public string EntityName;
        public bool IsSingleIcon;
        /// <summary>方向 → 帧列表</summary>
        public Dictionary<string, List<ParsedSpriteInfo>> Animations = new Dictionary<string, List<ParsedSpriteInfo>>();
        public string SingleIconSourcePath;
        public bool HasExistingConfig;

        /// <summary>ItemIdSegments索引，默认0=实体</summary>
        public int SelectedSegmentIndex;

        /// <summary>已存在配置时的冲突处理方式</summary>
        public ConflictResolution ConflictResolution = ConflictResolution.Overwrite;
    }

    public class ParsedSpriteInfo
    {
        public string SourcePath;
        public string FileName;
        public string EntityName;
        public string Direction;
        public int FrameIndex;
        public bool IsSingleIcon;
    }

    /// <summary>
    /// 配置已存在时的冲突处理方式
    /// </summary>
    /// <summary>
    /// 配置已存在时的冲突处理方式
    /// - Overwrite: 删除旧配置，用新ID重建（精灵和动画也会更新）
    /// - Skip: 不修改已有配置，但精灵复制和动画创建仍会执行
    /// </summary>
    public enum ConflictResolution
    {
        Overwrite,
        Skip
    }
    #endregion
}
