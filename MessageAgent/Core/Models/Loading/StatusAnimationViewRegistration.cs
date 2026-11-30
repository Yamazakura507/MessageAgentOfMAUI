namespace MessageAgent.Core.Models.Loading
{
    internal sealed class StatusAnimationViewRegistration
    {
        public bool IsPopup { get; }
        public LoadingActionState? State { get; set; }
        public bool IsActive { get; set; }

        public StatusAnimationViewRegistration(bool isPopup)
        {
            IsPopup = isPopup;
        }
    }
}
