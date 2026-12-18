using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;



[RequireComponent(typeof(PhotonView))]
public class IngameNetworkController : MonoBehaviourPunCallbacks
{
    [Header("-------- 씬 전환 --------")]
    [SerializeField] private string readyRoomSceneName = "ReadyScene";

    public MatchStartData MatchData { get; private set; }
    public bool IsSingleMatch { get; private set; }
    public bool IsQueueMatch { get; private set; }
    public int LocalActorNumber => PhotonNetwork.LocalPlayer.ActorNumber;
    public bool IsMasterClient => PhotonNetwork.IsMasterClient;

    public event Action OnMatchContextReady;
    public event Action<MatchStartData> OnMatchDataReady;

    public event Action<Vector2Int, TileKind> OnTilePlaceReceived;

    public event Action<int> OnSurrenderReceived;
    public event Action<int> OnOpponentLeftRoom;
    public event Action<string> OnLocalDisconnected;

    private bool _leavingtoLobby = false;

    public int senderActorNumber;

    void Start() => StartFunc();
    // Start is called before the first frame update
    void StartFunc()
    {
        string matchType = PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(
            RoomMatchType.PropertyKey, out object matchTypeObj) ? matchTypeObj as string : null;
        IsQueueMatch = RoomMatchType.Queue.Equals(matchType);
        IsSingleMatch = RoomMatchType.Single.Equals(matchType);
        
        OnMatchContextReady?.Invoke();
        
        TryLoadMatchStartDataFunc();
    }

    private void TryLoadMatchStartDataFunc()
    {
        if (MatchData != null) return;
        MatchData = MatchStartData.FromRoomProperties(PhotonNetwork.CurrentRoom.CustomProperties);
        if (MatchData == null)
        {
            Debug.LogWarning("[IngameNetworkController] MatchStartData가 아직 도착하지 않았습니다. 수신 대기합니다...");
            return;
        }

        OnMatchDataReady?.Invoke(MatchData);
    }
    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        
        if (propertiesThatChanged.ContainsKey(MatchStartData.FirstPlayerIDKey))
            TryLoadMatchStartDataFunc();
    }

    public string GetPlayerNickname(int actorNumber)
    {
        Player player = PhotonNetwork.CurrentRoom.GetPlayer(actorNumber);
        return player != null ? player.NickName : null;
    }

    public void SendPlaceStone(Vector2Int coord, TileKind tile)
    {
        photonView.RPC(nameof(RPC_PlaceStone), RpcTarget.All, coord.x, coord.y, (int)tile.tileColor, (int)tile.tileShape);
    }

    public void SendSurrender()
    {
        photonView.RPC(nameof(RPC_Surrender), RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber);
    }

    [PunRPC]
    private void RPC_PlaceStone(int x, int y, int colorInt, int shapeInt, PhotonMessageInfo info)
    {
        senderActorNumber = info.Sender.ActorNumber;
        OnTilePlaceReceived?.Invoke(new Vector2Int(x, y), new TileKind((TileColor)colorInt, (TileShape)shapeInt));
    }

    [PunRPC]
    private void RPC_Surrender(int surrenderingActorNumber)
    {
        OnSurrenderReceived?.Invoke(surrenderingActorNumber);
    }


    public void ReturnToReadyRoomOfRematchFunc()
    {
        if (IsSingleMatch)
        {
            MatchStartData matchData = SinglePlayerManager.BuildMatchStartData();
            PhotonNetwork.CurrentRoom.SetCustomProperties(matchData.ToRoomProperties());
            PhotonNetwork.LoadLevel(SceneManager.GetActiveScene().name);
            return;
        }
        

        if (PhotonNetwork.IsMasterClient)
            PhotonNetwork.LoadLevel(readyRoomSceneName);
    }

    public void GotoLobbyFunc()
    {
        if (!PhotonNetwork.IsConnected)
        {
            SceneManager.LoadScene(readyRoomSceneName);
            return;
        }

        _leavingtoLobby = true;
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        if (_leavingtoLobby)
        {
            _leavingtoLobby = false;
            SceneManager.LoadScene(readyRoomSceneName);
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        OnOpponentLeftRoom?.Invoke(otherPlayer.ActorNumber);
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        OnLocalDisconnected?.Invoke(cause.ToString());
    }
}
