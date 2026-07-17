namespace PipeFlow.UI
{
    /// <summary>
    /// The studio/game logo shown on app open. Timing (fade in, hold, hand off to
    /// the main menu) is driven by GameFlow so the splash can gate on real init
    /// work (save load, catalog warm-up). No behaviour of its own yet.
    /// </summary>
    public class SplashScreen : UIScreen
    {
    }
}
