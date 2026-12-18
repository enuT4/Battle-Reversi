using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TileColor
{
    Black,
    Blue,
    Green,
    Grey,
    Orange,
    Pink,
    Red,
    Yellow,
    TileColorCount
}


public enum TileShape
{
    Diamond,
    Pentagon,
    Octagon,
    Stella,
    Star,
    Jewel,
    Circle,
    Heart,
    TileShapeCount
}

[Serializable]
public class TileSpriteSet
{
    public TileColor color;
    public Sprite[] shapes = new Sprite[8];
}

public class TileSpriteManager : MonoBehaviour
{
    private Dictionary<(TileColor, TileShape), Sprite> spriteCache = new();
    private const string tileColor1Key = "TileSpriteManager.TileColor1";
    private const string tileColor2Key = "TileSpriteManager.TileColor2";
    private const string tileShape1Key = "TileSpriteManager.TileShape1";
    private const string tileShape2Key = "TileSpriteManager.TileShape2";
    

    public TileKind[] tileKinds = new TileKind[2];
    public TileKind GetTileFunc(int idx) => tileKinds[idx];
    public void SetTileFunc(int idx, TileKind kind) => tileKinds[idx] = kind;
    public Sprite GetTilesSprite(TileKind kind) => GetTilesSprite(kind.tileColor, kind.tileShape);


    public static TileSpriteManager Instance { get; private set; }

    private const string cpuTileColorKey = "TileSpriteManager.CPUTileColor";
    private const string cpuTileShapeKey = "TileSpriteManager.CPUTileShape";
    public TileKind cpuTileKind;
    public TileKind GetCPUTileFunc() => cpuTileKind;
    public void SetCPUTileFunc(TileKind kind) => cpuTileKind = kind;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadTileSettingFunc();
        LoadCPUTileSettingFunc();
    }


    public Sprite GetTilesSprite(TileColor color, TileShape shape)
    {
        var key = (color, shape);

        if (spriteCache.TryGetValue(key, out Sprite sprite))
            return sprite;

        string path = $"Pieces/tile{color}_{(int)shape}";
        sprite = Resources.Load<Sprite>(path);

        if (!sprite)
        {
            Debug.LogError($"Sprite를 찾을 수 없습니다: {path}");
            return null;
        }

        spriteCache.Add(key, sprite);
        return sprite;
    }

    public void SaveTileSettingFunc()
    {
        PlayerPrefs.SetInt(tileColor1Key, (int)tileKinds[0].tileColor);
        PlayerPrefs.SetInt(tileColor2Key, (int)tileKinds[1].tileColor);
        PlayerPrefs.SetInt(tileShape1Key, (int)tileKinds[0].tileShape);
        PlayerPrefs.SetInt(tileShape2Key, (int)tileKinds[1].tileShape);
        

        PlayerPrefs.Save();
    }

    public void SaveCPUTileSettingFunc()
    {
        PlayerPrefs.SetInt(cpuTileColorKey, (int)cpuTileKind.tileColor);
        PlayerPrefs.SetInt(cpuTileShapeKey, (int)cpuTileKind.tileShape);

        PlayerPrefs.Save();
    }

    public void LoadTileSettingFunc()
    {
        tileKinds[0].tileColor = (TileColor)PlayerPrefs.GetInt(tileColor1Key, (int)TileColor.Black);
        tileKinds[1].tileColor = (TileColor)PlayerPrefs.GetInt(tileColor2Key, (int)TileColor.Blue);
        tileKinds[0].tileShape = (TileShape)PlayerPrefs.GetInt(tileShape1Key, (int)TileShape.Diamond);
        tileKinds[1].tileShape = (TileShape)PlayerPrefs.GetInt(tileShape2Key, (int)TileShape.Pentagon);
    }

    public void LoadCPUTileSettingFunc()
    {
        int cpuTileColorInt = tileKinds[0].tileColor == TileColor.Black ? (int)TileColor.Blue : (int)TileColor.Black;
        int cpuTileShapeInt = tileKinds[0].tileShape == TileShape.Diamond ? (int)TileShape.Pentagon : (int)TileShape.Diamond;
        cpuTileKind.tileColor = (TileColor)PlayerPrefs.GetInt(cpuTileColorKey, cpuTileColorInt);
        cpuTileKind.tileShape = (TileShape)PlayerPrefs.GetInt(cpuTileShapeKey, cpuTileShapeInt);
    }
}
