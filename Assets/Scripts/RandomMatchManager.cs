using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using UnityEngine;

public class RandomMatchManager : MonoBehaviourPunCallbacks
{
    private const int emptyRoomTtlMs = 0;
    private const int playerTtlMs = 0;

    private bool _isSearching = false;
    private bool _isInQueueRoom = false;
    private bool _suppressNextCancelEvent = false;


    public bool IsHost { get; private set; }

    public bool IsSearching => _isSearching;

    public System.Action OnSearchStarted;
    public System.Action OnWaitingForOpponent;
    public System.Action OnMatchFound;
    public System.Action<string> OnQueueFailed;
    public System.Action OnQueueCancelled;
    private bool _matchReady;

    public void EnterQueueFunc()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("[RandomMatchManager] Photon Master 서버에 연결되어 있지 않습니다.");
            OnQueueFailed?.Invoke("서버에 연결되어 있지 않습니다.");
            return;
        }

        if (_isSearching || PhotonNetwork.InRoom)
        {
            Debug.LogWarning("[RandomMatchManager] 이미 매칭을 진행중입니다.");
            return;
        }

        _matchReady = false;
        _isSearching = true;
        OnSearchStarted?.Invoke();

        Hashtable filter = new Hashtable { { RoomMatchType.PropertyKey, RoomMatchType.Queue } };
        RoomOptions options = new RoomOptions
        {
            MaxPlayers = 2,
            IsVisible = true,
            IsOpen = true,
            EmptyRoomTtl = emptyRoomTtlMs,
            PlayerTtl = playerTtlMs,
            CustomRoomProperties = new Hashtable { { RoomMatchType.PropertyKey, RoomMatchType.Queue} },
            CustomRoomPropertiesForLobby = new string[] { RoomMatchType.PropertyKey }
        };

        Debug.Log("[RandomMatchManager] 매칭 시도 (JoinRandomOrCreateRoom");
        
        TilePreference.SyncLocaltoRoom();

        PhotonNetwork.JoinRandomOrCreateRoom(
            expectedCustomRoomProperties: filter,
            expectedMaxPlayers: 2,
            matchingType: MatchmakingMode.FillRoom,
            typedLobby: null,
            sqlLobbyFilter: null,
            roomName: null,
            roomOptions: options);
    }


    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        if (!_isSearching) return;

        Debug.LogError($"[RandomMatchManager] 매칭 요청 실패 ({returnCode}): {message}");
        _isSearching = false;
        OnQueueFailed?.Invoke("매칭에 실패했습니다. 잠시 후 다시 시도해주세요.");
    }

    public override void OnCreatedRoom()
    {
        if (!IsQueueRoom()) return;

        IsHost = true;
        _isInQueueRoom = true;

        if (!_isSearching)
        {
            Debug.Log("[RandomMatchManager] 취소 이후 도착한 방 생성 응답 - 즉시 퇴장");
            _suppressNextCancelEvent = true;
            PhotonNetwork.LeaveRoom();
            return;
        }

        Debug.Log("[RandomMatchManager] 대기 방 생성 완료. 상대를 기다립니다.");
        OnWaitingForOpponent?.Invoke();
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        if (!_isSearching) return;

        Debug.LogError($"[RandomMatchManager]  대기 방 생성 실패 ({returnCode}): {message}");
        _isSearching = false;
        OnQueueFailed?.Invoke("매칭 방 생성에 실패했습니다. 잠시 후 다시 시도해주세요.");
    }

    public override void OnJoinedRoom()
    {
        if (!IsQueueRoom()) return;

        IsHost = PhotonNetwork.CurrentRoom.PlayerCount == 1;
        _isInQueueRoom = true;

        if (!_isSearching)
        {
            Debug.Log("[RandomMatchManager] 취소 이후 도착한 입장 응답 - 즉시 퇴장");
            _suppressNextCancelEvent = true;
            PhotonNetwork.LeaveRoom();
            return;
        }

        Debug.Log($"[RandomMatchManager] 방 입장 완료. 인원 : {PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}");

        if (!IsHost && PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers)
        {
            HandleMatchFoundFunc();
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (!IsQueueRoom()) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers)
            HandleMatchFoundFunc();
        //TilePreference.GetOrDefault(newPlayer, out TileKind homeTile, out TileKind awayTile);
        //Debug.Log($"타일1 : {homeTile.tileColor}/{homeTile.tileShape}");
        //Debug.Log($"타일2 : {awayTile.tileColor}/{awayTile.tileShape}");
        //Debug.Log($"[RandomMatchManager] 상대 입장: {newPlayer.NickName}");
    }

    public override void OnRoomPropertiesUpdate(Hashtable changed)
    {
        if (_matchReady || !IsQueueRoom()) return;
        if (!changed.ContainsKey(MatchStartData.FirstPlayerIDKey)) return;
        if (MatchStartData.FromRoomProperties(PhotonNetwork.CurrentRoom.CustomProperties) == null) return;
    
        _matchReady = true;
        Debug.Log("[RandomMatchManager] 매칭 완료");
        OnMatchFound?.Invoke();
    }

    private void HandleMatchFoundFunc()
    {
        _isSearching = false;
        if (!PhotonNetwork.IsMasterClient) return;

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        MatchStartData matchData = BuildMatchStartData();
        PhotonNetwork.CurrentRoom.SetCustomProperties(matchData.ToRoomProperties());
        PhotonNetwork.SendAllOutgoingCommands();
    }

    private MatchStartData BuildMatchStartData()
    {
        Player[] players = PhotonNetwork.PlayerList;
        bool isp0First = Random.value < .5f;
        Player firstPlayer = isp0First ? players[0] : players[1];
        Player secondPlayer = isp0First ? players[1] : players[0];

        TilePreference.GetOrDefault(firstPlayer, out TileKind firstHome, out TileKind firstAway);
        TilePreference.GetOrDefault(secondPlayer, out TileKind secondHome, out TileKind secondAway);
        TileResolver.TileResolveFunc(firstHome, firstAway, secondHome, secondAway, out TileKind firstTile, out TileKind secondTile);
        List<Vector2Int> blockStonePositions = BlockTilePlacer.GeneratePositions();
        BlockTilePlacer.SplitPosFunc(blockStonePositions, out int[] xPos, out int[] yPos);

        return new MatchStartData(firstPlayer.ActorNumber, secondPlayer.ActorNumber, xPos, yPos, firstTile, secondTile);
    }

    public void CancelQueueFunc()
    {
        if (!_isSearching && !_isInQueueRoom)
            return;

        _isSearching = false;

        if (_isInQueueRoom)
            PhotonNetwork.LeaveRoom();
        else
            OnQueueCancelled?.Invoke();
    }

    public override void OnLeftRoom()
    {
        if (!_isInQueueRoom)
            return;

        _isInQueueRoom = false;
        IsHost = false;

        if (_suppressNextCancelEvent)
        {
            _suppressNextCancelEvent = false;
            return;
        }

        OnQueueCancelled?.Invoke();
    }

    private bool IsQueueRoom()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            return false;
        }

        return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(RoomMatchType.PropertyKey, out object value)
            && RoomMatchType.Queue.Equals(value as string);
    }

}
