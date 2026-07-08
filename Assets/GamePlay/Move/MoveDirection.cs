using UnityEngine;

/// <summary>
/// 移动方向工具类
/// </summary>
public static class MoveDirectionTools
{
    /// <summary>
    /// 将方向转换为格子偏移
    /// </summary>
    public static Vector2Int ToOffset(this MoveDirection dir)
    {
        return dir switch
        {
            MoveDirection.Up => Vector2Int.up,
            MoveDirection.Down => Vector2Int.down,
            MoveDirection.Left => Vector2Int.left,
            MoveDirection.Right => Vector2Int.right,
            _ => Vector2Int.zero
        };
    }

    /// <summary>
    /// 获取反方向
    /// </summary>
    public static MoveDirection Opposite(this MoveDirection dir)
    {
        return dir switch
        {
            MoveDirection.Up => MoveDirection.Down,
            MoveDirection.Down => MoveDirection.Up,
            MoveDirection.Left => MoveDirection.Right,
            MoveDirection.Right => MoveDirection.Left,
            _ => dir
        };
    }
}
