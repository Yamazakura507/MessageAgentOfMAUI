using MessageAgent.Platforms.Windows.NotificationRegistration.Models;
using System.Runtime.InteropServices;

namespace MessageAgent.Platforms.Windows.NotificationRegistration.Interface
{
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        uint GetCount(out uint count);
        uint GetAt(uint index, out PropertyKey key);
        uint GetValue(ref PropertyKey key, [Out] PropVariant value);
        uint SetValue(ref PropertyKey key, [In] PropVariant value);
        uint Commit();
    }
}
