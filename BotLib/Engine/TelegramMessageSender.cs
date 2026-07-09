using BotLib.Engine.Messages;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace BotLib.Engine
{
    public class TelegramMessageSender : IDisposable, IAsyncDisposable
    {
        private const int SENDING_INTERVAL = 50;
        private readonly object syncRoot = new();
        private readonly TelegramFsmBot bot;
        private readonly Channel<TelegramMessage> normalChannel;
        private readonly Channel<TelegramMessage> priorityChannel;
        private readonly LinkedList<TelegramMessage> normalPending = new();
        private readonly LinkedList<TelegramMessage> priorityPending = new();
        private readonly CancellationTokenSource stoppingCts = new();
        private readonly Task processingTask;
        private bool disposed;
        private double intervalMilliseconds;

        /// <summary>
        /// Creates an instance of Sender
        /// </summary>
        /// <param name="bot">Reference to the bot</param>
        public TelegramMessageSender(TelegramFsmBot bot, bool logMessage = false)
            : this(bot, SENDING_INTERVAL, logMessage)
        {
        }

        /// <summary>
        /// Creates an instance of Sender
        /// </summary>
        /// <param name="bot">Reference to the bot</param>
        /// <param name="SendingInterval">Interval of sending in milliseconds</param>
        public TelegramMessageSender(TelegramFsmBot bot, int SendingInterval = 50, bool logMessage = false)
        {
            this.bot = bot;
            intervalMilliseconds = SendingInterval;
            LoggingEnabled = logMessage;

            var channelOptions = new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            };

            normalChannel = Channel.CreateUnbounded<TelegramMessage>(channelOptions);
            priorityChannel = Channel.CreateUnbounded<TelegramMessage>(channelOptions);
            processingTask = Task.Run(() => ProcessQueueAsync(stoppingCts.Token));
        }

        public double Interval
        {
            get
            {
                lock (syncRoot)
                {
                    return intervalMilliseconds;
                }
            }
        }

        public bool LoggingEnabled { get; set; } = false;

        internal IReadOnlyCollection<TelegramMessage> SnapshotQueue()
        {
            lock (syncRoot)
            {
                return priorityPending.Concat(normalPending).ToArray();
            }
        }

        internal void StopProcessing()
        {
            stoppingCts.Cancel();
        }

        public void Add(TelegramMessage telegramMessage)
        {
            ThrowIfDisposed();

            lock (syncRoot)
            {
                priorityPending.AddLast(telegramMessage);
            }

            if (!priorityChannel.Writer.TryWrite(telegramMessage))
            {
                throw new InvalidOperationException("Unable to queue priority telegram message.");
            }
        }

        public void Enqueue(TelegramMessage telegramMessage)
        {
            ThrowIfDisposed();

            lock (syncRoot)
            {
                normalPending.AddLast(telegramMessage);
            }

            if (!normalChannel.Writer.TryWrite(telegramMessage))
            {
                throw new InvalidOperationException("Unable to queue telegram message.");
            }
        }

        public void SetNewInterval(double interval)
        {
            lock (syncRoot)
            {
                intervalMilliseconds = interval;
            }
        }

        public async Task StopAsync()
        {
            if (!stoppingCts.IsCancellationRequested)
            {
                stoppingCts.Cancel();
            }

            await AwaitProcessingTaskAsync().ConfigureAwait(false);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            stoppingCts.Cancel();
            AwaitProcessingTaskAsync().GetAwaiter().GetResult();
            stoppingCts.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            stoppingCts.Cancel();
            await AwaitProcessingTaskAsync().ConfigureAwait(false);
            stoppingCts.Dispose();
        }

        private async Task ProcessQueueAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (true)
                {
                    TelegramMessage message = await ReadNextMessageAsync(cancellationToken).ConfigureAwait(false);
                    await SendMessageAsync(message, cancellationToken).ConfigureAwait(false);
                    await DelayBetweenMessagesAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        }

        private async Task<TelegramMessage> ReadNextMessageAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                if (TryReadPending(priorityChannel.Reader, priorityPending, out TelegramMessage priorityMessage))
                {
                    return priorityMessage;
                }

                if (TryReadPending(normalChannel.Reader, normalPending, out TelegramMessage normalMessage))
                {
                    return normalMessage;
                }

                Task<bool> priorityWait = priorityChannel.Reader.WaitToReadAsync(cancellationToken).AsTask();
                Task<bool> normalWait = normalChannel.Reader.WaitToReadAsync(cancellationToken).AsTask();
                Task<bool> completed = await Task.WhenAny(priorityWait, normalWait).ConfigureAwait(false);

                if (!await completed.ConfigureAwait(false))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
        }

        private bool TryReadPending(ChannelReader<TelegramMessage> reader, LinkedList<TelegramMessage> pendingQueue, out TelegramMessage message)
        {
            if (reader.TryRead(out message))
            {
                lock (syncRoot)
                {
                    if (pendingQueue.Count > 0)
                    {
                        pendingQueue.RemoveFirst();
                    }
                }

                return true;
            }

            return false;
        }

        private async Task SendMessageAsync(TelegramMessage message, CancellationToken cancellationToken)
        {
            if (LoggingEnabled)
            {
                try
                {
                    Console.WriteLine(DateTime.UtcNow);
                    Console.WriteLine(message.ToString());
                }
                catch (Exception err)
                {
                    BotUtils.LogException(err);
                }
            }

            switch (message.MessageType)
            {
                case TelegramMessageType.Empty:
                    break;

                case TelegramMessageType.Text:
                    await SendTextMessageAsync((TelegramTextMessage)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.TextWithKeyboard:
                    await SendTextWithKeyboardAsync((TelegramTextMessageWithKeyboard)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.TextWithKeyboardHide:
                    await HideKeyboardAsync((TelegramTextMessageWithKeyboardHide)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.TextWithLink:
                    await SendTextWithLinkAsync((TelegramTextMessageWithLink)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.Payment:
                    await SendPaymentAsync((TelegramPaymentMessage)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.Typing:
                    await SendTypingAsync(message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.File:
                    await SendFileAsync((TelegramFileMessage)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.Picture:
                    await SendPictureAsync((TelegramPictureMessage)message, cancellationToken).ConfigureAwait(false);
                    break;

                case TelegramMessageType.TextWithKeyboardEdited:
                    await EditTextWithKeyboardAsync((TelegramTextMessageWithKeyboardEdited)message, cancellationToken).ConfigureAwait(false);
                    break;
            }
        }

        private async Task SendTextMessageAsync(TelegramTextMessage msg, CancellationToken cancellationToken)
        {
            try
            {
                int result = (await bot.SendTextMessageAsync(
                    msg.ChatId,
                    msg.Text,
                    parseMode: msg.ParseMode,
                    disableWebPagePreview: msg.DisableWebPagePreview,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
                try
                {
                    int result = (await bot.SendTextMessageAsync(
                        msg.ChatId,
                        msg.Text,
                        parseMode: ParseMode.Markdown,
                        cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                    bot.SetLastMessageId(msg.ChatId, result);
                }
                catch (Exception internalError)
                {
                    BotUtils.LogException(internalError);
                }
            }
        }

        private async Task SendTextWithKeyboardAsync(TelegramTextMessageWithKeyboard msg, CancellationToken cancellationToken)
        {
            try
            {
                int result = (await bot.SendTextMessageAsync(
                    msg.ChatId,
                    msg.Text,
                    parseMode: msg.ParseMode,
                    replyMarkup: msg.ReplyMarkup,
                    disableWebPagePreview: msg.DisableWebPagePreview,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                msg.SetMessageId(result);
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
                try
                {
                    int result = (await bot.SendTextMessageAsync(
                        msg.ChatId,
                        msg.Text,
                        parseMode: ParseMode.Markdown,
                        replyMarkup: msg.ReplyMarkup,
                        disableWebPagePreview: msg.DisableWebPagePreview,
                        cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                    msg.SetMessageId(result);
                    bot.SetLastMessageId(msg.ChatId, result);
                }
                catch (Exception internalError)
                {
                    BotUtils.LogException(internalError);
                }
            }
        }

        private async Task HideKeyboardAsync(TelegramTextMessageWithKeyboardHide msg, CancellationToken cancellationToken)
        {
            try
            {
                int result = (await bot.EditMessageReplyMarkupAsync(
                    msg.ChatId,
                    msg.OriginalMessageId,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
            }
        }

        private async Task SendTextWithLinkAsync(TelegramTextMessageWithLink msg, CancellationToken cancellationToken)
        {
            try
            {
                int result = (await bot.SendTextMessageAsync(
                    msg.ChatId,
                    msg.Text,
                    parseMode: msg.ParseMode,
                    replyMarkup: msg.ReplyMarkup,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
                try
                {
                    int result = (await bot.SendTextMessageAsync(
                        msg.ChatId,
                        msg.Text,
                        parseMode: ParseMode.Markdown,
                        replyMarkup: msg.ReplyMarkup,
                        cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                    bot.SetLastMessageId(msg.ChatId, result);
                }
                catch (Exception internalError)
                {
                    BotUtils.LogException(internalError);
                }
            }
        }

        private async Task SendPaymentAsync(TelegramPaymentMessage msg, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(bot.PaymentsKey))
            {
                return;
            }

            try
            {
                int result = (await bot.SendInvoiceAsync(
                    msg.ChatId,
                    msg.Title,
                    msg.Description,
                    msg.InvoiceId,
                    bot.PaymentsKey,
                    "RUB",
                    msg.Prices,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
            }
        }

        private async Task SendTypingAsync(TelegramMessage message, CancellationToken cancellationToken)
        {
            try
            {
                await bot.SendChatActionAsync(message.ChatId, ChatAction.Typing, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
            }
        }

        private async Task SendFileAsync(TelegramFileMessage msg, CancellationToken cancellationToken)
        {
            try
            {
                using MemoryStream stream = new(msg.Data);
                InputFileStream inputFile = new(stream, msg.FileName);
                int result = (await bot.SendDocumentAsync(
                    msg.ChatId,
                    inputFile,
                    caption: msg.Caption,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
            }
        }

        private async Task SendPictureAsync(TelegramPictureMessage msg, CancellationToken cancellationToken)
        {
            try
            {
                using MemoryStream stream = new(msg.Data);
                InputFileStream inputFile = new(stream);
                int result = (await bot.SendPhotoAsync(
                    msg.ChatId,
                    inputFile,
                    caption: msg.Caption,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
            }
        }

        private async Task EditTextWithKeyboardAsync(TelegramTextMessageWithKeyboardEdited msg, CancellationToken cancellationToken)
        {
            try
            {
                int result = (await bot.EditMessageTextAsync(
                    msg.ChatId,
                    msg.OriginalMessageId,
                    msg.Text,
                    msg.ParseMode,
                    disableWebPagePreview: msg.DisableWebPagePreview,
                    replyMarkup: msg.Keyboard,
                    cancellationToken: cancellationToken).ConfigureAwait(false)).MessageId;
                msg.SetMessageId(result);
                bot.SetLastMessageId(msg.ChatId, result);
            }
            catch (Exception error)
            {
                BotUtils.LogException(error);
            }
        }

        private async Task DelayBetweenMessagesAsync(CancellationToken cancellationToken)
        {
            double delay;
            lock (syncRoot)
            {
                delay = intervalMilliseconds;
            }

            if (delay > 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(delay), cancellationToken).ConfigureAwait(false);
            }
        }

        private async Task AwaitProcessingTaskAsync()
        {
            try
            {
                await processingTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingCts.IsCancellationRequested)
            {
            }
        }

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(disposed, this);
        }
    }
}
