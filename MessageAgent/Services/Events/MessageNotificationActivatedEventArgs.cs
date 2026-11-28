namespace MessageAgent.Services.Events
{
    /// <summary>
    /// Contains the host-defined target carried by an activated notification.
    /// </summary>
    public sealed class MessageNotificationActivatedEventArgs(string target) : EventArgs
    {
        /// <summary>
        /// Gets the host-defined navigation target carried by the notification.
        /// </summary>
        public string Target { get; } = target;
    }
}
