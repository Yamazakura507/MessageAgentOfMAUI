namespace MessageAgent.Platforms.Android.Models
{
    internal sealed class PostNotificationsPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(33) ? [("android.permission.POST_NOTIFICATIONS", true)] : [];
    }
}
