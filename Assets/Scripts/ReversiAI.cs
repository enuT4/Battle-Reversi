using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 싱글 플레이 CPU 착수 로직. MonoBehaviour가 아닌 순수 계산 클래스입니다.
/// 규칙 판정은 전부 ReversiRules를 사용하므로 플레이어와 동일한 규칙이 적용됩니다.
///
/// 난이도
///  - 쉬움  : 가장 많이 뒤집는 수 위주. 상위 몇 개 중 랜덤으로 골라 일부러 빈틈을 남김.
///  - 보통  : 뒤집는 수 + 이 수로 늘어나는 내 확정돌 수를 크게 가산. 동점끼리 랜덤.
///  - 어려움: 2수 탐색(minimax). 내가 둔 뒤 상대의 모든 응수를 가정해 가장 나쁜 결과를 기준으로 평가하고,
///            상대에게 남는 선택지 수(기동력)를 감점. 동점끼리 랜덤.
/// </summary>
public static class ReversiAI
{

    // ---------- 조정용 가중치 ----------
    private const int EasyTopK = 3;                 // 쉬움: 상위 몇 개 중에서 랜덤
    private const float StableWeight = 10f;         // 확정돌 1개 가치
    private const float MobilityWeight = 3f;        // 상대 선택지 1개당 감점
    private const float DiscWeight = 1f;            // 일반 구간 돌 1개 가치
    private const float EndgameDiscWeight = 5f;     // 종반 돌 1개 가치 (결국 개수로 승패가 갈리므로)
    private const int EndgameEmptyThreshold = 8;    // 빈칸이 이 이하면 종반으로 판단
    private const float PassBonus = 15f;            // 내 수 때문에 상대가 패스하게 되는 경우 가산
    private const float TieEpsilon = 0.001f;

    /// <summary>
    /// AI가 둘 좌표를 반환합니다. 둘 곳이 없으면 null.
    /// board : 현재 판 (돌이 놓인 칸만) / blocks : 방해 타일 좌표
    /// </summary>
    public static Vector2Int? ComputeMove(
        IReadOnlyDictionary<Vector2Int, TileKind> board,
        ICollection<Vector2Int> blocks,
        TileKind aiTile,
        TileKind opponentTile,
        SingleDifficulty difficulty)
    {
        var moves = new List<Vector2Int>();
        ReversiRules.GetLegalMoves(board, blocks, aiTile, moves);

        if (moves.Count == 0) return null;
        if (moves.Count == 1) return moves[0];

        var scored = new List<(Vector2Int move, float score)>(moves.Count);
        var afterMine = new Dictionary<Vector2Int, TileKind>();
        var flips = new List<Vector2Int>();

        int myStableBefore = 0;
        if (difficulty == SingleDifficulty.Normal)
            myStableBefore = ReversiRules.CountStable(board, ReversiRules.ComputeStable(board, blocks), aiTile);

        foreach (Vector2Int move in moves)
        {
            CopyBoard(board, afterMine);
            ReversiRules.ApplyMove(afterMine, blocks, move, aiTile, flips);

            float score;
            switch (difficulty)
            {
                case SingleDifficulty.Easy:
                    score = flips.Count;
                    break;
                case SingleDifficulty.Normal:
                    score = ScoreNormal(afterMine, blocks, aiTile, flips.Count, myStableBefore);
                    break;
                default:
                    score = ScoreHard(afterMine, blocks, aiTile, opponentTile);
                    break;
            }
            scored.Add((move, score));
        }

        return difficulty == SingleDifficulty.Easy
            ? PickFromTop(scored, EasyTopK)
            : PickBestWithTies(scored);
    }

    // ===================== 난이도별 점수 =====================

    private static float ScoreNormal(Dictionary<Vector2Int, TileKind> afterMine, ICollection<Vector2Int> blocks,
        TileKind aiTile, int flipCount, int myStableBefore)
    {
        var stable = ReversiRules.ComputeStable(afterMine, blocks);
        int stableGain = ReversiRules.CountStable(afterMine, stable, aiTile) - myStableBefore;
        return flipCount + stableGain * StableWeight;
    }

    private static float ScoreHard(Dictionary<Vector2Int, TileKind> afterMine, ICollection<Vector2Int> blocks,
        TileKind aiTile, TileKind opponentTile)
    {
        var replies = new List<Vector2Int>();
        ReversiRules.GetLegalMoves(afterMine, blocks, opponentTile, replies);

        // 상대가 둘 곳이 없음 → 상대 패스, 내 턴이 다시 옴
        if (replies.Count == 0)
            return Evaluate(afterMine, blocks, aiTile, opponentTile) + PassBonus;

        // 상대가 나에게 가장 불리한 응수를 둔다고 가정 (minimax)
        var afterReply = new Dictionary<Vector2Int, TileKind>();
        var flips = new List<Vector2Int>();
        float worst = float.MaxValue;

        foreach (Vector2Int reply in replies)
        {
            CopyBoard(afterMine, afterReply);
            ReversiRules.ApplyMove(afterReply, blocks, reply, opponentTile, flips);
            float value = Evaluate(afterReply, blocks, aiTile, opponentTile);
            if (value < worst) worst = value;
        }

        // 기동력 감점: 내 수 이후 상대에게 남는 선택지가 많을수록 불리
        return worst - replies.Count * MobilityWeight;
    }

    /// <summary>AI 입장에서 판의 유리함을 점수화합니다. (확정돌 차이 + 돌 개수 차이)</summary>
    private static float Evaluate(Dictionary<Vector2Int, TileKind> board, ICollection<Vector2Int> blocks,
        TileKind aiTile, TileKind opponentTile)
    {
        var stable = ReversiRules.ComputeStable(board, blocks);
        int myStable = ReversiRules.CountStable(board, stable, aiTile);
        int oppStable = ReversiRules.CountStable(board, stable, opponentTile);

        int myDiscs = ReversiRules.CountStones(board, aiTile);
        int oppDiscs = ReversiRules.CountStones(board, opponentTile);

        bool isEndgame = ReversiRules.CountEmpty(board, blocks) <= EndgameEmptyThreshold;
        float discWeight = isEndgame ? EndgameDiscWeight : DiscWeight;

        return (myStable - oppStable) * StableWeight + (myDiscs - oppDiscs) * discWeight;
    }

    // ===================== 선택 =====================

    /// <summary>점수 상위 k개 중 하나를 랜덤으로 고릅니다.</summary>
    private static Vector2Int PickFromTop(List<(Vector2Int move, float score)> scored, int k)
    {
        scored.Sort((a, b) => b.score.CompareTo(a.score));
        int range = Mathf.Min(k, scored.Count);
        return scored[Random.Range(0, range)].move;
    }

    /// <summary>최고 점수 수를 고르되, 동점이 여러 개면 그중 랜덤으로 고릅니다.</summary>
    private static Vector2Int PickBestWithTies(List<(Vector2Int move, float score)> scored)
    {
        float best = float.MinValue;
        foreach (var s in scored)
            if (s.score > best) best = s.score;

        var ties = new List<Vector2Int>();
        foreach (var s in scored)
            if (best - s.score <= TieEpsilon) ties.Add(s.move);

        return ties[Random.Range(0, ties.Count)];
    }

    private static void CopyBoard(IReadOnlyDictionary<Vector2Int, TileKind> src, Dictionary<Vector2Int, TileKind> dst)
    {
        dst.Clear();
        foreach (KeyValuePair<Vector2Int, TileKind> kv in src)
            dst[kv.Key] = kv.Value;
    }
}