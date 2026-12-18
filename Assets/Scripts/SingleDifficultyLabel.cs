public class SingleDifficultyLabel
{
    public static string Get(SingleDifficulty difficulty)
    {
        return difficulty switch
        {
            SingleDifficulty.Easy => "쉬움",
            SingleDifficulty.Normal => "보통",
            SingleDifficulty.Hard => "어려움",
            _ => ""
        };
    }
}
