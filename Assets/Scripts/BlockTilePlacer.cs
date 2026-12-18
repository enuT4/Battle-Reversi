using System.Collections.Generic;
using UnityEngine;
public class BlockTilePlacer
{
    public const int boardSize = 8;
    public const int blockTileCount = 5;

    public static List<Vector2Int> GeneratePositions()
    {
        var candidates = new List<Vector2Int>(boardSize * boardSize);
        for (int x = 0; x < boardSize; x++)
        {
            for (int y = 0; y < boardSize; y++)
            {
                if (!isInitialCenter(x, y))
                    candidates.Add(new Vector2Int(x, y));
            }
        }

        for (int ii = candidates.Count - 1; ii > 0; ii--)
        {
            int jj = Random.Range(0, ii + 1);
            (candidates[ii], candidates[jj]) = (candidates[jj], candidates[ii]);
        }

        return candidates.GetRange(0, blockTileCount);
    }

    private static bool isInitialCenter(int x, int y)
    {
        bool centerX = x == 3 || x == 4;
        bool centerY = y == 3 || y == 4;
        return centerX && centerY;
    }

    public static void SplitPosFunc(List<Vector2Int> positions, out int[] xs, out int[] ys)
    {
        xs = new int[positions.Count];
        ys = new int[positions.Count];
        for (int ii = 0; ii < positions.Count; ii++)
        {
            xs[ii] = positions[ii].x;
            ys[ii] = positions[ii].y;
        }
    }

    public static List<Vector2Int> Combine(int[] xs, int[] ys)
    {
        var result = new List<Vector2Int>(xs.Length);
        for (int ii = 0; ii < xs.Length; ii++)
            result.Add(new Vector2Int(xs[ii], ys[ii]));
        return result;
    }
}
