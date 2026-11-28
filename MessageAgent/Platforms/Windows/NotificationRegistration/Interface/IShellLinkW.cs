using MessageAgent.Platforms.Windows.NotificationRegistration.Models;
using System.Runtime.InteropServices;
using System.Text;

namespace MessageAgent.Platforms.Windows.NotificationRegistration.Interface
{
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellLinkW
    {
        uint GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int maximumLength, ref Win32FindData findData, uint flags);
        uint GetIDList(out IntPtr itemIdList);
        uint SetIDList(IntPtr itemIdList);
        uint GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int maximumLength);
        uint SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        uint GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int maximumLength);
        uint SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
        uint GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int maximumLength);
        uint SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
        uint GetHotkey(out ushort hotkey);
        uint SetHotkey(ushort hotkey);
        uint GetShowCmd(out int showCommand);
        uint SetShowCmd(int showCommand);
        uint GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder iconPath, int maximumLength, out int iconIndex);
        uint SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int iconIndex);
        uint SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        uint Resolve(IntPtr windowHandle, uint flags);
        uint SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
