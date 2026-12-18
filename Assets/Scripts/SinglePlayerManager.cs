using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class SinglePlayerManager : MonoBehaviourPunCallbacks
{
    public const int CPUActorID = -1;


    [SerializeField] private string battleSceneName = "BattleReversi";
    private bool _startingSinglePlayer = false;
    private bool _disconnectingToOffline = false;

    public void CheckOfflineBeforeStartFunc()
    {
        if (PhotonNetwork.IsConnected && !PhotonNetwork.OfflineMode)
        {
            _disconnectingToOffline = true;
            PhotonNetwork.Disconnect();
            return;
        }
        StartSinglePlayerMatchFunc();
    }

    private void StartSinglePlayerMatchFunc()
    {        
        _startingSinglePlayer = true;

        PhotonNetwork.NickName = "플레이어";
        PhotonNetwork.OfflineMode = true;

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = 1,
            CustomRoomProperties = new Hashtable { { RoomMatchType.PropertyKey, RoomMatchType.Single} },
        };

        Debug.Log("[SinglePlayerManager] 싱글 플레이 방 생성 (OfflineMode)");
        PhotonNetwork.CreateRoom("SinglePlayerRoom", options);
    }

    public override void OnCreatedRoom()
    {
        if (!_startingSinglePlayer) return;
        _startingSinglePlayer = false;

        MatchStartData matchData = BuildMatchStartData();
        PhotonNetwork.CurrentRoom.SetCustomProperties(matchData.ToRoomProperties());
        PhotonNetwork.LoadLevel(battleSceneName);
    }


    public static MatchStartData BuildMatchStartData()
    {
        int myActorID = PhotonNetwork.LocalPlayer.ActorNumber;

        bool isPlayerFirst = SinglePlayerSettings.firstMode switch
        {
            SingleFirstPlayerMode.Player => true,
            SingleFirstPlayerMode.CPU => false,
            _ => Random.value < 0.5f,
        };

        int firstID = isPlayerFirst ? myActorID : CPUActorID;
        int secondID = isPlayerFirst ? CPUActorID : myActorID;
        TileKind firstTileKind = isPlayerFirst ? SinglePlayerSettings.playerTileKind : SinglePlayerSettings.cpuTileKind;
        TileKind secondTileKind = isPlayerFirst ? SinglePlayerSettings.cpuTileKind : SinglePlayerSettings.playerTileKind;

        var blockTilePositions = BlockTilePlacer.GeneratePositions(); 
        BlockTilePlacer.SplitPosFunc(blockTilePositions, out int[] blockXPos, out int[] blockYPos);
        //테스트용 코드
        //TileKind tempTileKind = new TileKind(TileColor.Green, TileShape.Star);
        //firstTileKind = isPlayerFirst ? SinglePlayerSettings.playerTileKind : tempTileKind;
        //secondTileKind = isPlayerFirst ? tempTileKind : SinglePlayerSettings.playerTileKind;
        //수정수정수정

        return new MatchStartData(firstID, secondID, blockXPos, blockYPos, firstTileKind, secondTileKind);
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        base.OnDisconnected(cause);

        if (_disconnectingToOffline)
        {
            _disconnectingToOffline = false;
            StartSinglePlayerMatchFunc();
        }
    }
}
