/// <summary>
/// Choices that must survive loading a new scene (picked in the main menu),
/// plus the keys we use to save progress with PlayerPrefs.
/// A static class lives for the whole game, unlike objects inside a scene.
/// </summary>
public static class GameSession
{
    public static bool EndlessMode;

    public const string BestTimeKey = "BestTime";
    public const string BestScoreKey = "BestScore";
    public const string EndlessUnlockedKey = "EndlessUnlocked";
}
