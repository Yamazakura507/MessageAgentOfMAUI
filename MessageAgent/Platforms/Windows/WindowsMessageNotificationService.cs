using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using MessageAgent.Services.Interfaces;
using System.Diagnostics;
using MessageAgent.Core.Models;
using MessageAgent.Services.Models;
using MessageAgent.Services.Factory;
using MessageAgent.Platforms.Windows.NotificationRegistration;

namespace MessageAgent.Services;

internal sealed class WindowsMessageNotificationService : IMessageNotificationService
{
    private static readonly object RegistrationLock = new();
    private static bool isRegistered;
    private static bool isShortcutInstalled;
    private static string? appUserModelId;

    public WindowsMessageNotificationService()
    {
        try
        {
            EnsureRegistered();
        }
        catch (Exception exception)
        {
            WriteDiagnostic($"Initial notification registration failed: {exception}");
        }
    }

    public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureRegistered();

        return Task.FromResult(IsNotificationSettingEnabled());
    }

    public Task<bool> ShowAsync(Message message, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        MessageNotificationContent content = message.From();

        return ShowAsync(content.Title, content.Description, launchTarget, cancellationToken);
    }

    public Task<bool> ShowAsync(IEnumerable<Message> messages, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        MessageNotificationContent? content = MessageNotificationContentFactory.From(messages);
        return content is null
            ? Task.FromResult(false)
            : ShowAsync(content.Title, content.Description, launchTarget, cancellationToken);
    }

    public Task<bool> ShowAsync(string title, string? description = null, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        cancellationToken.ThrowIfCancellationRequested();

        EnsureRegistered();

        AppNotificationManager manager = AppNotificationManager.Default;

        if (!IsNotificationSettingEnabled())
        {
            WriteDiagnostic($"Notification was not sent because Windows setting is '{manager.Setting}'.");

            return Task.FromResult(false);
        }

        AppNotificationBuilder builder = new AppNotificationBuilder().AddText(title);

        if (!string.IsNullOrWhiteSpace(description)) builder.AddText(description);
        if (!string.IsNullOrWhiteSpace(launchTarget)) builder.AddArgument("target", launchTarget);

        AppNotification notification = builder.BuildNotification();
        manager.Show(notification);

        WriteDiagnostic(
            $"Show accepted. Setting='{manager.Setting}', AppUserModelId='{appUserModelId}', " +
            $"LaunchTargetConfigured={!string.IsNullOrWhiteSpace(launchTarget)}, Title='{title}'.");

        return Task.FromResult(true);
    }

    private static bool IsNotificationSettingEnabled()
    {
        string setting = AppNotificationManager.Default.Setting.ToString();

        WriteDiagnostic($"Current Windows notification setting: {setting}.");

        return string.Equals(setting, "Enabled", StringComparison.OrdinalIgnoreCase);
    }

    private static void EnsureRegistered()
    {
        lock (RegistrationLock)
        {
            if (!isRegistered)
            {
                appUserModelId = WindowsAppNotificationRegistration.SetStableAppUserModelId();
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

                WriteDiagnostic($"AppNotificationManager.Register succeeded. AppUserModelId='{appUserModelId}'.");
            }

            if (!isShortcutInstalled && !string.IsNullOrWhiteSpace(appUserModelId))
            {
                WindowsAppNotificationRegistration.EnsureStartMenuShortcut(appUserModelId);

                isShortcutInstalled = true;

                WriteDiagnostic("Start Menu notification shortcut created or updated.");
            }
        }
    }

    private static void WriteDiagnostic(string message)
    {
        try
        {
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MessageAgent");

            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "WindowsNotifications.log");

            File.AppendAllText(path, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");

            Debug.WriteLine($"MessageAgent: {message}");
        }
        catch
        {
            // Diagnostics must not interfere with notification delivery.
        }
    }
}