using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 关卡编辑器窗口
/// 提供可视化的网格编辑、实体放置、规则预览、保存/加载功能
/// </summary>
public class LevelEditorWindow : EditorWindow
{
    #region 菜单入口
    [MenuItem("Tools/关卡/关卡编辑器")]
    public static void OpenWindow()
    {
        var window = GetWindow<LevelEditorWindow>("关卡编辑器");
        window.minSize = new Vector2(900, 500);
        window.Show();
    }
    #endregion

    #region 编辑器状态
    /// <summary>当前正在编辑的关卡ID，-1表示新关卡</summary>
    private int editingLevelId = -1;

    /// <summary>关卡名称</summary>
    private string levelName = "新关卡";

    /// <summary>关卡描述</summary>
    private string levelDescription = "";

    /// <summary>地图宽度</summary>
    private int mapWidth = 12;

    /// <summary>地图高度</summary>
    private int mapHeight = 10;

    /// <summary>网格格子大小（像素）</summary>
    private int cellSize = 50;

    /// <summary>当前选中的画笔实体配置ID</summary>
    private int brushEntityConfigId = -1;

    /// <summary>编辑模式</summary>
    private EditMode editMode = EditMode.Place;

    /// <summary>网格滚动位置</summary>
    private Vector2 gridScrollPos;

    /// <summary>调色板滚动位置</summary>
    private Vector2 paletteScrollPos;

    /// <summary>右侧面板滚动位置</summary>
    private Vector2 rightPanelScrollPos;

    /// <summary>是否显示坐标</summary>
    private bool showCoordinates = true;

    /// <summary>延迟重绘标记，避免OnGUI内直接调用Repaint导致死循环</summary>
    private bool needsRepaint;

    /// <summary>调色板搜索关键词</summary>
    private string paletteSearchText = "";

    /// <summary>保留原关卡的前置条件列表与图标（修复保存时覆盖丢失前置关卡的Bug）</summary>
    private List<int> editingPrerequisites = new List<int>();
    private Sprite editingIcon;

    /// <summary>编辑器内撤回/重做历史栈（最多保存50步）</summary>
    private readonly Stack<List<List<List<int>>>> editorUndoStack = new Stack<List<List<List<int>>>>();
    private readonly Stack<List<List<List<int>>>> editorRedoStack = new Stack<List<List<List<int>>>>();
    private const int MAX_EDITOR_UNDO = 50;
    private Vector2Int lastDragCell = new Vector2Int(-1, -1);
    #endregion

    #region 网格数据
    /// <summary>
    /// 编辑器网格数据：gridData[y][x] = 该格子上的实体配置ID列表
    /// y=0在底部，y=height-1在顶部
    /// </summary>
    private List<List<List<int>>> gridData = new List<List<List<int>>>();
    #endregion

    #region 调色板缓存
    /// <summary>所有可用的实体配置列表</summary>
    private List<EntityRoleConfig> allEntityConfigs = new List<EntityRoleConfig>();
    /// <summary>按分类分组的实体配置</summary>
    private Dictionary<string, List<EntityRoleConfig>> categorizedConfigs = new Dictionary<string, List<EntityRoleConfig>>();
    /// <summary>选中的调色板分类</summary>
    private int selectedPaletteCategory = 0;
    /// <summary>分类名称列表</summary>
    private List<string> categoryNames = new List<string>();
    #endregion

    #region 生命周期
    private void OnEnable()
    {
        InitGrid();
        RefreshPalette();
    }

    /// <summary>
    /// 初始化网格数据
    /// </summary>
    private void InitGrid()
    {
        gridData.Clear();
        for (int y = 0; y < mapHeight; y++)
        {
            var row = new List<List<int>>();
            for (int x = 0; x < mapWidth; x++)
            {
                row.Add(new List<int>());
            }
            gridData.Add(row);
        }
    }

    /// <summary>
    /// 刷新实体调色板
    /// </summary>
    private void RefreshPalette()
    {
        allEntityConfigs = DataDict<EntityRoleConfig>.DataList;
        categorizedConfigs.Clear();
        categoryNames.Clear();

        // 统计每个标签出现的次数，用于过滤只出现一次的标签
        var catCount = new Dictionary<string, int>();
        foreach (var config in allEntityConfigs)
        {
            foreach (var cat in config.Category)
            {
                if (!catCount.ContainsKey(cat)) catCount[cat] = 0;
                catCount[cat]++;
            }
        }

        foreach (var config in allEntityConfigs)
        {
            foreach (var cat in config.Category)
            {
                // 只保留出现次数>1的大类标签，过滤掉如"文字/名词/BABA"等只对应单个实体的深层标签
                if (catCount[cat] <= 1) continue;

                if (!categorizedConfigs.ContainsKey(cat))
                {
                    categorizedConfigs[cat] = new List<EntityRoleConfig>();
                    categoryNames.Add(cat);
                }
                categorizedConfigs[cat].Add(config);
            }
        }

        if (categoryNames.Count == 0) categoryNames.Add("无分类");
    }
    #endregion

