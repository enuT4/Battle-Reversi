using System;
using ExitGames.Client.Photon;

[Serializable]
public class MatchStartData
{
    public const string FirstPlayerIDKey = "FirstID";
    public const string SecondPlayerIDKey = "SecondID";
    public const string BlockStoneXKey = "BlockX";
    public const string BlockStoneYKey = "BlockY";
    public const string FirstPlayerTileKey = "FirstTile";
    public const string SecondPlayerTileKey = "SecondTile";

    public int firstPlayerID;
    public int secondPlayerID;
    public TileKind firstPlayerTile;
    public TileKind secondPlayerTile;
    //public List<Vector2Int> blockStonePositions;
    public int[] blockStoneXPositions;
    public int[] blockStoneYPositions;

    public MatchStartData(int firstPlayerID, int secondPlayerID,
        int[] blockStoneXPos, int[] blockStoneYPos,
        TileKind firstPlayerTile, TileKind secondPlayerTile)
    {
        this.firstPlayerID = firstPlayerID;
        this.secondPlayerID = secondPlayerID;
        this.blockStoneXPositions = blockStoneXPos;
        this.blockStoneYPositions = blockStoneYPos;
        this.firstPlayerTile = firstPlayerTile;
        this.secondPlayerTile = secondPlayerTile;
    }

    public Hashtable ToRoomProperties()
    {
        int[] fstTile =
        {
            (int)firstPlayerTile.tileColor,
            (int)firstPlayerTile.tileShape
        };

        int[] sndTile =
        {
            (int)secondPlayerTile.tileColor,
            (int)secondPlayerTile.tileShape
        };

        return new Hashtable()
        {
            {FirstPlayerIDKey, firstPlayerID },
            {SecondPlayerIDKey, secondPlayerID },
            {BlockStoneXKey, blockStoneXPositions },
            {BlockStoneYKey, blockStoneYPositions },
            {FirstPlayerTileKey, fstTile },
            {SecondPlayerTileKey, sndTile }
        };
    }


    public static MatchStartData FromRoomProperties(Hashtable properties)
    {
        if (!(properties[FirstPlayerIDKey] is int firstPlayerID)
            || !(properties[SecondPlayerIDKey] is int secondPlayerID)
            || !(properties[BlockStoneXKey] is int[] xPos)
            || !(properties[BlockStoneYKey] is int[] yPos)
            || !(properties[FirstPlayerTileKey] is int[] fstTileInt)
            || !(properties[SecondPlayerTileKey] is int[] sndTileInt))
        {
            return null;
        }

        if (fstTileInt.Length != 2 || sndTileInt.Length != 2
            || xPos.Length != BlockTilePlacer.blockTileCount
            || yPos.Length != BlockTilePlacer.blockTileCount)
        {
            return null;
        }

        TileKind fstTile = new TileKind((TileColor)fstTileInt[0], (TileShape)fstTileInt[1]);
        TileKind sndTile = new TileKind((TileColor)sndTileInt[0], (TileShape)sndTileInt[1]);

        return new MatchStartData(firstPlayerID, secondPlayerID, xPos, yPos, fstTile, sndTile);

    }
}
