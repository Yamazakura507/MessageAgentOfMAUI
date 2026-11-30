using LottieAgent.Controls;

namespace MessageAgent.Services.Interactions;

/// <summary>
/// Compatibility wrapper over the shared CollectionLib Lottie interaction.
/// </summary>
internal sealed class LottiePlaybackInteraction : CollectionLib.Interactions.LottiePlaybackInteraction
{
    public LottiePlaybackInteraction(
        LottieView animation,
        VisualElement? interactionTarget = null,
        double restingProgress = 0d,
        bool activateOnHover = true,
        bool resetToRestingOnDeactivate = false)
        : base(animation, interactionTarget, restingProgress, activateOnHover, resetToRestingOnDeactivate)
    {
    }
}