    #region OnGUI
    private void OnGUI()
    {
        wantsMouseMove = false;

        // 主区域占据剩余空间
        Rect mainArea = EditorGUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

        DrawLeftPanel();

        DrawCenterGrid();

        DrawRightPanel(); // 始终显示规则面板

        EditorGUILayout.EndHorizontal();

        if (needsRepaint)
        {
            needsRepaint = false;
            Repaint();
        }
    }
    #endregion

    #region 左侧面板 - 调色板
    /// <summary>
    /// 绘制左侧实体调色板面板
    /// </summary>
    private void DrawLeftPanel()
    {
        EditorGUILayout.BeginVertical("box", GUILayout.Width(220));

        EditorGUILayout.LabelField("实体调色板", EditorStyles.boldLabel);

        if (GUILayout.Button("刷新列表"))
        {
            DataDict<EntityRoleConfig>.RenewData();
            RefreshPalette();
        }

        EditorGUILayout.Space(4);

        // 搜索框
        var searchRect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.toolbarSearchField);
        var newSearch = EditorGUI.TextField(searchRect, "搜索", paletteSearchText, EditorStyles.toolbarSearchField);
        if (newSearch != paletteSearchText)
        {
            paletteSearchText = newSearch;
        }

        EditorGUILayout.Space(4);

        bool hasSearch = !string.IsNullOrWhiteSpace(paletteSearchText);
        if (!hasSearch && categoryNames.Count > 0)
        {
            selectedPaletteCategory = EditorGUILayout.Popup("分类", selectedPaletteCategory, categoryNames.ToArray());
        }

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField($"画笔: {GetBrushName()}", EditorStyles.helpBox);
        EditorGUILayout.LabelField("左键放置 | 中键吸取 | 右键擦除", EditorStyles.miniLabel);

        EditorGUILayout.Space(4);

        // 调色板列表使用ScrollView，实体太多时不会撑满面板
        paletteScrollPos = EditorGUILayout.BeginScrollView(paletteScrollPos);

