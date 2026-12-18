using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileStone : MemoryPoolObject
{
    TileKind currentTileKind;
    public TileKind FlipTileKind { get; private set; }
    [SerializeField] SpriteRenderer thisSprite;
    TileSpriteManager spriteMgr => TileSpriteManager.Instance;
    float tileFlipSpeed = 500.0f;
    private const int startPosInt = -5;

    TileKind[] ingameTileKinds = new TileKind[2];


    public IEnumerator FlipCoroutine(ReversiMapGenerator mapGenerator)
    {
        TileKind toTileKind = currentTileKind == ingameTileKinds[0] ? ingameTileKinds[1] : ingameTileKinds[0];
        float angle = 0f;
        bool swapped = false;
        while (angle < 180.0f)
        {
            angle = Mathf.Min(angle + tileFlipSpeed * Time.deltaTime, 180.0f);

            if (!swapped && angle >= 90.0f)
            {
                thisSprite.sprite = spriteMgr.GetTilesSprite(toTileKind.tileColor, toTileKind.tileShape);
                swapped = true;
                currentTileKind = toTileKind;
            }

            transform.localRotation = Quaternion.Euler(0.0f, 90.0f - Mathf.Abs(90.0f - angle), 0.0f);
            yield return null;
        }
        mapGenerator._isFlipping = false;
        transform.localRotation = Quaternion.identity;
    }

    public void SetBoardPosition(Vector2Int boardCoord, float cellSize)
    {
        transform.localPosition = new Vector2((startPosInt + boardCoord.x) * cellSize, (startPosInt + boardCoord.y) * cellSize);
    }

    public void SetIngameTileKinds(TileKind tileKind1, TileKind tileKind2, TileKind currentKind)
    {
        ingameTileKinds[0] = tileKind1;
        ingameTileKinds[1] = tileKind2;
        currentTileKind = currentKind;
    }

    public void SetTileKindSprite(TileKind tile)
    {
        thisSprite.sprite = TileSpriteManager.Instance.GetTilesSprite(tile.tileColor, tile.tileShape);
    }
}
