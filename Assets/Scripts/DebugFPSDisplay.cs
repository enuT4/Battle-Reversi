using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using UnityEngine;
using ExitGames.Client.Photon;

public class DebugFpsDisplay : MonoBehaviour
{
    private float _deltaTime;
    #region 임시

#if UNITY_EDITOR

    private void Awake()
    {

        if (!PhotonNetwork.InRoom)
        {
            PhotonNetwork.NickName = "플레이어#9999";
            PhotonNetwork.OfflineMode = true;

            RoomOptions options = new RoomOptions
            {
                MaxPlayers = 1,
                CustomRoomProperties = new Hashtable { { RoomMatchType.PropertyKey, RoomMatchType.Single } },
            };

            Debug.Log("[SinglePlayerManager] 싱글 플레이 방 생성 (OfflineMode)");
            PhotonNetwork.CreateRoom("SinglePlayerRoom", options);
            MatchStartData matchData = BuildMatchStartData();
            PhotonNetwork.CurrentRoom.SetCustomProperties(matchData.ToRoomProperties());
        }

    }

    public static MatchStartData BuildMatchStartData()
    {
        List<Vector2Int> blockstonePositions = new List<Vector2Int>();
        blockstonePositions.Add(new Vector2Int(1, 1));
        blockstonePositions.Add(new Vector2Int(3, 6));
        blockstonePositions.Add(new Vector2Int(0, 4));
        blockstonePositions.Add(new Vector2Int(2, 5));
        blockstonePositions.Add(new Vector2Int(4, 2));
        BlockTilePlacer.SplitPosFunc(blockstonePositions, out int[] xPos, out int[] yPos);
        int myActor = PhotonNetwork.LocalPlayer.ActorNumber;
        int tempActorID = 2;
        TileKind tileKind1 = new TileKind(TileColor.Green, TileShape.Diamond);
        TileKind tilekind2 = new TileKind(TileColor.Red, TileShape.Stella);

        int firstID = myActor;
        int secondID = tempActorID;
        return new MatchStartData(firstID, secondID, xPos, yPos, tileKind1, tilekind2);
    }
#endif

    #endregion

    private void Update()
    {
        _deltaTime += (Time.unscaledDeltaTime - _deltaTime) * 0.1f;
    }

    private void OnGUI()
    {
        float fps = 1f / _deltaTime;
        GUI.Label(new Rect(10, 10, 200, 30), $"FPS: {fps:0.}");
    }
}