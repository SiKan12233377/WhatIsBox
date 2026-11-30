using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 格子地图管理器，负责地图的实体坐标映射与碰撞查询
/// 核心职责：
/// 1. 维护坐标->实体列表的映射
/// 2. 提供坐标合法性校验
/// 3. 提供实体移动、查询接口
/// </summary>
public class GridManager : ManagerBase<GridManager>
{
    #region 地图数据
    /// <summary>地图宽度</summary>
    private int mapWidth;
    /// <summary>地图高度</summary>
    private int mapHeight;
    /// <summary>每个格子的世界空间大小</summary>
    private float cellWorldSize = 0.24f;
    /// <summary>地图原点在世界空间中的偏移</summary>
    private Vector2 worldOffset = Vector2.zero;
    /// <summary>坐标->实体列表的映射（一个格子可以有多个实体）</summary>
    private Dictionary<Vector2Int, List<EmptyEntityBase>> cellToEntities = new();
    /// <summary>实体->坐标的反向映射</summary>
    private Dictionary<EmptyEntityBase, Vector2Int> entityToPos = new();
    #endregion

    #region 调试信息
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("地图宽度")]
    public int DebugMapWidth => mapWidth;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("地图高度")]
    public int DebugMapHeight => mapHeight;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("格子世界大小")]
    public float DebugCellWorldSize => cellWorldSize;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("世界偏移")]
    public Vector2 DebugWorldOffset => worldOffset;
    [FoldoutGroup("调试信息"), ShowInInspector, ReadOnly, LabelText("实体总数")]
    public int DebugEntityCount => entityToPos.Count;
    #endregion

    #region 初始化
    public override void Initizlizairon() { }

    /// <summary>
    /// 根据关卡配置初始化地图
    /// </summary>
    public void InitMap(int width, int height, float worldCellSize = 0.24f, Vector2 offset = default)
    {
        mapWidth = width;
        mapHeight = height;
        cellWorldSize = worldCellSize;
        worldOffset = offset;
        cellToEntities.Clear();
        entityToPos.Clear();
    }
    #endregion

    #region 坐标校验
    /// <summary>
    /// 坐标是否在地图范围内
    /// </summary>
    public bool IsValidPos(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < mapWidth && pos.y >= 0 && pos.y < mapHeight;
    }

    /// <summary>
    /// 获取偏移后的坐标，若越界返回原坐标
    /// </summary>
    public Vector2Int GetOffsetPos(Vector2Int pos, Vector2Int offset)
    {
        var target = pos + offset;
        return IsValidPos(target) ? target : pos;
    }
    #endregion

    #region 实体注册/注销
    /// <summary>
    /// 将实体放置到指定坐标
    /// 后放入的实体排在列表末尾，渲染层级最高
    /// </summary>
    public void PlaceEntity(EmptyEntityBase entity, Vector2Int pos)
    {
        if (!IsValidPos(pos)) return;
        if (entityToPos.ContainsKey(entity)) RemoveEntity(entity);

        if (!cellToEntities.ContainsKey(pos))
            cellToEntities[pos] = new List<EmptyEntityBase>();
        cellToEntities[pos].Add(entity);
        entityToPos[entity] = pos;

        RefreshCellSortingOrder(pos);
    }

    /// <summary>
    /// 从地图中移除实体
    /// </summary>
    public void RemoveEntity(EmptyEntityBase entity)
    {
        if (!entityToPos.TryGetValue(entity, out var pos)) return;
        if (cellToEntities.TryGetValue(pos, out var list))
        {
            list.Remove(entity);
            if (list.Count == 0) cellToEntities.Remove(pos);
            else RefreshCellSortingOrder(pos);
        }
        entityToPos.Remove(entity);
    }
    #endregion

    #region 查询接口
    /// <summary>
    /// 获取实体所在坐标
    /// </summary>
    public Vector2Int GetEntityPos(EmptyEntityBase entity)
    {
        return entityToPos.TryGetValue(entity, out var pos) ? pos : Vector2Int.one * -1;
    }

    /// <summary>
    /// 获取指定坐标上的所有实体
    /// </summary>
    public List<EmptyEntityBase> GetEntitiesAtPos(Vector2Int pos)
    {
        return cellToEntities.TryGetValue(pos, out var list) ? list : new List<EmptyEntityBase>();
    }

    /// <summary>
    /// 获取指定坐标上拥有指定特性的实体列表
    /// </summary>
    public List<EmptyEntityBase> GetEntitiesWithFeature<T>(Vector2Int pos) where T : Entity_FeatureBase
    {
        var entities = GetEntitiesAtPos(pos);
        var result = new List<EmptyEntityBase>();
        foreach (var e in entities)
        {
            if (e.GetFeature<T>() != null) result.Add(e);
        }
        return result;
    }

    /// <summary>
    /// 获取地图上所有实体
    /// </summary>
    public IEnumerable<EmptyEntityBase> GetAllEntities()
    {
        return entityToPos.Keys;
    }

    /// <summary>
    /// 获取地图上所有拥有指定特性的实体
    /// </summary>
    public List<EmptyEntityBase> GetAllEntitiesWithFeature<T>() where T : Entity_FeatureBase
    {
        var result = new List<EmptyEntityBase>();
        foreach (var entity in entityToPos.Keys)
        {
            if (entity.GetFeature<T>() != null) result.Add(entity);
        }
        return result;
    }
    #endregion

    #region 移动
    /// <summary>
    /// 将实体移动到目标坐标（不校验碰撞，由MoveSystem负责）
    /// </summary>
    public void MoveEntityTo(EmptyEntityBase entity, Vector2Int targetPos)
    {
        if (!IsValidPos(targetPos)) return;
        RemoveEntity(entity);
        PlaceEntity(entity, targetPos);
    }
    #endregion

    #region 地图信息
    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public int EntityCount => entityToPos.Count;
    /// <summary>每个格子的世界空间大小，供EntityVisual等组件查询</summary>
    public float CellWorldSize => cellWorldSize;
    #endregion

    #region 坐标转换
    /// <summary>
    /// 将逻辑格子坐标转换为世界空间位置
    /// </summary>
    public Vector3 GridToWorldPos(Vector2Int gridPos)
    {
        return new Vector3(
            worldOffset.x + gridPos.x * cellWorldSize,
            worldOffset.y + gridPos.y * cellWorldSize,
            0f);
    }

    /// <summary>
    /// 获取地图中心的世界坐标
    /// </summary>
    public Vector3 GetMapCenter()
    {
        return new Vector3(
            worldOffset.x + (mapWidth - 1) * cellWorldSize * 0.5f,
            worldOffset.y + (mapHeight - 1) * cellWorldSize * 0.5f,
            0f);
    }

    /// <summary>
    /// 调整正交相机使整个地图完全可见
    /// 根据地图尺寸和屏幕宽高比计算最小正交尺寸，取较大值确保不裁切
    /// </summary>
    /// <param name="camera">目标相机</param>
    /// <param name="padding">边距比例，0.1=留10%边距</param>
    public void FitCameraToMap(Camera camera, float padding = 0.1f)
    {
        if (camera == null || !camera.orthographic) return;

        float mapWorldWidth = mapWidth * cellWorldSize;
        float mapWorldHeight = mapHeight * cellWorldSize;

        float paddingMul = 1f + padding;
        float requiredHeight = mapWorldHeight * paddingMul * 0.5f;
        float requiredWidth = mapWorldWidth * paddingMul * 0.5f;

        float aspect = (float)Screen.width / Screen.height;

        float orthoByHeight = requiredHeight;
        float orthoByWidth = requiredWidth / aspect;

        camera.orthographicSize = Mathf.Max(orthoByHeight, orthoByWidth);

        Vector3 center = GetMapCenter();
        camera.transform.position = new Vector3(center.x, center.y, camera.transform.position.z);
    }

    /// <summary>
    /// 同步实体的Transform到其逻辑坐标对应的世界位置（带平滑动画）
    /// </summary>
    public void SyncEntityWorldPos(EmptyEntityBase entity)
    {
        if (entity == null) return;
        var gridPos = GetEntityPos(entity);
        if (gridPos.x < 0) return;

        Vector3 targetPos = GridToWorldPos(gridPos);
        var animator = GetMoveAnimator(entity);
        if (animator != null)
        {
            animator.MoveTo(targetPos);
        }
        else
        {
            entity.transform.position = targetPos;
        }
    }

    /// <summary>
    /// 瞬移实体到其逻辑坐标对应的世界位置（无动画，用于初始化/创建时）
    /// </summary>
    public void TeleportEntityWorldPos(EmptyEntityBase entity)
    {
        if (entity == null) return;
        var gridPos = GetEntityPos(entity);
        if (gridPos.x < 0) return;

        Vector3 targetPos = GridToWorldPos(gridPos);
        var animator = GetMoveAnimator(entity);
        if (animator != null)
        {
            animator.TeleportTo(targetPos);
        }
        else
        {
            entity.transform.position = targetPos;
        }
    }

    /// <summary>
    /// 从实体缓存的SelfVisual上获取MoveAnimator引用，无需运行时GetComponent
    /// </summary>
    private static EntityMoveAnimator GetMoveAnimator(EmptyEntityBase entity)
    {
        return entity.SelfVisual?.MoveAnimator;
    }
    #endregion

    #region 渲染层级（解决同格图层遮挡问题）
    /// <summary>
    /// 刷新指定格子内所有实体的渲染层级
    /// 采用语义分层优先级 + 同层内按到达顺序排列：
    /// - 00~09：地形/危险底层（WATER/LAVA/GRASS/SINK/HOT/SHIFT）
    /// - 10~19：静态结构/关卡入口（WALL/DOOR/STOP/LEVEL）
    /// - 20~29：可交互物体（PUSH/PULL/SWAP/OPEN/WIN/TELE/MORE）
    /// - 30~39：文字块与WORD实体
    /// - 40~49：玩家操控实体（YOU，永远处于最顶层不被遮挡）
    /// </summary>
    public void RefreshCellSortingOrder(Vector2Int pos)
    {
        if (!cellToEntities.TryGetValue(pos, out var list)) return;

        for (int i = 0; i < list.Count; i++)
        {
            var entity = list[i];
            if (entity == null) continue;
            int band = GetEntityLayerBand(entity);
            int order = band * 10 + (i % 10);
            SetEntitySortingOrder(entity, order);
        }
    }

    /// <summary>
    /// 刷新全图所有格子的渲染层级（规则变更后调用，确保刚获得YOU/PUSH等特性的实体立刻浮到顶层）
    /// </summary>
    public void RefreshAllSortingOrders()
    {
        foreach (var pos in cellToEntities.Keys)
        {
            RefreshCellSortingOrder(pos);
        }
    }

    /// <summary>
    /// 计算实体的语义渲染层段（0~4）
    /// </summary>
    private static int GetEntityLayerBand(EmptyEntityBase entity)
    {
        if (entity.GetFeature<Feature_You>() != null) return 4;
        if (entity.GetFeature<TextBlockFeature>() != null || entity.GetFeature<Feature_Word>() != null) return 3;

        if (entity.GetFeature<Feature_Win>() != null
            || entity.GetFeature<Feature_Push>() != null
            || entity.GetFeature<Feature_Pull>() != null
            || entity.GetFeature<Feature_Swap>() != null
            || entity.GetFeature<Feature_Open>() != null
            || entity.GetFeature<Feature_Tele>() != null
            || entity.GetFeature<Feature_More>() != null)
            return 2;

        if (entity.GetFeature<Feature_Sink>() != null
            || entity.GetFeature<Feature_Hot>() != null
            || entity.GetFeature<Feature_Shift>() != null)
            return 0;

        string noun = RuleApplier.GetEntityNoun(entity);
        if (noun == "WATER" || noun == "LAVA" || noun == "GRASS" || noun == "TILE" || noun == "ALGAE" || noun == "BELT")
            return 0;

        return 1;
    }

    /// <summary>
    /// 设置实体及其子对象中所有SpriteRenderer与TextMesh渲染器的sortingOrder
    /// </summary>
    private static void SetEntitySortingOrder(EmptyEntityBase entity, int order)
    {
        if (entity == null) return;
        foreach (var sr in entity.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.sortingOrder = order;
        }
        foreach (var tm in entity.GetComponentsInChildren<TextMesh>())
        {
            var r = tm.GetComponent<Renderer>();
            if (r != null) r.sortingOrder = order;
        }
    }
    #endregion

    #region 游戏内网格线绘制
    /// <summary>
    /// 网格线材质缓存
    /// </summary>
    private Material lineMaterial;

    /// <summary>
    /// 使用GL在游戏视图中绘制网格线框
    /// 需要从MonoBehaviour的OnPostRender中调用
    /// </summary>
    /// <param name="lineColor">格子线颜色</param>
    /// <param name="borderColor">边框颜色</param>
    public void DrawGameGrid(Color lineColor, Color borderColor)
    {
        if (mapWidth <= 0 || mapHeight <= 0) return;

        if (lineMaterial == null)
        {
            lineMaterial = new Material(ShaderCache.GetInternalColoredShader());
            lineMaterial.hideFlags = HideFlags.HideAndDontSave;
            lineMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            lineMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            lineMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            lineMaterial.SetInt("_ZWrite", 0);
        }

        lineMaterial.SetPass(0);

        GL.PushMatrix();
        GL.Begin(GL.LINES);

        float cs = cellWorldSize;
        Vector3 origin = GridToWorldPos(Vector2Int.zero) - new Vector3(cs * 0.5f, cs * 0.5f, 0f);
        float z = origin.z - 0.01f;

        //格子线
        GL.Color(lineColor);
        for (int x = 0; x <= mapWidth; x++)
        {
            Vector3 from = origin + Vector3.right * x * cs;
            GL.Vertex3(from.x, from.y, z);
            GL.Vertex3(from.x, from.y + mapHeight * cs, z);
        }
        for (int y = 0; y <= mapHeight; y++)
        {
            Vector3 from = origin + Vector3.up * y * cs;
            GL.Vertex3(from.x, from.y, z);
            GL.Vertex3(from.x + mapWidth * cs, from.y, z);
        }

        //边框
        GL.Color(borderColor);
        float w = mapWidth * cs;
        float h = mapHeight * cs;
        GL.Vertex3(origin.x, origin.y, z); GL.Vertex3(origin.x + w, origin.y, z);
        GL.Vertex3(origin.x + w, origin.y, z); GL.Vertex3(origin.x + w, origin.y + h, z);
        GL.Vertex3(origin.x + w, origin.y + h, z); GL.Vertex3(origin.x, origin.y + h, z);
        GL.Vertex3(origin.x, origin.y + h, z); GL.Vertex3(origin.x, origin.y, z);

        GL.End();
        GL.PopMatrix();
    }
    #endregion
}
