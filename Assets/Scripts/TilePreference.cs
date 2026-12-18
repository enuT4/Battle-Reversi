
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public static class TilePreference
{
    public const string HomeKey = "tileHome";
    public const string AwayKey = "tileAway";
    

    public static void SyncLocaltoRoom()
    {
        if (PhotonNetwork.LocalPlayer == null) return;
        TileSpriteManager tileMgr = TileSpriteManager.Instance;
        SetPlayerPreference(PhotonNetwork.LocalPlayer, tileMgr.GetTileFunc(0), tileMgr.GetTileFunc(1));
    }

    private static void SetPlayerPreference(Player p, TileKind homeTile, TileKind awayTile)
    {
        p.SetCustomProperties(new Hashtable
        {
            {HomeKey, new int[] {(int)homeTile.tileColor, (int)homeTile.tileShape} },
            {AwayKey, new int[] {(int)awayTile.tileColor, (int)awayTile.tileShape} }
        });
    }

    public static void GetOrDefault(Player p, out TileKind home, out TileKind away)
    {
        home = Read(p, HomeKey, new TileKind((TileColor)0, (TileShape)0));
        away = Read(p, AwayKey, new TileKind((TileColor)1, (TileShape)1));
    }

    private static TileKind Read(Player p, string key, TileKind fallback)
    {
        if (p == null) return fallback;
        if (p.CustomProperties.TryGetValue(key, out object v) && v is int[] arr && arr.Length == 2)
            return new TileKind((TileColor)arr[0], (TileShape)arr[1]);
        return fallback;
    }
}
