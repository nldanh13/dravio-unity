namespace Dravio.Online
{
    // Presentation limits only, not server simulation rates.
    public static class OnlinePerformancePolicy
    {
        public static int TargetFps(bool admitted,bool foreground,bool mobile,int preferred)
            =>!foreground?15:!admitted||mobile?30:preferred==60?60:30;
    }
}
