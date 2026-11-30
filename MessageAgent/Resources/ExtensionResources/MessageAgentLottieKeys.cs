using CollectionLib.Resources.ExtensionResources;

namespace MessageAgent.Resources.ExtensionResources;

/// <summary>
/// Resource keys for the built-in MessageAgent Lottie animations. Applications can
/// override an animation by defining the corresponding key in application resources.
/// </summary>
public static class MessageAgentLottieKeys
{
    /// <summary>
    /// Shared CollectionLib resource key for the image-carousel navigation arrow.
    /// </summary>
    public const string Arrow = CollectionListLottieKeys.Arrow;

    /// <summary>
    /// Legacy key accepted for existing application-level overrides.
    /// </summary>
    public const string LegacyArrow = "MessageAgent.Lotties.Arrow";

    /// <summary>
    /// Legacy key for the shared close animation. MessageListView checks this key
    /// after the current CollectionLib key for existing application resource overrides.
    /// </summary>
    public const string Close = "MessageAgent.Lotties.Close";

    /// <summary>
    /// Resource key for the status overflow animation.
    /// </summary>
    public const string More = "MessageAgent.Lotties.More";

    /// <summary>
    /// Resource key for the status-grid collapse animation.
    /// </summary>
    public const string Minimize = "MessageAgent.Lotties.Minimize";
}
