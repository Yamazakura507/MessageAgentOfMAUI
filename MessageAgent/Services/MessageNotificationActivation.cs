using MessageAgent.Services.Events;

namespace MessageAgent.Services;

/// <summary>
/// Delivers a notification launch target to the host application.
/// The host decides how that target maps to its own navigation or activation behavior.
/// </summary>
public static class MessageNotificationActivation
{
    /// <summary>
    /// Intent extra used by Android to pass a launch target.
    /// </summary>
    public const string IntentExtraKey = "MessageAgent.NotificationLaunchTarget";

    private static readonly object SyncRoot = new();
    private static string? pendingTarget;

    /// <summary>
    /// Raised after a notification with a configured launch target is activated.
    /// </summary>
    public static event EventHandler<MessageNotificationActivatedEventArgs>? Activated;

    /// <summary>
    /// Returns and clears a launch target received before the host subscribed.
    /// </summary>
    public static string? ConsumePendingTarget()
    {
        lock (SyncRoot)
        {
            string? target = pendingTarget;
            pendingTarget = null;

            return target;
        }
    }

    /// <summary>
    /// Dispatches a target received from the operating system.
    /// </summary>
    public static void Dispatch(string? target)
    {
        if (string.IsNullOrWhiteSpace(target)) return;

        EventHandler<MessageNotificationActivatedEventArgs>? handler;

        lock (SyncRoot)
        {
            handler = Activated;

            if (handler is null)
            {
                pendingTarget = target;

                return;
            }
        }

        handler.Invoke(null, new MessageNotificationActivatedEventArgs(target));
    }
}