namespace MessageAgent.Core.Enums.Loading;

/// <summary>
/// Defines how the loading animation is fitted into the available animation host.
/// </summary>
public enum LoadingAnimationFitMode
{
    /// <summary>
    /// Preserves the composition aspect ratio and centers the animation inside the host.
    /// </summary>
    Centered,

    /// <summary>
    /// Fills the entire available host area, allowing the composition to stretch.
    /// </summary>
    StretchToFill
}
