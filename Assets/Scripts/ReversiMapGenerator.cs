using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class ReversiMapGenerator : MonoBehaviourPunCallbacks
{
    [SerializeField] private IngameNetworkController networkController;
    SoundManager soundMgr => SoundManager.Instance;

    [Header("Board")]
    [SerializeField] private GameObject tileA;
    [SerializeField] private GameObject tileB;
    [SerializeField] private GameObject blockTile;
    [SerializeField] private Transform boardGroupObj;
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private float clickSnapTolerance = 0.4f;
    bool isBoardCreated = false;
    Dictionary<Vector2Int, GameObject> boardTileList = new Dictionary<Vector2Int, GameObject>();
    BoardTileType tempBoardTileType;
    private const int boardSize = 8;
    private int startPosInt = 0;
    List<Vector2Int> blockStonePositions = new List<Vector2Int>();

    [Header("가능 수 표시")] 
    private bool noMoreMoves = false;

    [Header("타일 관련 변수")]
    private float tileSize = 1f;
    bool _isPlacing = false;
    public bool _isFlipping = false;

    [Header("싱글 플레이")]
    private WaitForSeconds cpuThinkDelay;
    private WaitForSeconds cpuThinkEasyDelay = new WaitForSeconds(0.2f);
    private WaitForSeconds cpuThinkNormalDelay = new WaitForSeconds(0.6f);
    private WaitForSeconds cpuThinkHardDelay = new WaitForSeconds(1.0f);

    SingleDifficulty currentSingleDifficulty;
    bool isCPUThinking = false;

    public TileKind LocalPlayerTileKind { get; private set; }
    public TileKind OpponentPlayerTileKind { get; private set; }
    public TileKind CurrentTurn { get; private set; }
    public Dictionary<Vector2Int, TileKind> BoardState { get; } = new Dictionary<Vector2Int, TileKind>();
    public bool IsGameOver { get; private set; } = false;
    private const int TotalBoardCells = 64;

    private static readonly Vector2Int[] LineDirections =
    {
        new Vector2Int(1,0),
        new Vector2Int(-1,0),
        new Vector2Int(0,1),
        new Vector2Int(0,-1),
        new Vector2Int(1,1),
        new Vector2Int(-1,-1),
        new Vector2Int(1,-1),
        new Vector2Int(-1,1),
    };

    [Header("게임 종료")]
    private float resultPanelDelay = 0.8f;
    int[] finalTileCount = new int[2];
    int winnerPlayerID;
    bool isDraw = false;

    //서버 관련
    private MatchStartData _matchData;
    private readonly List<TileStone> _activeStones = new List<TileStone>();
    private readonly Dictionary<Vector2Int, TileStone> _stoneAt = new Dictionary<Vector2Int, TileStone>();
    private TileStone _lastPlacedStone;

    public event Action<TileKind, bool> OnTurnChanged;
    public event Action<string> OnMoveRejected;
    public event Action OnGameplayLocked;
    public event Action<Vector2Int, TileKind> OnTileStonePlaced;
    public event Action<string> OnNoMoreMove;
    public event Action<int[], string> OnGameEnded;
    public event Action OnConnectionLost;

    public override void OnEnable()
    {
        base.OnEnable();
        networkController.OnMatchDataReady += HandleMatchDataReady;
        networkController.OnTilePlaceReceived += HandleStonePlaceReceived;
        networkController.OnSurrenderReceived += HandleSurrenderReceived;
        networkController.OnOpponentLeftRoom += HandleOpponentLeft;
        networkController.OnLocalDisconnected += HandleLocalDisconnected;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        networkController.OnMatchDataReady -= HandleMatchDataReady;
        networkController.OnTilePlaceReceived -= HandleStonePlaceReceived;
        networkController.OnSurrenderReceived -= HandleSurrenderReceived;
        networkController.OnOpponentLeftRoom -= HandleOpponentLeft;
        networkController.OnLocalDisconnected -= HandleLocalDisconnected;
    }



    private void HandleMatchDataReady(MatchStartData matchData)
    {
        Debug.Log($"HandleMatchDataReady 호출, 현재 타일 수: {boardTileList.Count}\n{System.Environment.StackTrace}");
        _matchData = matchData;

        blockStonePositions = BlockTilePlacer.Combine(_matchData.blockStoneXPositions, _matchData.blockStoneYPositions);
        CreateBoardFunc();
        DetermineLocalPlayerTileFunc();
        PlaceInitStoneFunc();     //시작 블록 배치

        CurrentTurn = _matchData.firstPlayerTile;
        RefreshPlaceableMarks();
        OnTurnChanged?.Invoke(CurrentTurn, noMoreMoves);

        if (IsCPUControlled(CurrentTurn))
            StartCoroutine(PlayCPUTurn());
    }
    void CreateBoardFunc()
    {
        if (isBoardCreated) return;
        for (int y = startPosInt; y < startPosInt + boardSize; y++)
        {
            for (int x = startPosInt; x < startPosInt + boardSize; x++)
            {
                int idx;
                if (IsBlockTilePosition(x, y))
                {
                    idx = 2;
                    tempBoardTileType = BoardTileType.BlockTile;
                }
                else
                {
                    idx = (x + y) % 2 == 0 ? 0 : 1;
                    tempBoardTileType = BoardTileType.NormalTile;
                }
                Vector2 position = new Vector2(x * tileSize, y * tileSize);
                GameObject boardTile = MemoryPoolManager.instance.GetObject("MapTile");
                boardTile.transform.localPosition = position;
                PlaceableTileAnim placeableBoard = boardTile.GetComponent<PlaceableTileAnim>();
                placeableBoard.SetSpriteFunc(idx);
                placeableBoard.TurnSquareOn(false);
                boardTile.GetComponent<BoardTile>().SetBoardTileTypeFunc(tempBoardTileType);
                boardTileList.Add(new Vector2Int(x, y), boardTile);
                boardTile.SetActive(true);
            }
        }
        transform.localScale = Vector2.one * .8f;
        isBoardCreated = true;
    }


    private bool IsBlockTilePosition(int x, int y)
    {
        Vector2Int tempCoord = new Vector2Int(x - startPosInt, y - startPosInt);
        return blockStonePositions.Contains(tempCoord);
    }

    private void DetermineLocalPlayerTileFunc()
    {
        int myActerNum = PhotonNetwork.LocalPlayer.ActorNumber;
        LocalPlayerTileKind = myActerNum == _matchData.firstPlayerID ? _matchData.firstPlayerTile : _matchData.secondPlayerTile;
        Debug.Log($"[ReversiMapGenerator] 내 타일 : {LocalPlayerTileKind.tileColor}/{LocalPlayerTileKind.tileShape}");
        OpponentPlayerTileKind = myActerNum == _matchData.firstPlayerID ? _matchData.secondPlayerTile : _matchData.firstPlayerTile;
        Debug.Log($"[ReversiMapGenerator] 상대 타일 : {OpponentPlayerTileKind.tileColor}/{OpponentPlayerTileKind.tileShape}");
    }

    private void PlaceInitStoneFunc()
    {
        SpawnStone(new Vector2Int(3, 3), _matchData.firstPlayerTile);
        SpawnStone(new Vector2Int(4, 4), _matchData.firstPlayerTile);
        SpawnStone(new Vector2Int(3, 4), _matchData.secondPlayerTile);
        SpawnStone(new Vector2Int(4, 3), _matchData.secondPlayerTile);
    }

    public TileStone SpawnStone(Vector2Int boardCoord, TileKind tileKind)
    {
        GameObject TileStoneObj = MemoryPoolManager.instance.GetObject("TileGroup");
        TileStone stone = TileStoneObj.GetComponent<TileStone>();
        stone.SetBoardPosition(boardCoord, cellSize);
        stone.SetTileKindSprite(tileKind);
        stone.SetIngameTileKinds(LocalPlayerTileKind, OpponentPlayerTileKind, tileKind);

        BoardState[boardCoord] = tileKind;
        _activeStones.Add(stone);
        _stoneAt[boardCoord] = stone;

        return stone;
    }
    

    private void RefreshPlaceableMarks()
    {
        int markCount = 0;
        foreach (var tile in boardTileList)
        {
            GameObject value = tile.Value;
            value.GetComponent<PlaceableTileAnim>().TurnSquareOn(false);
        }
            
        foreach (var pair in boardTileList)
        {
            Vector2Int key = pair.Key;
            GameObject value = pair.Value;
            bool isStonePlaceable = IsPlaceable(key);
            if(CurrentTurn == LocalPlayerTileKind)
                value.GetComponent<PlaceableTileAnim>().TurnSquareOn(isStonePlaceable);
            if (isStonePlaceable) markCount++;
        }
        if (markCount == 0)
        {
            if (noMoreMoves)
            {
                //게임 끝내는 함수 호출
                IsGameOver = true;
                DetermineWinnerFunc();
                OnGameEnded?.Invoke(finalTileCount, null);
            }
            else
            {
                //둘 곳이 없다
                noMoreMoves = true;
                AdvanceTurn();
            } 
        }
        else
        {
            noMoreMoves = false;
        }

    }

    private bool IsPlaceable(Vector2Int targetPos)
    {
        if (!boardTileList.TryGetValue(targetPos, out GameObject boardTile))
        {
            Debug.LogWarning($"보드에 존재하지 않는 좌표: {targetPos}");
            return false;
        }

        BoardTile tile = boardTile.GetComponent<BoardTile>();

        if (tile == null)
        {
            Debug.LogError($"BoardTile 컴포넌트가 없습니다: {targetPos}");
            return false;
        }

        if (tile.BoardTileType != BoardTileType.NormalTile)
            return false;

        if (BoardState.ContainsKey(targetPos))
            return false;

        foreach (Vector2Int dir in LineDirections)
        {
            if (CanFlipInDirection(targetPos, dir))
                return true;
        }
        return false;
    }

    private bool CanFlipInDirection(Vector2Int startPos, Vector2Int dir)
    {
        Vector2Int checkPos = startPos + dir;

        //첫번째 칸이 보드 밖이거나 타일이 없는 경우
        if (!boardTileList.TryGetValue(checkPos, out GameObject nextTile))
            return false;
        BoardTile nextBoardTile = nextTile.GetComponent<BoardTile>();
        if (nextBoardTile == null)
            return false;

        //첫째 칸이 장애물인 경우
        if (nextBoardTile.BoardTileType == BoardTileType.BlockTile)
            return false;

        //첫째 칸에 돌이 없는 경우
        if (!BoardState.TryGetValue(checkPos, out TileKind nextTileKind))
            return false;

        //첫째 칸이 상대방 돌이 아닐 경우
        if (nextTileKind == CurrentTurn)
            return false;

        //상대방 돌일 경우 -> 한 칸 더 갔을 때 내 돌일 때까지 연속 탐색
        checkPos += dir;

        while (boardTileList.TryGetValue(checkPos, out GameObject currentTile))
        {
            BoardTile currentBoardTile = currentTile.GetComponent<BoardTile>();
            if (currentBoardTile == null)
                return false;

            if (currentBoardTile.BoardTileType == BoardTileType.BlockTile)
                return false;

            if (!BoardState.TryGetValue(checkPos, out TileKind currenTileKind))
                return false;

            if (currenTileKind == CurrentTurn)
                return true;

            if (currenTileKind != CurrentTurn)
            {
                checkPos += dir;
                continue;
            }

            return false;
        }
        return false;

    }


    private void AdvanceTurn()
    {
        _isPlacing = false;
        CurrentTurn = CurrentTurn == _matchData.firstPlayerTile ? _matchData.secondPlayerTile : _matchData.firstPlayerTile;
        OnTurnChanged?.Invoke(CurrentTurn, noMoreMoves);
        RefreshPlaceableMarks();
    }



    // Start is called before the first frame update
    void Start()
    {
        StopAllCoroutines();
        soundMgr.StopResultSoundFunc();
        soundMgr.PlayIngameBGMFunc();
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { "isReady", false } });
    }


    // Update is called once per frame
    void Update()
    {
        if (_matchData == null || IsGameOver)
            return;

        if (!Input.GetMouseButtonDown(0))
            return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;
        TryPlaceTileStoneAtScreenPoint(Input.mousePosition);
    }

    private void TryPlaceTileStoneAtScreenPoint(Vector3 screenPos)
    {
        if (CurrentTurn != LocalPlayerTileKind)
        {
            Debug.Log("[ReversiMapGenerator] 내 턴이 아닙니다.");
            return;
        }
        if (_isPlacing)
        {
            Debug.Log("착수 처리중입니다.");
            return;
        }
        if (_isFlipping)
        {
            Debug.Log("뒤집기 처리중입니다.");
            return;
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[ReversiMapGenerator] Main Camera를 찾을 수 없습니다.");
            return;
        }

        Vector3 worldPoint = cam.ScreenToWorldPoint(screenPos);
        Vector3 local = boardGroupObj.InverseTransformPoint(worldPoint);

        int gx = Mathf.RoundToInt(local.x / cellSize);
        int gy = Mathf.RoundToInt(local.y / cellSize);
        var coord = new Vector2Int(gx, gy);

        if (!IsWithinBoard(coord))
            return;

        Vector2 nearestGridLocal = new Vector2(gx * cellSize, gy * cellSize);
        if (Vector2.Distance(new Vector2(local.x, local.y), nearestGridLocal) > cellSize * clickSnapTolerance)
            return;

        if (BoardState.ContainsKey(coord))
        {
            Debug.Log("[ReversiMapGenerator] 이미 타일이 있는 칸입니다.");
            return;
        }

        if (!IsPlaceable(coord))
        {
            ShowForbiddenMoveMessage("둘 수 없는 칸입니다.");
            return;
        }

        _isPlacing = true;
        networkController.SendPlaceStone(coord, CurrentTurn);
    }

    private void ShowForbiddenMoveMessage(string message)
    {
        Debug.Log($"[ReversiMapGenerator] {message}");
        OnMoveRejected?.Invoke(message);
    }

    private bool IsWithinBoard(Vector2Int coord)
    {
        return 0 <= coord.x && coord.x < BlockTilePlacer.boardSize && 0 <= coord.y && coord.y < BlockTilePlacer.boardSize;
    }

    private void HandleStonePlaceReceived(Vector2Int coord, TileKind tile)
    {
        if (IsGameOver) return;

        if (tile != CurrentTurn || !IsPlaceable(coord))
        {
            Debug.LogWarning($"[ReversiMapGenerator] 잘못된 착수입니다.");
            return;
        }

        int currentTurnID = CurrentTurn == _matchData.firstPlayerTile ? _matchData.firstPlayerID : _matchData.secondPlayerID;
        if (!networkController.IsSingleMatch && networkController.senderActorNumber != currentTurnID)
        {
            Debug.LogWarning($"[ReversiMapGenerator] 현재 착수 요청한 사람의 턴이 아닙니다.");
            return;
        }

        if (BoardState.ContainsKey(coord))
        {
            Debug.LogWarning($"[ReversiMapGenerator] 이미 돌이 있는 칸에 대한 착수 요청을 무시했습니다: {coord}");
            return;
        }

        _isPlacing = false;
        TileStone placedTileStone = SpawnStone(coord, tile);
        soundMgr.PlayTilePlaceFunc();

        OnTileStonePlaced?.Invoke(coord, tile);

        FlipStoneFunc(BuildLineCoords(coord, tile));

        AdvanceTurn();
        if (IsCPUControlled(CurrentTurn))
            StartCoroutine(PlayCPUTurn());
    }

    private void FlipStoneFunc(List<Vector2Int> coordList)
    {
        _isFlipping = true;
        foreach (Vector2Int coord in coordList)
        {
            if (_stoneAt.TryGetValue(coord, out TileStone tile))
                StartCoroutine(tile.FlipCoroutine(this));
            BoardState[coord] = CurrentTurn;
        }
    }

    private List<Vector2Int> BuildLineCoords(Vector2Int placedCoord, TileKind placedTileKind)
    {
        List<Vector2Int> resultList = new List<Vector2Int>();


        foreach (Vector2Int dir in LineDirections)
        {
            List<Vector2Int> tempList = new List<Vector2Int>();
            Vector2Int cursor = placedCoord + dir;
            bool isFlip = false;
            while (BoardState.TryGetValue(cursor, out TileKind tile))
            {
                if (tile == placedTileKind)
                {
                    isFlip = true;
                    break;
                }
                tempList.Add(cursor);
                cursor += dir;
            }

            if (isFlip)
                resultList.AddRange(tempList);

            tempList.Clear();
        }

        return resultList;
    }

    public void RequestSurrender()
    {
        if (IsGameOver) return;
        networkController.SendSurrender();
    }

    
    private void  HandleSurrenderReceived(int surrenderingActorNumber)
    {
        HandlePlayerDisconnected(surrenderingActorNumber, "항복으로 종료되었습니다.");
        Debug.Log($"[ReversiMapGenerator] Player #{surrenderingActorNumber} 항복");
    }


    private void HandleOpponentLeft(int otherActorNumber)
    {
        HandlePlayerDisconnected(otherActorNumber, "상대방이 게임을 나갔습니다.");
        Debug.Log($"[ReversiMapGenerator] 상대(#{otherActorNumber})가 대전 중 나감");
    }

    private void HandlePlayerDisconnected(int accordingPlayerID, string endMessage)
    {
        if (IsGameOver || _matchData == null)
            return;

        bool firstPlayerLost = accordingPlayerID == _matchData.firstPlayerID;
        TileKind winnerTile = firstPlayerLost ? _matchData.secondPlayerTile : _matchData.firstPlayerTile;
        winnerPlayerID = firstPlayerLost ? _matchData.secondPlayerID : _matchData.firstPlayerID;
        finalTileCount[0] = firstPlayerLost ? 0 : 1;
        finalTileCount[1] = firstPlayerLost ? 1 : 0;

        IsGameOver = true;
        OnGameplayLocked?.Invoke();

        StartCoroutine(DelayedGameEnded(finalTileCount, endMessage));
    }



    private IEnumerator DelayedGameEnded(int[] finalCount, string extraNote)
    {
        yield return new WaitForSeconds(resultPanelDelay);
        OnGameEnded?.Invoke(finalCount, extraNote);
    }

    private void HandleLocalDisconnected(string cause)
    {
        if (IsGameOver) return;

        Debug.LogWarning($"[ReversiMapGenerator] 연결 끊김: {cause}");

        IsGameOver = true;
        OnGameplayLocked?.Invoke();

        OnConnectionLost?.Invoke();
    }

    private void DetermineWinnerFunc()
    {
        int firstPlayerCount = 0;
        int secondPlayerCount = 0;
        foreach (var pair in BoardState)
        {
            if (pair.Value == _matchData.firstPlayerTile)
                firstPlayerCount++;
            else if (pair.Value == _matchData.secondPlayerTile)
                secondPlayerCount++;
        }
        finalTileCount[0] = firstPlayerCount;
        finalTileCount[1] = secondPlayerCount;
        isDraw = firstPlayerCount == secondPlayerCount ? true : false;
        Debug.Log("Game Over : FirstTile : " + firstPlayerCount + ", SecondTile : " + secondPlayerCount);
    }

    #region SinglePlay

    public bool IsCPUControlled(TileKind tile)
    {
        if (!networkController.IsSingleMatch || _matchData == null)
            return false;

        int playerIDforTileKind = tile == _matchData.firstPlayerTile ? _matchData.firstPlayerID : _matchData.secondPlayerID;
        return playerIDforTileKind == SinglePlayerManager.CPUActorID;
    }

    private IEnumerator PlayCPUTurn()
    {
        if (IsGameOver)
            yield break;

        yield return new WaitUntil(() => !_isFlipping);

        currentSingleDifficulty = SinglePlayerSettings.difficulty;
        cpuThinkDelay = DetermineCPUDelay(currentSingleDifficulty);
        yield return cpuThinkDelay;

        if (IsGameOver) yield break;


        TileKind cpuTile = CurrentTurn;
        TileKind playerTile = cpuTile == _matchData.firstPlayerTile ? _matchData.secondPlayerTile : _matchData.firstPlayerTile;

        Vector2Int? move = ReversiAI.ComputeMove(BoardState,
            blockStonePositions, cpuTile, playerTile, SinglePlayerSettings.difficulty);

        if (!move.HasValue)
        {
            Debug.LogWarning("[ReversiMapGenerator] CPU가 둘 곳을 찾지 못했습니다.");
            yield break;
        }

        networkController.SendPlaceStone(move.Value, cpuTile);
    }

    private WaitForSeconds DetermineCPUDelay(SingleDifficulty difficulty)
    {
        switch (difficulty)
        {
            case SingleDifficulty.Easy:
                return cpuThinkEasyDelay;
            case SingleDifficulty.Normal:
                return cpuThinkNormalDelay;
            case SingleDifficulty.Hard:
                return cpuThinkHardDelay;
            default:
                return null;
        }
    }

    #endregion

}