        if (hasSearch)
        {
            // 搜索模式：跨分类搜索，匹配名称和ID
            string keyword = paletteSearchText.Trim().ToLower();
            foreach (var config in allEntityConfigs)
            {
                if (config.CoreName.ToLower().Contains(keyword)
                    || config.ID.ToString().Contains(keyword)
                    || config.LoreInfo.ToLower().Contains(keyword))
                {
                    DrawPaletteItem(config);
                }
            }
        }
        else
        {
            string currentCat = categoryNames.Count > selectedPaletteCategory ? categoryNames[selectedPaletteCategory] : "";
            if (categorizedConfigs.TryGetValue(currentCat, out var configs))
            {
                foreach (var config in configs)
                {
                    DrawPaletteItem(config);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("该分类下无实体配置\n请先在主编辑器中创建实体", MessageType.Info);
            }
        }

        EditorGUILayout.EndScrollView();

        // 工具模式按钮固定在滚动区域下方
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("绘制工具", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("放置", editMode == EditMode.Place ? EditorStyles.miniButtonLeft : GUI.skin.button))
        {
            editMode = EditMode.Place;
        }
        if (GUILayout.Button("填充", editMode == EditMode.FloodFill ? EditorStyles.miniButtonMid : GUI.skin.button))
        {
            editMode = EditMode.FloodFill;
        }
        if (GUILayout.Button("橡皮擦", editMode == EditMode.Erase ? EditorStyles.miniButtonRight : GUI.skin.button))
        {
            editMode = EditMode.Erase;
            brushEntityConfigId = -1;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// 绘制单个调色板项
    /// </summary>
    private void DrawPaletteItem(EntityRoleConfig config)
    {
        EditorGUILayout.BeginHorizontal("box");

        var preview = config.Icon != null ? AssetPreview.GetAssetPreview(config.Icon) : null;
        if (preview != null)
        {
            GUILayout.Label(preview, GUILayout.Width(30), GUILayout.Height(30));
        }
        else
        {
            GUILayout.Space(34);
        }

        bool isSelected = brushEntityConfigId == config.ID && editMode == EditMode.Place;
        var style = new GUIStyle(isSelected ? "Button" : GUI.skin.button.name)
        {
            alignment = TextAnchor.MiddleLeft
        };

        if (GUILayout.Button($"{config.CoreName} (ID:{config.ID})", style))
        {
            brushEntityConfigId = config.ID;
            editMode = EditMode.Place;
        }

        EditorGUILayout.EndHorizontal();
    }
    #endregion

    #region 中央面板 - 网格
    /// <summary>
    /// 绘制中央网格编辑区域
    /// </summary>
    private void DrawCenterGrid()
    {
        EditorGUILayout.BeginVertical("box", GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        DrawTopToolbar();

        gridScrollPos = EditorGUILayout.BeginScrollView(gridScrollPos);

        float gridTotalW = mapWidth * cellSize;
        float gridTotalH = mapHeight * cellSize;

        Rect gridRect = GUILayoutUtility.GetRect(gridTotalW + 40, gridTotalH + 40);

        HandleGridInput(gridRect);

        if (Event.current.type == EventType.Repaint)
        {
            DrawGridBackground(gridRect);
            DrawGridCells(gridRect);
            DrawGridLines(gridRect);
            if (showCoordinates) DrawCoordinates(gridRect);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// 绘制网格背景
    /// </summary>
    private void DrawGridBackground(Rect rect)
    {
        var bgRect = new Rect(rect.x + 20, rect.y + 20, mapWidth * cellSize, mapHeight * cellSize);
        EditorGUI.DrawRect(bgRect, new Color(0.15f, 0.15f, 0.15f, 1f));
    }

    /// <summary>
    /// 绘制网格线
    /// </summary>
    private void DrawGridLines(Rect rect)
    {
        Handles.color = new Color(0.4f, 0.4f, 0.4f, 0.6f);

        float startX = rect.x + 20;
        float startY = rect.y + 20;

        for (int x = 0; x <= mapWidth; x++)
        {
            Handles.DrawLine(
                new Vector3(startX + x * cellSize, startY, 0),
                new Vector3(startX + x * cellSize, startY + mapHeight * cellSize, 0));
        }
        for (int y = 0; y <= mapHeight; y++)
        {
            Handles.DrawLine(
                new Vector3(startX, startY + y * cellSize, 0),
                new Vector3(startX + mapWidth * cellSize, startY + y * cellSize, 0));
        }
    }

    /// <summary>
    /// 绘制坐标标注
    /// </summary>
    private void DrawCoordinates(Rect rect)
    {
        var style = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 8 };

        float startX = rect.x + 20;
        float startY = rect.y + 20;

        for (int x = 0; x < mapWidth; x++)
        {
            var labelRect = new Rect(startX + x * cellSize, startY - 14, cellSize, 14);
            GUI.Label(labelRect, x.ToString(), style);
        }
        for (int y = 0; y < mapHeight; y++)
        {
            int displayY = mapHeight - 1 - y;
            var labelRect = new Rect(startX - 18, startY + y * cellSize, 18, cellSize);
            GUI.Label(labelRect, displayY.ToString(), style);
        }
    }

    /// <summary>
    /// 绘制格子内容
    /// </summary>
    private void DrawGridCells(Rect rect)
    {
        float startX = rect.x + 20;
        float startY = rect.y + 20;

        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int gridY = mapHeight - 1 - y;
                var cellRect = new Rect(startX + x * cellSize + 1, startY + y * cellSize + 1, cellSize - 2, cellSize - 2);

                var entities = GetCellEntities(gridY, x);
                if (entities.Count > 0)
                {
                    Color cellColor = GetCellColor(entities);
                    EditorGUI.DrawRect(cellRect, cellColor);

                    // 优先使用Icon预览图，无Icon时回退到文字
                    Texture2D iconPreview = GetCellIconPreview(entities);
                    if (iconPreview != null)
                    {
                        GUI.DrawTexture(cellRect, iconPreview, ScaleMode.ScaleToFit);
                    }
                    else
                    {
                        var nameStyle = new GUIStyle(EditorStyles.miniLabel)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontSize = Mathf.Max(7, cellSize / 8),
                            normal = { textColor = Color.white }
                        };

                        string label = GetCellLabel(entities);
                        GUI.Label(cellRect, label, nameStyle);
                    }
                }
                else
                {
                    EditorGUI.DrawRect(cellRect, new Color(0.2f, 0.2f, 0.2f, 0.5f));
                }
            }
        }
    }

    /// <summary>
    /// 处理网格鼠标输入与快捷键
    /// 左键点击/拖拽：放置画笔或区域填充 | 中键：吸取画笔 | 右键点击/拖拽：擦除 | Ctrl+Z/Y：编辑器撤回/重做
    /// </summary>
    private void HandleGridInput(Rect rect)
    {
        Event e = Event.current;

        // 编辑器快捷键 Ctrl+Z / Ctrl+Y
        if (e.type == EventType.KeyDown && e.control)
        {
            if (e.keyCode == KeyCode.Z)
            {
                EditorUndo();
                e.Use();
                return;
            }
            if (e.keyCode == KeyCode.Y)
            {
                EditorRedo();
                e.Use();
                return;
            }
        }

        if (e.type == EventType.MouseUp)
        {
            lastDragCell = new Vector2Int(-1, -1);
            return;
        }

        if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return;

        float startX = rect.x + 20;
        float startY = rect.y + 20;

        float localX = e.mousePosition.x - startX;
        float localY = e.mousePosition.y - startY;

        if (localX < 0 || localY < 0) return;

        int gridX = (int)(localX / cellSize);
        int displayY = (int)(localY / cellSize);

        if (gridX < 0 || gridX >= mapWidth || displayY < 0 || displayY >= mapHeight) return;

        int gridY = mapHeight - 1 - displayY;
        var currentCell = new Vector2Int(gridX, gridY);

        // 拖拽时避免在同一格重复触发
        if (e.type == EventType.MouseDrag && currentCell == lastDragCell) return;

        bool changed = false;

        if (e.button == 0)
        {
            if (e.type == EventType.MouseDown) PushEditorUndoState();
            if (editMode == EditMode.FloodFill)
            {
                if (e.type == EventType.MouseDown) changed = ApplyFloodFill(gridX, gridY);
            }
            else
            {
                changed = ApplyBrush(gridX, gridY);
            }
        }
        else if (e.button == 1)
        {
            var cell = gridData[gridY][gridX];
            if (cell.Count > 0)
            {
                if (e.type == EventType.MouseDown) PushEditorUndoState();
                cell.RemoveAt(cell.Count - 1);
                changed = true;
            }
        }
        else if (e.button == 2 && e.type == EventType.MouseDown)
        {
            var cell = gridData[gridY][gridX];
            if (cell.Count > 0)
            {
                brushEntityConfigId = cell[cell.Count - 1];
                editMode = EditMode.Place;
                changed = true;
            }
        }

        if (changed)
        {
            lastDragCell = currentCell;
            e.Use();
            needsRepaint = true;
        }
    }

    /// <summary>
    /// BFS区域填充：将连通的空格（或同内容格）统一填入当前画笔实体
    /// </summary>
    private bool ApplyFloodFill(int startX, int startY)
    {
        if (brushEntityConfigId <= 0) return false;
        if (startY < 0 || startY >= gridData.Count || startX < 0 || startX >= gridData[startY].Count) return false;

        var startCell = gridData[startY][startX];
        if (startCell.Contains(brushEntityConfigId)) return false;

        int targetTopId = startCell.Count > 0 ? startCell[startCell.Count - 1] : -1;
        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(new Vector2Int(startX, startY));
        visited.Add(new Vector2Int(startX, startY));

        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        bool anyChanged = false;

        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            var cell = gridData[p.y][p.x];
            if (!cell.Contains(brushEntityConfigId))
            {
                cell.Add(brushEntityConfigId);
                anyChanged = true;
            }

            foreach (var d in dirs)
            {
                var n = p + d;
                if (n.x < 0 || n.x >= mapWidth || n.y < 0 || n.y >= mapHeight) continue;
                if (visited.Contains(n)) continue;
                var nCell = gridData[n.y][n.x];
                int nTop = nCell.Count > 0 ? nCell[nCell.Count - 1] : -1;
                if (nTop != targetTopId) continue;

                visited.Add(n);
                queue.Enqueue(n);
            }
        }
        return anyChanged;
    }

