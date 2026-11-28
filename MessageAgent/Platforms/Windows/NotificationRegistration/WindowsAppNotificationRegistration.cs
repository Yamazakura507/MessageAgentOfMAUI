using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using MessageAgent.Platforms.Windows.NotificationRegistration.Interface;
using MessageAgent.Platforms.Windows.NotificationRegistration.Models;
using Microsoft.Win32;

namespace MessageAgent.Platforms.Windows.NotificationRegistration;

internal static class WindowsAppNotificationRegistration
{
    private const int AppModelErrorNoPackage = 15700;
    private static readonly Guid AppUserModelPropertySet = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    private static readonly PropertyKey AppUserModelIdKey = new(AppUserModelPropertySet, 5);
    private static readonly PropertyKey ToastActivatorClsidKey = new(AppUserModelPropertySet, 26);

    public static string SetStableAppUserModelId()
    {
        string appId = GetAppUserModelId();

        if (!IsPackagedApplication()) Marshal.ThrowExceptionForHR(SetCurrentProcessExplicitAppUserModelID(appId));

        return appId;
    }

    public static void EnsureStartMenuShortcut(this string appUserModelId)
    {
        if (IsPackagedApplication()) return;

        string? executablePath = Environment.ProcessPath;

        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            throw new InvalidOperationException("Не удалось определить путь исполняемого файла Windows-приложения.");

        string programsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Programs);

        if (string.IsNullOrWhiteSpace(programsDirectory))
            throw new InvalidOperationException("Не удалось определить папку меню «Пуск» текущего пользователя.");

        Directory.CreateDirectory(programsDirectory);

        string appName = AppInfo.Current.Name.SanitizeFileName();

        if (string.IsNullOrWhiteSpace(appName)) appName = Path.GetFileNameWithoutExtension(executablePath);

        string shortcutPath = Path.Combine(programsDirectory, $"{appName}.lnk");

        Guid? activatorClsid = appUserModelId.FindNotificationActivator(executablePath);

        if (activatorClsid is null) 
            throw new InvalidOperationException("Windows App SDK зарегистрировал COM activator, но его CLSID не найден.");

        shortcutPath.CreateOrUpdateShortcut(executablePath, appUserModelId, activatorClsid.Value);
    }

    private static string GetAppUserModelId()
    {
        string executableName = Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "App";
        string appId = $"MessageAgent.{executableName}";

        return appId.Length > 128 ? appId[..128] : appId;
    }

    private static bool IsPackagedApplication()
    {
        uint length = 0;

        return GetCurrentPackageFullName(ref length, IntPtr.Zero) != AppModelErrorNoPackage;
    }

    private static Guid? FindNotificationActivator(this string appUserModelId, string executablePath)
    {
        using RegistryKey? appIds = Registry.CurrentUser.OpenSubKey(@"Software\Classes\AppUserModelId");

        if (appIds is null) return null;

        using RegistryKey? explicitId = appIds.OpenSubKey(appUserModelId);

        if (explicitId.TryReadActivator(out Guid explicitActivator)) return explicitActivator;

        foreach (string appIdKeyName in appIds.GetSubKeyNames())
        {
            using RegistryKey? appIdKey = appIds.OpenSubKey(appIdKeyName);

            if (!appIdKey.TryReadActivator(out Guid candidate)) continue;

            using RegistryKey? localServer = Registry.CurrentUser.OpenSubKey($@"Software\Classes\CLSID\{candidate:B}\LocalServer32");

            string? commandLine = localServer?.GetValue(null) as string;

            if (commandLine?.Contains(executablePath, StringComparison.OrdinalIgnoreCase) == true
                && commandLine.Contains("AppNotificationActivated", StringComparison.OrdinalIgnoreCase)) return candidate;
        }

        return null;
    }

    private static bool TryReadActivator(this RegistryKey? key, out Guid activator)
    {
        activator = Guid.Empty;
        string? value = key?.GetValue("CustomActivator") as string;

        return Guid.TryParse(value, out activator);
    }

    private static void CreateOrUpdateShortcut(this string shortcutPath, string executablePath, string appUserModelId, Guid activatorClsid)
    {
        IShellLinkW shellLink = (IShellLinkW)new CShellLink();

        try
        {
            shellLink.SetPath(executablePath).CheckHResult();
            shellLink.SetWorkingDirectory(Path.GetDirectoryName(executablePath)!).CheckHResult();
            shellLink.SetDescription(AppInfo.Current.Name).CheckHResult();

            IPropertyStore propertyStore = (IPropertyStore)shellLink;
            PropertyKey appUserModelIdKey = AppUserModelIdKey;

            using (PropVariant appIdValue = new(appUserModelId)) propertyStore.SetValue(ref appUserModelIdKey, appIdValue).CheckHResult();

            PropertyKey activatorKey = ToastActivatorClsidKey;

            using (PropVariant activatorValue = new(activatorClsid)) propertyStore.SetValue(ref activatorKey, activatorValue).CheckHResult();

            propertyStore.Commit().CheckHResult();

            IPersistFile persistFile = (IPersistFile)shellLink;

            persistFile.Save(shortcutPath, true);
        }
        finally
        {
            if (Marshal.IsComObject(shellLink)) Marshal.FinalReleaseComObject(shellLink);
        }
    }

    private static void CheckHResult(this uint result) => Marshal.ThrowExceptionForHR(unchecked((int)result));

    private static string SanitizeFileName(this string value)
    {
        foreach (char invalidCharacter in Path.GetInvalidFileNameChars()) value = value.Replace(invalidCharacter, '_');

        return value.Trim();
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName); 
}