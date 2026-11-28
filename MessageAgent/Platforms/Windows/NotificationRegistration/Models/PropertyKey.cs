using System.Runtime.InteropServices;

namespace MessageAgent.Platforms.Windows.NotificationRegistration.Models
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct PropertyKey(Guid formatId, int propertyId)
    {
        private Guid FormatId = formatId;
        private int PropertyId = propertyId;
    }
}