    private List<List<List<int>>> CloneGrid(List<List<List<int>>> source)
    {
        var copy = new List<List<List<int>>>(source.Count);
        foreach (var row in source)
        {
            var newRow = new List<List<int>>(row.Count);
            foreach (var cell in row) newRow.Add(new List<int>(cell));
            copy.Add(newRow);
        }
        return copy;
    }

    private void PushEditorUndoState()
    {
        if (editorUndoStack.Count >= MAX_EDITOR_UNDO)
        {
            var arr = editorUndoStack.ToArray();
            editorUndoStack.Clear();
            for (int i = arr.Length - 2; i >= 0; i--) editorUndoStack.Push(arr[i]);
        }
        editorUndoStack.Push(CloneGrid(gridData));
        editorRedoStack.Clear();
    }

    private void EditorUndo()
    {
        if (editorUndoStack.Count == 0) return;
        editorRedoStack.Push(CloneGrid(gridData));
        gridData = editorUndoStack.Pop();
        mapHeight = gridData.Count;
        mapWidth = mapHeight > 0 ? gridData[0].Count : mapWidth;
        needsRepaint = true;
    }

    private void EditorRedo()
    {
        if (editorRedoStack.Count == 0) return;
        editorUndoStack.Push(CloneGrid(gridData));
        gridData = editorRedoStack.Pop();
        mapHeight = gridData.Count;
        mapWidth = mapHeight > 0 ? gridData[0].Count : mapWidth;
        needsRepaint = true;
    }

    /// <summary>
    /// 在指定格子应用画笔，返回是否有变化
    /// </summary>
    private bool ApplyBrush(int x, int y)
    {
        if (y < 0 || y >= gridData.Count || x < 0 || x >= gridData[y].Count) return false;

        var cell = gridData[y][x];

        if (editMode == EditMode.Erase)
        {
            if (cell.Count > 0)
            {
                cell.RemoveAt(cell.Count - 1);
                return true;
            }
        }
        else if (editMode == EditMode.Place && brushEntityConfigId > 0)
        {
            if (!cell.Contains(brushEntityConfigId))
            {
                cell.Add(brushEntityConfigId);
                return true;
            }
        }

        return false;
    }
    #endregion

