public class TileResolver
{
    public static bool Conflicts(TileKind a, TileKind b) => a.tileColor == b.tileColor || a.tileShape == b.tileShape;

    public static void TileResolveFunc(TileKind fstHome, TileKind fstAway, TileKind sndHome, TileKind sndAway,
        out TileKind fstResult, out TileKind sndResult)
    {
        var tries = new (TileKind fst, TileKind snd)[]
            {
                (fstHome, sndHome), (fstHome, sndAway), (fstAway, sndHome), (fstAway, sndAway)
            };

        foreach (var (fst, snd) in tries)
        {
            if(!Conflicts (fst, snd)) { fstResult = fst; sndResult = snd; return; }
        }

        fstResult = fstHome;
        sndResult = sndHome.tileShape == fstHome.tileShape ? sndHome : sndAway;
    }
}
