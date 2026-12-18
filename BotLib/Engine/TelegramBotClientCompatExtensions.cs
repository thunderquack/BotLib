using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.Payments;
using Telegram.Bot.Types.ReplyMarkups;

namespace Telegram.Bot
{
    internal static class TelegramBotClientCompatExtensions
    {
        public static Task<BotFullInfo> GetMeAsync(this ITelegramBotClient botClient, CancellationToken cancellationToken = default) =>
            botClient.GetMe(cancellationToken);

        public static Task<Message> SendTextMessageAsync(this ITelegramBotClient botClient, ChatId chatId, string text,
            ParseMode parseMode = default, ReplyMarkup replyMarkup = default, bool disableWebPagePreview = false,
            CancellationToken cancellationToken = default) =>
            botClient.SendMessage(chatId, text, parseMode, replyMarkup: replyMarkup,
                linkPreviewOptions: disableWebPagePreview ? new LinkPreviewOptions { IsDisabled = true } : default,
                cancellationToken: cancellationToken);

        public static Task SendChatActionAsync(this ITelegramBotClient botClient, ChatId chatId, ChatAction action,
            CancellationToken cancellationToken = default) =>
            botClient.SendChatAction(chatId, action, cancellationToken: cancellationToken);

        public static Task<Message> SendPhotoAsync(this ITelegramBotClient botClient, ChatId chatId, InputFile photo,
            string caption = default, ParseMode parseMode = default, ReplyMarkup replyMarkup = default,
            CancellationToken cancellationToken = default) =>
            botClient.SendPhoto(chatId, photo, caption, parseMode, replyMarkup: replyMarkup, cancellationToken: cancellationToken);

        public static Task<Message> SendDocumentAsync(this ITelegramBotClient botClient, ChatId chatId, InputFile document,
            string caption = default, ParseMode parseMode = default, ReplyMarkup replyMarkup = default,
            CancellationToken cancellationToken = default) =>
            botClient.SendDocument(chatId, document, caption, parseMode, replyMarkup: replyMarkup, cancellationToken: cancellationToken);

        public static Task<Message> EditMessageTextAsync(this ITelegramBotClient botClient, ChatId chatId, int messageId,
            string text, ParseMode parseMode = default, bool disableWebPagePreview = false,
            InlineKeyboardMarkup replyMarkup = default, CancellationToken cancellationToken = default) =>
            botClient.EditMessageText(chatId, messageId, text, parseMode, replyMarkup,
                disableWebPagePreview ? new LinkPreviewOptions { IsDisabled = true } : default,
                cancellationToken: cancellationToken);

        public static Task<Message> EditMessageReplyMarkupAsync(this ITelegramBotClient botClient, ChatId chatId, int messageId,
            InlineKeyboardMarkup replyMarkup = default, CancellationToken cancellationToken = default) =>
            botClient.EditMessageReplyMarkup(chatId, messageId, replyMarkup, cancellationToken: cancellationToken);

        public static Task<Message> SendInvoiceAsync(this ITelegramBotClient botClient, ChatId chatId, string title,
            string description, string payload, string providerToken, string currency, IEnumerable<LabeledPrice> prices,
            CancellationToken cancellationToken = default) =>
            botClient.SendInvoice(chatId, title, description, payload, currency, prices,
                providerToken: providerToken, cancellationToken: cancellationToken);

        public static Task AnswerCallbackQueryAsync(this ITelegramBotClient botClient, string callbackQueryId, string text = default,
            CancellationToken cancellationToken = default) =>
            botClient.AnswerCallbackQuery(callbackQueryId, text, cancellationToken: cancellationToken);

        public static Task AnswerInlineQueryAsync(this ITelegramBotClient botClient, string inlineQueryId,
            IEnumerable<Telegram.Bot.Types.InlineQueryResults.InlineQueryResult> results, bool isPersonal = false, int cacheTime = 300,
            CancellationToken cancellationToken = default) =>
            botClient.AnswerInlineQuery(inlineQueryId, results, isPersonal: isPersonal, cacheTime: cacheTime,
                cancellationToken: cancellationToken);

        public static Task AnswerPreCheckoutQueryAsync(this ITelegramBotClient botClient, string preCheckoutQueryId,
            string errorMessage = default, CancellationToken cancellationToken = default) =>
            botClient.AnswerPreCheckoutQuery(preCheckoutQueryId, errorMessage, cancellationToken);

        public static Task<string> ExportChatInviteLinkAsync(this ITelegramBotClient botClient, ChatId chatId,
            CancellationToken cancellationToken = default) =>
            botClient.ExportChatInviteLink(chatId, cancellationToken);

        public static Task<int> GetChatMemberCountAsync(this ITelegramBotClient botClient, ChatId chatId,
            CancellationToken cancellationToken = default) =>
            botClient.GetChatMemberCount(chatId, cancellationToken);

        public static Task<ChatMember> GetChatMemberAsync(this ITelegramBotClient botClient, ChatId chatId, long userId,
            CancellationToken cancellationToken = default) =>
            botClient.GetChatMember(chatId, userId, cancellationToken);

        public static Task BanChatMemberAsync(this ITelegramBotClient botClient, ChatId chatId, long userId,
            CancellationToken cancellationToken = default) =>
            botClient.BanChatMember(chatId, userId, cancellationToken: cancellationToken);

        public static Task UnbanChatMemberAsync(this ITelegramBotClient botClient, ChatId chatId, long userId,
            CancellationToken cancellationToken = default) =>
            botClient.UnbanChatMember(chatId, userId, cancellationToken: cancellationToken);

        public static Task<ChatFullInfo> GetChatAsync(this ITelegramBotClient botClient, ChatId chatId,
            CancellationToken cancellationToken = default) =>
            botClient.GetChat(chatId, cancellationToken);

        public static Task<ChatMember[]> GetChatAdministratorsAsync(this ITelegramBotClient botClient, ChatId chatId,
            CancellationToken cancellationToken = default) =>
            botClient.GetChatAdministrators(chatId, cancellationToken: cancellationToken);

        public static Task GetInfoAndDownloadFileAsync(this ITelegramBotClient botClient, string fileId, Stream destination,
            CancellationToken cancellationToken = default) =>
            botClient.GetInfoAndDownloadFile(fileId, destination, cancellationToken);
    }
}