    #region 右侧面板 - 规则预览与关卡体检
    /// <summary>
    /// 绘制右侧规则预览与关卡健康校验面板
    /// </summary>
    private void DrawRightPanel()
    {
        EditorGUILayout.BeginVertical("box", GUILayout.Width(250));
        rightPanelScrollPos = EditorGUILayout.BeginScrollView(rightPanelScrollPos);

        EditorGUILayout.LabelField("规则预览", EditorStyles.boldLabel);

        var rules = PreviewRules();
        if (rules.Count == 0)
        {
            EditorGUILayout.HelpBox("当前地图无有效规则\n需要放置文字块形成 NOUN IS PROPERTY 模式", MessageType.Info);
        }
        else
        {
            foreach (var rule in rules)
            {
                EditorGUILayout.BeginHorizontal("box");
                EditorGUILayout.LabelField(rule.ToDisplayString(), EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("关卡体检", EditorStyles.boldLabel);
        DrawValidationReport(rules);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("格子统计", EditorStyles.boldLabel);
        int totalEntities = 0;
        int nonEmptyCells = 0;
        int gridH = gridData.Count;
        for (int y = 0; y < gridH; y++)
        {
            int gridW = gridData[y].Count;
            for (int x = 0; x < gridW; x++)
            {
                var cell = gridData[y][x];
                if (cell.Count > 0) nonEmptyCells++;
                totalEntities += cell.Count;
            }
        }
        EditorGUILayout.LabelField($"关卡ID: {(editingLevelId > 0 ? editingLevelId.ToString() : "未保存")}");
        EditorGUILayout.LabelField($"非空格子: {nonEmptyCells}/{mapWidth * mapHeight}");
        EditorGUILayout.LabelField($"实体总数: {totalEntities}");
        EditorGUILayout.LabelField($"前置关卡数: {editingPrerequisites.Count}");

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// 实时检测关卡潜在设计问题（缺少YOU/WIN、无效实体ID等）
    /// </summary>
    private void DrawValidationReport(List<Rule> rules)
    {
        bool hasYouRule = rules.Any(r => (r.Type == RuleType.Property || r.Type == RuleType.ConditionalProperty)
            && !r.IsNegated && r.Complement == "YOU");
        bool hasGoalRule = rules.Any(r => (r.Type == RuleType.Property || r.Type == RuleType.ConditionalProperty)
            && !r.IsNegated && (r.Complement == "WIN" || r.Complement == "LEVEL" || r.Complement == "EXIT"));

        int invalidIds = 0;
        bool hasWinText = false;
        for (int y = 0; y < gridData.Count; y++)
        {
            for (int x = 0; x < gridData[y].Count; x++)
            {
                foreach (var id in gridData[y][x])
                {
                    if (!DataDict<EntityRoleConfig>.IdToData.TryGetValue(id, out var cfg) || cfg == null)
                    {
                        invalidIds++;
                        continue;
                    }
                    var info = TextBlockParseTools.ParseFromCategory(cfg);
                    if (info != null && info.TextType == TextType.Property && (info.TextValue == "WIN" || info.TextValue == "LEVEL"))
                        hasWinText = true;
                }
            }
        }

        if (invalidIds > 0)
            EditorGUILayout.HelpBox($"发现 {invalidIds} 个失效的实体ID引用！", MessageType.Error);
        if (!hasYouRule)
            EditorGUILayout.HelpBox("初始规则中未检测到 YOU（玩家可能无法移动）", MessageType.Warning);
        if (!hasGoalRule && !hasWinText)
            EditorGUILayout.HelpBox("地图中未检测到 WIN / LEVEL 目标文字", MessageType.Warning);
        if (invalidIds == 0 && hasYouRule && (hasGoalRule || hasWinText))
            EditorGUILayout.HelpBox("基础结构体检通过 ✓", MessageType.Info);
    }

    /// <summary>
    /// 预览当前地图上的规则（模拟RuleEngine扫描逻辑）
    /// 使用gridData的实际尺寸而非mapWidth/mapHeight，避免修改尺寸未应用时越界
    /// </summary>
    private List<Rule> PreviewRules()
    {
        var rules = new List<Rule>();
        int h = gridData.Count;
        int w = h > 0 ? gridData[0].Count : 0;

        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = 0; x < w; x++)
            {
                PreviewHorizontalRules(x, y, rules);
                PreviewVerticalRules(x, y, rules);
            }
        }

        return rules.Distinct().ToList();
    }

    /// <summary>
    /// 横向扫描预览规则（左→右）
    /// </summary>
    private void PreviewHorizontalRules(int startX, int y, List<Rule> rules)
    {
        var chain = new List<TextBlockInfo>();
        int x = startX;
        int w = gridData.Count > 0 && y < gridData.Count ? gridData[y].Count : 0;
        while (x < w)
        {
            var textBlock = GetTextBlockAtCell(x, y);
            if (textBlock == null) break;
            chain.Add(textBlock);
            x++;
        }
        ParseTextChainToRules(chain, rules);
    }

    /// <summary>
    /// 纵向扫描预览规则（上→下）
    /// </summary>
    private void PreviewVerticalRules(int x, int startY, List<Rule> rules)
    {
        var chain = new List<TextBlockInfo>();
        int y = startY;
        while (y >= 0 && y < gridData.Count)
        {
            var textBlock = GetTextBlockAtCell(x, y);
            if (textBlock == null) break;
            chain.Add(textBlock);
            y--;
        }
        ParseTextChainToRules(chain, rules);
    }

    /// <summary>
    /// 获取格子上的文字块信息
    /// </summary>
    private TextBlockInfo GetTextBlockAtCell(int x, int y)
    {
        if (y < 0 || y >= gridData.Count) return null;
        if (x < 0 || x >= gridData[y].Count) return null;
        var cell = gridData[y][x];
        foreach (var entityId in cell)
        {
            var config = DataDict<EntityRoleConfig>.IdToData.TryGetValue(entityId, out var c) ? c as EntityRoleConfig : null;
            if (config == null) continue;

            if (TextBlockParseTools.IsTextBlock(config))
            {
                return TextBlockParseTools.ParseFromCategory(config);
            }
        }
        return null;
    }

    /// <summary>
    /// 解析文字链为规则（委托给TextBlockParseTools共享方法，与RuleEngine逻辑一致）
    /// </summary>
    private void ParseTextChainToRules(List<TextBlockInfo> chain, List<Rule> rules)
    {
        TextBlockParseTools.ParseTextChainToRules(chain, rules);
    }
    #endregion

    #region 顶部工具栏
    /// <summary>
    /// 绘制顶部工具栏（关卡信息+操作按钮+地图设置）
    /// </summary>
    private void DrawTopToolbar()
    {
        EditorGUILayout.BeginVertical("box");

        #region 第一行：操作按钮
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("新建关卡", GUILayout.Width(70)))
        {
            NewLevel();
        }

        if (GUILayout.Button("保存关卡", GUILayout.Width(70)))
        {
            SaveLevel();
        }

        if (GUILayout.Button("另存为", GUILayout.Width(60)))
        {
            SaveAsNewLevel();
        }

        if (GUILayout.Button("加载关卡", GUILayout.Width(70)))
        {
            LoadLevelDialog();
        }

        if (GUILayout.Button("清空地图", GUILayout.Width(68)))
        {
            PushEditorUndoState();
            ClearGrid();
        }

        GUI.enabled = editorUndoStack.Count > 0;
        if (GUILayout.Button("撤回", GUILayout.Width(48)))
        {
            EditorUndo();
        }
        GUI.enabled = editorRedoStack.Count > 0;
        if (GUILayout.Button("重做", GUILayout.Width(48)))
        {
            EditorRedo();
        }
        GUI.enabled = true;

        GUILayout.FlexibleSpace();
        var prevBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.35f, 0.85f, 0.55f);
        if (GUILayout.Button("▶ 一键试玩本关", GUILayout.Width(110)))
        {
            PlaytestCurrentLevel();
        }
        GUI.backgroundColor = prevBg;

        EditorGUILayout.EndHorizontal();
        #endregion

        #region 第二行：关卡信息
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField("关卡名:", GUILayout.Width(48));
        levelName = EditorGUILayout.TextField(levelName, GUILayout.Width(120));
        EditorGUILayout.LabelField("描述:", GUILayout.Width(36));
        levelDescription = EditorGUILayout.TextArea(levelDescription, GUILayout.Height(40));

        EditorGUILayout.EndHorizontal();
        #endregion

        #region 第三行：地图设置
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField("尺寸:", GUILayout.Width(36));
        mapWidth = EditorGUILayout.IntField(mapWidth, GUILayout.Width(40));
        EditorGUILayout.LabelField("x", GUILayout.Width(12));
        mapHeight = EditorGUILayout.IntField(mapHeight, GUILayout.Width(40));

        if (GUILayout.Button("应用", GUILayout.Width(50)))
        {
            ResizeGrid();
        }

        GUILayout.Space(10);

        EditorGUILayout.LabelField("格子:", GUILayout.Width(36));
        cellSize = EditorGUILayout.IntSlider(cellSize, 20, 80, GUILayout.Width(120));

        showCoordinates = EditorGUILayout.ToggleLeft("坐标", showCoordinates, GUILayout.Width(50));

        EditorGUILayout.EndHorizontal();
        #endregion

        EditorGUILayout.EndVertical();
    }
    #endregion

