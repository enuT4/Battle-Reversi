using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 리버시 규칙 판정만 담당하는 순수 계산 클래스.
/// 실제 게임(ReversiMapGenerator)과 AI(ReversiAI)가 같은 함수를 쓰도록 해서
/// 사람과 CPU에게 완전히 동일한 규칙이 적용되게 합니다.
///
/// 좌표계: (0,0) ~ (7,7). 방해 타일(blocks)과 보드 밖은 "벽"으로 취급합니다.
/// board에는 돌이 놓인 칸만 들어 있습니다. (빈칸/방해 타일은 키가 없음)
/// </summary>
public static class ReversiRules
{
    public const int BoardSize = 8;


    public static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(-1, -1),
        new Vector2Int(1, -1), new Vector2Int(-1, 1),
    };

    /// <summary>뒤집힘이 일어날 수 있는 4개의 축 (각 축은 dir / -dir 양방향)</summary>
    public static readonly Vector2Int[] Axes =
    {
        new Vector2Int(1, 0), new Vector2Int(0, 1),
        new Vector2Int(1, 1), new Vector2Int(1, -1),
    };

    public static bool IsInside(Vector2Int c)
        => c.x >= 0 && c.x < BoardSize && c.y >= 0 && c.y < BoardSize;

    public static bool IsWall(Vector2Int c, ICollection<Vector2Int> blocks)
        => !IsInside(c) || blocks.Contains(c);

    // ===================== 착수 판정 =====================

    /// <summary>tile이 coord에 둘 수 있는지 (빈칸이고, 한 방향 이상 뒤집을 수 있음)</summary>
    public static bool IsPlaceable(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        Vector2Int coord, TileKind tile)
    {
        if (IsWall(coord, blocks) || board.ContainsKey(coord))
            return false;

        foreach (Vector2Int dir in Directions)
        {
            Vector2Int cur = coord + dir;
            bool seenOpponent = false;

            while (!IsWall(cur, blocks) && board.TryGetValue(cur, out TileKind kind))
            {
                if (kind == tile)
                {
                    if (seenOpponent) return true;
                    break;
                }
                seenOpponent = true;
                cur += dir;
            }
        }
        return false;
    }

    public static void GetLegalMoves(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        TileKind tile, List<Vector2Int> result)
    {
        result.Clear();
        for (int y = 0; y < BoardSize; y++)
        {
            for (int x = 0; x < BoardSize; x++)
            {
                var c = new Vector2Int(x, y);
                if (IsPlaceable(board, blocks, c, tile))
                    result.Add(c);
            }
        }
    }

    public static int CountLegalMoves(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        TileKind tile)
    {
        int count = 0;
        for (int y = 0; y < BoardSize; y++)
            for (int x = 0; x < BoardSize; x++)
                if (IsPlaceable(board, blocks, new Vector2Int(x, y), tile))
                    count++;
        return count;
    }

    /// <summary>tile이 coord에 두었을 때 뒤집히는 좌표들을 result에 담습니다. (착수 자체는 하지 않음)</summary>
    public static void CollectFlips(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        Vector2Int coord, TileKind tile, List<Vector2Int> result)
    {
        result.Clear();
        foreach (Vector2Int dir in Directions)
        {
            int start = result.Count;
            Vector2Int cur = coord + dir;
            bool closed = false;

            while (!IsWall(cur, blocks) && board.TryGetValue(cur, out TileKind kind))
            {
                if (kind == tile)
                {
                    closed = true;
                    break;
                }
                result.Add(cur);
                cur += dir;
            }

            if (!closed)
                result.RemoveRange(start, result.Count - start);
        }
    }

    /// <summary>board에 실제로 착수하고 뒤집기까지 적용합니다. 뒤집힌 좌표는 flipsBuffer에 남습니다.</summary>
    public static void ApplyMove(Dictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        Vector2Int coord, TileKind tile, List<Vector2Int> flipsBuffer)
    {
        CollectFlips(board, blocks, coord, tile, flipsBuffer);
        board[coord] = tile;
        foreach (Vector2Int f in flipsBuffer)
            board[f] = tile;
    }

    // ===================== 확정돌 판정 =====================

    /// <summary>
    /// 판 위에서 "절대 뒤집히지 않는 돌"(확정돌)의 좌표를 모두 구합니다. 타일 구분 없이 반환합니다.
    ///
    /// 돌은 4개의 축 중 하나를 따라서만 뒤집히므로, 4축이 모두 안전하면 확정돌입니다.
    /// 한 축이 안전한 조건 (하나라도 만족하면 됨):
    ///  1) 양 방향 중 한쪽 바로 옆이 벽(보드 밖 / 방해 타일)
    ///  2) 양 방향 중 한쪽 바로 옆이 같은 타일의 확정돌 (그 돌까지 같이 뒤집어야 하므로 불가능)
    ///  3) 벽과 벽 사이 그 축 구간에 빈칸이 하나도 없음 (더 둘 곳이 없음)
    /// 2)번 때문에 확정돌이 전파되므로, 변화가 없을 때까지 반복합니다.
    /// </summary>
    public static HashSet<Vector2Int> ComputeStable(IReadOnlyDictionary<Vector2Int, TileKind> board,
        ICollection<Vector2Int> blocks)
    {
        var stable = new HashSet<Vector2Int>();
        bool changed = true;

        while (changed)
        {
            changed = false;
            foreach (KeyValuePair<Vector2Int, TileKind> kv in board)
            {
                if (stable.Contains(kv.Key)) continue;

                bool allAxesSafe = true;
                foreach (Vector2Int axis in Axes)
                {
                    if (!IsAxisSafe(board, blocks, stable, kv.Key, kv.Value, axis))
                    {
                        allAxesSafe = false;
                        break;
                    }
                }

                if (allAxesSafe)
                {
                    stable.Add(kv.Key);
                    changed = true;
                }
            }
        }
        return stable;
    }

    public static int CountStable(IReadOnlyDictionary<Vector2Int, TileKind> board, HashSet<Vector2Int> stable,
        TileKind tile)
    {
        int count = 0;
        foreach (Vector2Int c in stable)
            if (board.TryGetValue(c, out TileKind kind) && kind == tile)
                count++;
        return count;
    }

    private static bool IsAxisSafe(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        HashSet<Vector2Int> stable, Vector2Int pos, TileKind tile, Vector2Int axis)
    {
        Vector2Int a = pos + axis;
        Vector2Int b = pos - axis;

        // 1) 한쪽이 벽
        if (IsWall(a, blocks) || IsWall(b, blocks))
            return true;

        // 2) 한쪽이 같은 타일의 확정돌
        if (IsStableSameTile(board, stable, a, tile) || IsStableSameTile(board, stable, b, tile))
            return true;

        // 3) 축 구간이 꽉 참
        return IsRayFull(board, blocks, pos, axis) && IsRayFull(board, blocks, pos, -axis);
    }

    private static bool IsStableSameTile(IReadOnlyDictionary<Vector2Int, TileKind> board, HashSet<Vector2Int> stable,
        Vector2Int c, TileKind tile)
        => stable.Contains(c) && board.TryGetValue(c, out TileKind kind) && kind == tile;

    private static bool IsRayFull(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        Vector2Int pos, Vector2Int dir)
    {
        Vector2Int cur = pos + dir;
        while (!IsWall(cur, blocks))
        {
            if (!board.ContainsKey(cur)) return false;
            cur += dir;
        }
        return true;
    }

    // ===================== 기타 =====================

    public static int CountStones(IReadOnlyDictionary<Vector2Int, TileKind> board, TileKind tile)
    {
        int count = 0;
        foreach (KeyValuePair<Vector2Int, TileKind> kv in board)
            if (kv.Value == tile) count++;
        return count;
    }

    public static int CountEmpty(IReadOnlyDictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks)
        => BoardSize * BoardSize - blocks.Count - board.Count;
}