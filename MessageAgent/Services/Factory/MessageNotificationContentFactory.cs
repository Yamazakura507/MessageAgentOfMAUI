using MessageAgent.Core.Models;
using MessageAgent.Services.Models;

namespace MessageAgent.Services.Factory
{
    internal static class MessageNotificationContentFactory
    {
        private const int MaximumBodyLength = 420;

        public static MessageNotificationContent From(this Message message)
        {
            ArgumentNullException.ThrowIfNull(message);

            string title = string.IsNullOrWhiteSpace(message.Title) ? message.Type.DisplayName ?? message.Type.Name : message.Title;

            return new MessageNotificationContent(title, message.Description ?? message.Type.DisplayName ?? message.Type.Name);
        }

        public static MessageNotificationContent? From(this IEnumerable<Message> messages)
        {
            ArgumentNullException.ThrowIfNull(messages);

            Message[] items = messages.Where(message => message is not null).ToArray();

            if (items.Length == 0) return null;
            if (items.Length == 1) return items[0].From();

            string title = $"Новых сообщений: {items.Length}";
            IEnumerable<string> lines = items.Take(5).Select((message, index) =>
            {
                string itemTitle = string.IsNullOrWhiteSpace(message.Title) ? message.Type.DisplayName ?? message.Type.Name : message.Title;

                return $"{index + 1}. {itemTitle}";
            });

            string description = string.Join(Environment.NewLine, lines);

            if (items.Length > 5) description += $"{Environment.NewLine}И ещё: {items.Length - 5}";
            if (description.Length > MaximumBodyLength) description = description[..(MaximumBodyLength - 1)] + "…";

            return new MessageNotificationContent(title, description);
        }
    }
}
