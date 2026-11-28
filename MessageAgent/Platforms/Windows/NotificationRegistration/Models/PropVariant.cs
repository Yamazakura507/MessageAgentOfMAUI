using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MessageAgent.Platforms.Windows.NotificationRegistration.Models
{
    /// <summary>
    /// PROPVARIANT uses an explicit union; the value pointer begins at byte offset 8 on x64.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    internal sealed class PropVariant : IDisposable
    {
        [FieldOffset(0)]
        private ushort valueType;

        [FieldOffset(8)]
        private IntPtr value;

        public PropVariant(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            valueType = 31; // VT_LPWSTR
            value = Marshal.StringToCoTaskMemUni(text);
        }

        public PropVariant(Guid guid)
        {
            if (guid == Guid.Empty) throw new ArgumentException("The activator CLSID must not be empty.", nameof(guid));

            valueType = 72; // VT_CLSID
            value = Marshal.AllocCoTaskMem(Marshal.SizeOf<Guid>());

            Marshal.StructureToPtr(guid, value, false);
        }

        public void Dispose()
        {
            PropVariantClear(this);
            GC.SuppressFinalize(this);
        }

        ~PropVariant() => PropVariantClear(this);

        [DllImport("ole32.dll", PreserveSig = false)]
        private static extern void PropVariantClear([In, Out] PropVariant value);
    }
}