    #region 网格操作
    /// <summary>
    /// 调整网格尺寸，保留已有数据
    /// </summary>
    private void ResizeGrid()
    {
        var newGrid = new List<List<List<int>>>();
        for (int y = 0; y < mapHeight; y++)
        {
            var row = new List<List<int>>();
            for (int x = 0; x < mapWidth; x++)
            {
                if (y < gridData.Count && x < gridData[y].Count)
                    row.Add(new List<int>(gridData[y][x]));
                else
                    row.Add(new List<int>());
            }
            newGrid.Add(row);
        }
        gridData = newGrid;
        needsRepaint = true;
    }

    /// <summary>
    /// 清空网格
    /// </summary>
    private void ClearGrid()
    {
        for (int y = 0; y < gridData.Count; y++)
        {
            for (int x = 0; x < gridData[y].Count; x++)
            {
                gridData[y][x].Clear();
            }
        }
        needsRepaint = true;
    }

    /// <summary>
    /// 新建关卡
    /// </summary>
    private void NewLevel()
    {
        editingLevelId = -1;
        levelName = "新关卡";
        levelDescription = "";
        mapWidth = 12;
        mapHeight = 10;
        editingPrerequisites = new List<int>();
        editingIcon = null;
        editorUndoStack.Clear();
        editorRedoStack.Clear();
        InitGrid();
        needsRepaint = true;
    }

