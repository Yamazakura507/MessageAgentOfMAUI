namespace MessageAgent.Core.Enums.Dialog;

/// <summary>
/// Visual mode of the CAPTCHA challenge.
/// </summary>
public enum MessageCaptchaMode
{
    /// <summary>
    /// Uses a distorted text challenge that the user must type.
    /// </summary>
    Text,

    /// <summary>
    /// Uses an image puzzle in which the user moves a cutout piece to its target.
    /// </summary>
    Image,

    /// <summary>
    /// Randomly selects either a high-distortion text challenge or an image puzzle.
    /// Use the MessageCaptchaOptions.ShowCaptchaAsync extension to resolve this mode
    /// and provide the shared image-resource loader.
    /// </summary>
    Random
}
