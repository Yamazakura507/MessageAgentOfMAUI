using MessageAgent.Controls.Provider;
using MessageAgent.Core.Enums.Link;
using MessageAgent.Core.Models;
using MessageAgent.Core.Models.Dialogs.Options;
using MessageAgent.Core.Models.ExtentionKinds;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace MessageAgent.Services.Extensions
{
    /// <summary>
    /// Convenience entry points for built-in message categories and CAPTCHA dialogs.
    /// </summary>
    public static class MessageDialogs
    {
        /// <summary>
        /// Shows a red Error message-details dialog.
        /// </summary>
        public static ValueTask<MessageDetailsPage> ErrorAsync(string title, string? description = null, Page? hostPage = null)
            => MessageType.Error.CreateMessage(title, description).ShowAsync(hostPage);

        /// <summary>
        /// Shows an Alert message-details dialog.
        /// </summary>
        public static ValueTask<MessageDetailsPage> AlertAsync(string title, string? description = null, Page? hostPage = null)
            => MessageType.Alert.CreateMessage(title, description).ShowAsync(hostPage);

        /// <summary>
        /// Shows an Info message-details dialog.
        /// </summary>
        public static ValueTask<MessageDetailsPage> InfoAsync(string title, string? description = null, Page? hostPage = null)
            => MessageType.Info.CreateMessage(title, description).ShowAsync(hostPage);

        /// <summary>
        /// Shows the CAPTCHA modal. Returns false on cancellation.
        /// </summary>
        public static async ValueTask<bool> ShowCaptchaAsync(MessageCaptchaOptions? options = null, Page? hostPage = null)
        {
            options ??= new MessageCaptchaOptions();
            MessageCaptchaPage? dialog = null;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                dialog = await MessageCaptchaPage.CreateAsync(options);

                Page page = hostPage
                    ?? Application.Current?.Windows.FirstOrDefault(window => window.Page is not null)?.Page
                    ?? throw new InvalidOperationException("Не удалось определить страницу для CAPTCHA. Передайте hostPage явно.");

                // When the host belongs to Shell, modal navigation must go through
                // Shell.Navigation. A CurrentPage.Navigation proxy can report a
                // different ModalStack on Windows, even when the modal was pushed.
                Shell? shell = page as Shell
                    ?? (page as VisualElement)?.Window?.Page as Shell
                    ?? Shell.Current;
                INavigation navigation = page.Navigation;
                string diagnosticPath = Path.Combine(Path.GetTempPath(), "IKP-CAPTCHA-Diagnostics.log");

                void Trace(string message)
                {
                    try
                    {
                        File.AppendAllText(
                            diagnosticPath,
                            $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}");
                    }
                    catch (Exception traceException)
                    {
                        Debug.WriteLine($"CAPTCHA diagnostic write failed: {traceException.Message}");
                    }
                }

                Trace($"BEFORE_PUSH host={page.GetType().FullName}; shell={(shell is null ? "null" : shell.GetType().FullName)}; hostNav={navigation.GetType().FullName}; shellNav={(shell is null ? "null" : shell.Navigation.GetType().FullName)}; hostModalCount={navigation.ModalStack.Count}; shellModalCount={(shell?.Navigation.ModalStack.Count.ToString() ?? "n/a")}; route={shell?.CurrentState?.Location?.OriginalString ?? "n/a"}");

                await navigation.PushModalAsync(dialog, animated: false);

                INavigation? shellNavigation = shell?.Navigation;
                INavigation? currentPageNavigation = shell?.CurrentPage?.Navigation;
                bool pushedToHost = navigation.ModalStack.Contains(dialog);
                bool pushedToShell = shellNavigation?.ModalStack.Contains(dialog) == true;
                bool pushedToCurrentPage = currentPageNavigation?.ModalStack.Contains(dialog) == true;

                Trace($"AFTER_PUSH hostStack={navigation.ModalStack.Count}; shellStack={shellNavigation?.ModalStack.Count.ToString() ?? "n/a"}; currentPageStack={currentPageNavigation?.ModalStack.Count.ToString() ?? "n/a"}; pushedHost={pushedToHost}; pushedShell={pushedToShell}; pushedCurrentPage={pushedToCurrentPage}; dialogType={dialog.GetType().FullName}");

                if (!pushedToHost && !pushedToShell && !pushedToCurrentPage)
                    throw new InvalidOperationException(
                        $"CAPTCHA modal was not pushed. Host={page.GetType().Name}; shell={shell?.GetType().Name ?? "null"}; hostStack={navigation.ModalStack.Count}; shellStack={shellNavigation?.ModalStack.Count.ToString() ?? "n/a"}; currentPageStack={currentPageNavigation?.ModalStack.Count.ToString() ?? "n/a"}.");
            });

            return await dialog!.Result;
        }

        /// <summary>
        /// Creates a list-ready message from an exception using the supplied message category.
        /// The exception text is retained as the detailed description and links are extracted.
        /// </summary>
        /// <param name="exception">The exception to report.</param>
        /// <param name="type">The MessageAgent category to apply.</param>
        /// <returns>A populated, ready-to-add message.</returns>
        public static Message CreateMessage(this MessageType type, Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);
            ArgumentNullException.ThrowIfNull(type);

            return type.CreateMessage(exception.Message, exception.ToString());
        }

        /// <summary>
        /// Creates a list-ready message from an title and description using the supplied message category.
        /// </summary>
        /// <param name="title">The title to report.</param>
        /// <param name="description">The description to report.</param>
        /// <param name="type">The MessageAgent category to apply.</param>
        /// <returns>A populated, ready-to-add message.</returns>
        private static Message CreateMessage(this MessageType type, string title, string? description)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);

            Message message = new()
            {
                Type = type,
                Title = title,
                Description = description
            };

            message.ExtractLinksFromDescription();

            return message;
        }

        /// <summary>
        /// Finds HTTP(S) links in a message description and moves them to Message.Links.
        /// </summary>
        private static void ExtractLinksFromDescription(this Message message)
        {
            if (string.IsNullOrWhiteSpace(message.Description)) return;

            const string pattern = @"(?i)\b(?:https?://|www\.)[^\s<>""']+";

            MatchCollection matches = Regex.Matches(message.Description, pattern);

            if (matches.Count == 0) return;

            string description = message.Description;

            List<(Match Match, MessageLink Link)> extractedLinks = new();

            foreach (Match match in matches.Cast<Match>())
            {
                string candidate = match.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}');

                if (candidate.Length == 0) continue;

                string url = candidate.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? $"https://{candidate}" : candidate;

                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) continue;

                extractedLinks.Add((match, new MessageLink
                {
                    Type = MessageLinkType.Web,
                    Path = uri.AbsoluteUri,
                    Title = uri.Host
                }));
            }

            foreach ((Match match, _) in extractedLinks.AsEnumerable().Reverse())
            {
                string candidate = match.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}');

                description = description.Remove(match.Index, candidate.Length);
            }

            foreach ((_, MessageLink link) in extractedLinks) message.Links.Add(link);

            message.Description = Regex.Replace(description, @"[ \t]{2,}", " ").Trim();
        }
    }
}