    /// <summary>
    /// 保存当前关卡并一键启动Play Mode直接进入本关试玩
    /// </summary>
    private void PlaytestCurrentLevel()
    {
        SaveLevel();
        if (editingLevelId <= 0) return;

        EditorPrefs.SetInt("WhatIsBox_PlaytestLevelId", editingLevelId);
        if (EditorApplication.isPlaying)
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.LoadLevel(editingLevelId);
            }
        }
        else
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/awake.unity");
            EditorApplication.isPlaying = true;
        }
    }
    #endregion

    #region 保存/加载
    /// <summary>
    /// 保存当前编辑的关卡到SO（完整保留原关卡的前置条件列表与图标）
    /// </summary>
    private void SaveLevel()
    {
        if (editingLevelId < 0)
        {
            editingLevelId = GetNextLevelId();
        }

        var levelConfig = new LevelConfig
        {
            ID = editingLevelId,
            Icon = editingIcon,
            LevelName = levelName,
            LoreInfo = levelDescription,
            MapWidth = mapWidth,
            MapHeight = mapHeight,
            PrerequisiteLevelIds = new List<int>(editingPrerequisites),
        };

        int cellIdCounter = 0;

        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                var cellEntities = gridData[y][x];
                if (cellEntities.Count == 0) continue;

                var cellConfig = new MapCellConfig
                {
                    ID = cellIdCounter,
                    PosX = x,
                    PosY = y,
                    EntityConfigIds = new List<int>(cellEntities)
                };

                levelConfig.CellConfigs.Add(cellConfig);
                cellIdCounter++;
            }
        }

        ISaveDataSerialization.CreateOrUpdate(levelConfig);
        DataDict<LevelConfig>.RenewData();

        Debug.Log($"[LevelEditor] 关卡已保存: ID={editingLevelId}, 名称={levelName}, 格子数={levelConfig.CellConfigs.Count}");
    }

    /// <summary>
    /// 另存为新关卡：将当前地图保存为新ID，不覆盖原关卡
    /// </summary>
    private void SaveAsNewLevel()
    {
        int oldId = editingLevelId;
        editingLevelId = -1;
        SaveLevel();
        Debug.Log($"[LevelEditor] 另存为新关卡: 原ID={oldId}, 新ID={editingLevelId}");
    }

    /// <summary>
    /// 获取下一个可用的关卡ID（当前最大ID+1）
    /// </summary>
    private int GetNextLevelId()
    {
        long max = 1;
        foreach (var id in DataDict<LevelConfig>.IdToData.Keys)
        {
            if (id >= max) max = id + 1;
        }
        return (int)max;
    }

    /// <summary>
    /// 加载关卡对话框
    /// </summary>
    private void LoadLevelDialog()
    {
        var levels = DataDict<LevelConfig>.DataList;
        if (levels.Count == 0)
        {
            EditorUtility.DisplayDialog("加载关卡", "没有可加载的关卡配置", "确定");
            return;
        }

        // 按关卡名称排序
        var sorted = new List<LevelConfig>(levels);
        sorted.Sort((a, b) => string.Compare(a.LevelName, b.LevelName, System.StringComparison.OrdinalIgnoreCase));

        var menu = new GenericMenu();
        foreach (var level in sorted)
        {
            string option = $"{level.ID}_{level.LevelName} ({level.MapWidth}x{level.MapHeight})";
            menu.AddItem(new GUIContent(option), false, () => LoadLevel(level.ID));
        }
        menu.ShowAsContext();
    }

    /// <summary>
    /// 加载指定ID的关卡
    /// </summary>
    private void LoadLevel(int levelId)
    {
        var levelConfig = DataDict<LevelConfig>.IdToData.TryGetValue(levelId, out var lc) ? lc : default;
        if (levelConfig == null)
        {
            Debug.LogError($"[LevelEditor] 关卡配置不存在: {levelId}");
            return;
        }

        editingLevelId = levelConfig.ID;
        editingIcon = levelConfig.Icon;
        editingPrerequisites = levelConfig.PrerequisiteLevelIds != null
            ? new List<int>(levelConfig.PrerequisiteLevelIds)
            : new List<int>();
        levelName = levelConfig.LevelName;
        levelDescription = levelConfig.LoreInfo;
        mapWidth = levelConfig.MapWidth;
        mapHeight = levelConfig.MapHeight;
        editorUndoStack.Clear();
        editorRedoStack.Clear();
        InitGrid();

        foreach (var cellConfig in levelConfig.CellConfigs)
        {
            if (cellConfig == null) continue;
            if (cellConfig.PosY < 0 || cellConfig.PosY >= mapHeight || cellConfig.PosX < 0 || cellConfig.PosX >= mapWidth) continue;

            gridData[cellConfig.PosY][cellConfig.PosX] = new List<int>(cellConfig.EntityConfigIds);
        }

        needsRepaint = true;
        Debug.Log($"[LevelEditor] 关卡已加载: ID={editingLevelId}, 名称={levelName}");
    }
    #endregion

    #region 辅助方法
    /// <summary>
    /// 获取指定格子的实体列表
    /// </summary>
    private List<int> GetCellEntities(int gridY, int displayX)
    {
        if (gridY < 0 || gridY >= gridData.Count) return new List<int>();
        if (displayX < 0 || displayX >= gridData[gridY].Count) return new List<int>();
        return gridData[gridY][displayX];
    }

    /// <summary>
    /// 获取格子的显示颜色
    /// </summary>
    private Color GetCellColor(List<int> entityIds)
    {
        bool hasNoun = false;
        bool hasProperty = false;
        bool hasOperator = false;
        bool hasNormal = false;

        foreach (var id in entityIds)
        {
            var config = DataDict<EntityRoleConfig>.IdToData.TryGetValue(id, out var c) ? c as EntityRoleConfig : null;
            if (config == null) continue;

            if (TextBlockParseTools.IsTextBlock(config))
            {
                var textInfo = TextBlockParseTools.ParseFromCategory(config);
                if (textInfo != null)
                {
                    switch (textInfo.TextType)
                    {
                        case TextType.Noun: hasNoun = true; break;
                        case TextType.Operator: hasOperator = true; break;
                        case TextType.Property: hasProperty = true; break;
                    }
                }
            }
            else
            {
                hasNormal = true;
            }
        }

        if (hasNoun) return new Color(0.9f, 0.4f, 0.4f, 0.9f);
        if (hasOperator) return new Color(0.9f, 0.9f, 0.4f, 0.9f);
        if (hasProperty) return new Color(0.4f, 0.7f, 0.9f, 0.9f);
        if (hasNormal) return new Color(0.3f, 0.7f, 0.3f, 0.9f);

        return new Color(0.3f, 0.3f, 0.3f, 0.5f);
    }

    /// <summary>
    /// 获取格子中第一个有Icon的实体的精灵预览图，用于网格内图标显示
    /// 使用AssetPreview获取单个精灵预览，而非Icon.texture（图集模式下.texture会返回整张图集）
    /// </summary>
    private Texture2D GetCellIconPreview(List<int> entityIds)
    {
        foreach (var id in entityIds)
        {
            var config = DataDict<EntityRoleConfig>.IdToData.TryGetValue(id, out var c) ? c as EntityRoleConfig : null;
            if (config == null || config.Icon == null) continue;

            var preview = AssetPreview.GetAssetPreview(config.Icon);
            if (preview != null) return preview;
        }
        return null;
    }

    /// <summary>
    /// 获取格子的显示文本
    /// </summary>
    private string GetCellLabel(List<int> entityIds)
    {
        var names = new List<string>();
        foreach (var id in entityIds)
        {
            var config = DataDict<EntityRoleConfig>.IdToData.TryGetValue(id, out var c) ? c as EntityRoleConfig : null;
            if (config != null)
            {
                // 提取显示名：TEXT_BABA → BABA，无下划线则原样显示
                string coreName = config.CoreName;
                int lastUnderscore = coreName.LastIndexOf('_');
                string displayName = lastUnderscore >= 0 ? coreName.Substring(lastUnderscore + 1) : coreName;
                names.Add(displayName);
            }
        }
        return string.Join("\n", names);
    }

    /// <summary>
    /// 获取画笔名称
    /// </summary>
    private string GetBrushName()
    {
        if (editMode == EditMode.Erase) return "橡皮擦";
        string modeSuffix = editMode == EditMode.FloodFill ? " [区域填充]" : "";
        if (brushEntityConfigId <= 0) return "未选择";

        var config = DataDict<EntityRoleConfig>.IdToData.TryGetValue(brushEntityConfigId, out var c) ? c as EntityRoleConfig : null;
        return config != null ? $"{config.CoreName} (ID:{config.ID}){modeSuffix}" : $"未知(ID:{brushEntityConfigId}){modeSuffix}";
    }
    #endregion

    #region 编辑模式枚举
    /// <summary>
    /// 编辑模式
    /// </summary>
    private enum EditMode
    {
        /// <summary>放置实体</summary>
        Place,
        /// <summary>擦除实体</summary>
        Erase,
        /// <summary>区域填充</summary>
        FloodFill,
    }
    #endregion
}
