using System.Runtime.InteropServices;

namespace MessageAgent.Platforms.Windows.NotificationRegistration.Models
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct TokenElevation
    {
        public int TokenIsElevated;
    }
}
