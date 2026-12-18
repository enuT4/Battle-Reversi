using System;

[Serializable]
public struct TileKind : IEquatable<TileKind>
{
    public TileColor tileColor;
    public TileShape tileShape;

    public enum TileType
    {
        FirstPlayerTile,
        SecondPlayerTile,
        TileTypeCount
    }
    //public TileType Type => TileType.TileTypeCount;

    public TileKind(TileColor color, TileShape shape)
    {
        tileColor = color;
        tileShape = shape;
    }
    

    public static readonly TileKind noneKind = new TileKind(TileColor.TileColorCount, TileShape.TileShapeCount);

    public bool Equals(TileKind other) => tileColor == other.tileColor && tileShape == other.tileShape;
    public override bool Equals(object obj) => obj is TileKind other && Equals(other);
    public override int GetHashCode() => ((int)tileColor * 397) ^ (int)tileShape;

    public static bool operator ==(TileKind a, TileKind b) => a.Equals(b);
    public static bool operator !=(TileKind a, TileKind b) => !a.Equals(b);

    public override string ToString() => $"{tileColor} / {tileShape}";

}