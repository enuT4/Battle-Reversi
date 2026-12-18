using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BoardTileType
{
    NormalTile,
    BlockTile,
    BoardTileTypeCount
}

public class BoardTile : MonoBehaviour
{
    public BoardTileType BoardTileType { get; private set; }    

    public void SetBoardTileTypeFunc(BoardTileType type)
    {
        BoardTileType = type;
    }
}
