using MessageAgent.Core.Models;

namespace MessageAgent.Services.Interfaces;

/// <summary>
/// Sends native notifications on supported MAUI platforms.
/// </summary>
public interface IMessageNotificationService
{
    /// <summary>
    /// Requests notification permission where the platform requires it.
    /// </summary>
    Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a notification describing one message.
    /// </summary>
    Task<bool> ShowAsync(Message message, string? launchTarget = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends one aggregated notification describing a collection of messages.
    /// </summary>
    Task<bool> ShowAsync(IEnumerable<Message> messages, string? launchTarget = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a notification with arbitrary title and body text.
    /// </summary>
    Task<bool> ShowAsync(string title, string? description = null, string? launchTarget = null, CancellationToken cancellationToken = default);
}