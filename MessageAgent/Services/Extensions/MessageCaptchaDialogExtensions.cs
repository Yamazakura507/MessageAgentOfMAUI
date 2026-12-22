using System.Diagnostics;
using System.Security.Cryptography;
using MessageAgent.Core.Enums.Dialog;
using MessageAgent.Core.Models.Dialogs.Options;

namespace MessageAgent.Services.Extensions;

/// <summary>
/// Helpers for displaying CAPTCHA dialogs using image resources supplied by the calling application.
/// </summary>
public static class MessageCaptchaDialogExtensions
{
    private static readonly TimeSpan RandomImageLoadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Shows a CAPTCHA dialog. Random mode selects either high-distortion text or an image puzzle;
    /// image mode selects a name from the list supplied by the calling application.
    /// </summary>
    /// <param name="options">The challenge settings.</param>
    /// <param name="captchaImageNames">The image file names supplied by the calling application. Required when the resolved mode is <see cref="MessageCaptchaMode.Image"/>.</param>
    /// <param name="loadImageAsync">Loads an image through the calling application's resource provider.</param>
    /// <param name="hostPage">The page that hosts the modal dialog.</param>
    /// <param name="cancellationToken">Cancels image loading.</param>
    /// <returns><see langword="true"/> when the challenge is passed; otherwise, <see langword="false"/>.</returns>
    public static async ValueTask<bool> ShowCaptchaManyImageAsync(
        this MessageCaptchaOptions options,
        IReadOnlyList<string> captchaImageNames,
        Func<string, CancellationToken, Task<byte[]>> loadImageAsync,
        Page? hostPage = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(captchaImageNames);
        ArgumentNullException.ThrowIfNull(loadImageAsync);

        MessageCaptchaMode selectedMode = options.Mode;

        if (selectedMode == MessageCaptchaMode.Random)
        {
            selectedMode = RandomNumberGenerator.GetInt32(100) % 2 == 0 ? MessageCaptchaMode.Text : MessageCaptchaMode.Image;
        }

        MessageCaptchaOptions selectedOptions = new()
        {
            Mode = selectedMode,
            SourceText = options.SourceText,
            TextLength = options.TextLength,
            DistortionLevel = options.Mode == MessageCaptchaMode.Random && selectedMode == MessageCaptchaMode.Text
                ? MessageCaptchaDistortionLevel.High
                : options.DistortionLevel,
            Prompt = options.Prompt,
            VerifyText = options.VerifyText,
            CancelText = options.CancelText,
            Shape = options.Shape,
            Position = options.Position,
            Tolerance = options.Tolerance,
            Image = options.Image
        };

        if (selectedMode == MessageCaptchaMode.Image)
        {
            string[] availableImageNames = captchaImageNames.ToArray();

            if (availableImageNames.Length == 0)
                throw new ArgumentException("At least one CAPTCHA image name must be supplied when image mode is selected.", nameof(captchaImageNames));

            if (availableImageNames.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("CAPTCHA image names cannot contain null, empty, or whitespace values.", nameof(captchaImageNames));

            if (availableImageNames.Any(name => name.Contains('/') || name.Contains('\\')))
                throw new ArgumentException("CAPTCHA image names must be file names and cannot contain path separators.", nameof(captchaImageNames));

            string imageName = availableImageNames[RandomNumberGenerator.GetInt32(availableImageNames.Length)];

            try
            {
                using CancellationTokenSource imageLoadCts =
                    CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                if (options.Mode == MessageCaptchaMode.Random)
                    imageLoadCts.CancelAfter(RandomImageLoadTimeout);

                byte[] imageBytes = await loadImageAsync(imageName, imageLoadCts.Token).ConfigureAwait(false);

                if (imageBytes is null || imageBytes.Length == 0)
                    throw new InvalidOperationException($"The CAPTCHA image provider returned no data for '{imageName}'.");

                selectedOptions.Image = ImageSource.FromStream(
                    () => new MemoryStream(imageBytes, writable: false));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (options.Mode == MessageCaptchaMode.Random)
            {
                Debug.WriteLine(
                    $"MessageAgent: random image CAPTCHA failed to load; using the local text challenge. {exception}");

                selectedOptions.Mode = MessageCaptchaMode.Text;
                selectedOptions.DistortionLevel = MessageCaptchaDistortionLevel.High;
                selectedOptions.Image = null;
            }
        }
        else if (selectedMode != MessageCaptchaMode.Text)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Неизвестный режим CAPTCHA.");
        }

        return await MessageDialogs.ShowCaptchaAsync(selectedOptions, hostPage);
    }
}
