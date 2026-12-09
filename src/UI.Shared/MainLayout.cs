namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>Automation identifiers for the application shell chrome.</summary>
public static class MainLayout
{
    /// <summary>Viewport breakpoint matching the narrow navigation rail.</summary>
    public const string NavRailBreakpointMediaQuery = "(max-width: 768px)";

    /// <summary>Element automation IDs rendered by the shell layout.</summary>
    public enum Elements
    {
        NavRailToggle,
        CopyrightFooter,
        FooterNote,
        SoftwareVersion,
        DarkModeToggle,
        GitSha,
        EnvironmentName,
        BrandSubtitle,
        HelpLink,
        NotificationsButton,
        NotificationsBadge,
        BackToTop,
        FooterHelpLink
    }
}
