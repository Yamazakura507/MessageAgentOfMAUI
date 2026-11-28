using Android.App;
using Android.Content;
using MessageAgent.Services.Interfaces;
using MessageAgent.Core.Models;
using MessageAgent.Platforms.Android.Models;
using MessageAgent.Services.Models;
using MessageAgent.Services.Factory;

namespace MessageAgent.Services;

internal sealed class AndroidMessageNotificationService : IMessageNotificationService
{
    private const string ChannelId = "message-agent";
    private const string ChannelName = "MessageAgent";
    private static int nextNotificationId;

    public async Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsAndroidVersionAtLeast(33)) return true;

        PermissionStatus status = await Permissions.RequestAsync<PostNotificationsPermission>();

        return status == PermissionStatus.Granted;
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

        return content is null ? Task.FromResult(false) : ShowAsync(content.Title, content.Description, launchTarget, cancellationToken);
    }

    public async Task<bool> ShowAsync(string title, string? description = null, string? launchTarget = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        cancellationToken.ThrowIfCancellationRequested();

        if (OperatingSystem.IsAndroidVersionAtLeast(33)
            && await Permissions.CheckStatusAsync<PostNotificationsPermission>() != PermissionStatus.Granted) return false;

        Context context = Android.App.Application.Context;
        NotificationManager manager = (NotificationManager?)context.GetSystemService(Context.NotificationService)
            ?? throw new InvalidOperationException("Android NotificationManager is unavailable.");

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            manager.CreateNotificationChannel(new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default)
            {
                Description = "Уведомления о новых сообщениях MessageAgent"
            });
        }

        int id = Interlocked.Increment(ref nextNotificationId);
        Notification.Builder builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(context, ChannelId)
            : new Notification.Builder(context);

        builder
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
            .SetContentTitle(title)
            .SetContentText(description ?? string.Empty)
            .SetAutoCancel(true);

        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) builder.SetPriority((int)NotificationPriority.Default);
        if (!string.IsNullOrWhiteSpace(description)) builder.SetStyle(new Notification.BigTextStyle().BigText(description));
        if (!string.IsNullOrWhiteSpace(launchTarget))
        {
            Intent? launchIntent = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName ?? string.Empty);

            if (launchIntent is not null)
            {
                launchIntent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
                launchIntent.PutExtra(MessageNotificationActivation.IntentExtraKey, launchTarget);

                PendingIntentFlags flags = PendingIntentFlags.UpdateCurrent;

                if (OperatingSystem.IsAndroidVersionAtLeast(23)) flags |= PendingIntentFlags.Immutable;

                PendingIntent? pendingIntent = PendingIntent.GetActivity(context, id, launchIntent, flags);

                if (pendingIntent is not null) builder.SetContentIntent(pendingIntent);
            }
        }

        manager.Notify(id, builder.Build());

        return true;
    }
}