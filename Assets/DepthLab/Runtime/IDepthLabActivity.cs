namespace DepthLab
{
    /// <summary>
    /// A free-roam activity that runs outside the four scored chapters, such as the absurd annex.
    /// <see cref="DepthLabApp"/> keeps ownership of pause, retry and leaving: it calls back into the activity
    /// so the existing pause page, settings page and main-menu flow work unchanged.
    /// </summary>
    public interface IDepthLabActivity
    {
        void SetActivityPaused(bool paused);
        void RestartActivity();
        /// <summary>Called once when the app leaves the activity (menu, chapter, tutorial or another activity).</summary>
        void EndActivity();
    }
}
