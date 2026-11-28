using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using MessageAgent.Services.Interfaces;
using System.Diagnostics;
using MessageAgent.Core.Models;
using MessageAgent.Services.Models;
using MessageAgent.Services.Factory;

namespace MessageAgent.Services;

internal sealed class WindowsMessageNotificationService : IMessageNotificationService
{
    private static readonly object RegistrationLock = new();
    private static bool isRegistered;

    public WindowsMessageNotificationService()
    {
        try
        {
            EnsureRegistered();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"MessageAgent Windows notification registration failed: {exception}");
        }
    }

    public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<bool> ShowAsync(Message message, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        MessageNotificationContent content = message.From();

        return ShowAsync(content.Title, content.Description, launchTarget, cancellationToken);
    }

    public Task<bool> ShowAsync(IEnumerable<Message> messages, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        MessageNotificationContent? content = MessageNotificationContentFactory.From(messages);

        return content is null ? Task.FromResult(false) : ShowAsync(content.Title, content.Description, launchTarget, cancellationToken);
    }

    public Task<bool> ShowAsync(string title, string? description = null, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        cancellationToken.ThrowIfCancellationRequested();

        EnsureRegistered();

        AppNotificationBuilder builder = new AppNotificationBuilder().AddText(title);

        if (!string.IsNullOrWhiteSpace(description)) builder.AddText(description);
        if (!string.IsNullOrWhiteSpace(launchTarget)) builder.AddArgument("target", launchTarget);

        AppNotificationManager.Default.Show(builder.BuildNotification());

        return Task.FromResult(true);
    }

    private static void EnsureRegistered()
    {
        lock (RegistrationLock)
        {
            if (isRegistered) return;

            AppNotificationManager manager = AppNotificationManager.Default;

            manager.NotificationInvoked += (_, args) =>
            {
                string? target = args.Argument
                    .Split('&', StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => part.Split('=', 2))
                    .Where(parts => parts.Length == 2 && parts[0] == "target")
                    .Select(parts => Uri.UnescapeDataString(parts[1]))
                    .FirstOrDefault();

                MessageNotificationActivation.Dispatch(target);
            };

            manager.Register();

            isRegistered = true;
        }
    }
}