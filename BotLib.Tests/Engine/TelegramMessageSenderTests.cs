using BotLib.Engine.Messages;
using BotLib.Tests.TestSupport;

namespace BotLib.Tests.Engine;

[TestClass]
public class TelegramMessageSenderTests
{
    [TestMethod]
    public void Add_PlacesMessagesAheadOfNormalQueue_AndPreservesPriorityOrder()
    {
        var bot = TestBotFactory.Create<CountingState>();

        bot.MessageSender.Enqueue(new TelegramTextMessage(10, "normal-1"));
        bot.MessageSender.Enqueue(new TelegramTextMessage(10, "normal-2"));
        bot.MessageSender.Add(new TelegramTextMessage(10, "priority-1"));
        bot.MessageSender.Add(new TelegramTextMessage(10, "priority-2"));

        var queue = bot.MessageSender.SnapshotQueue()
            .Cast<TelegramTextMessage>()
            .Select(message => message.Text)
            .ToArray();

        CollectionAssert.AreEqual(
            new[] { "priority-1", "priority-2", "normal-1", "normal-2" },
            queue);
    }

    [TestMethod]
    public async Task StopAsync_IsSafeAfterProcessingWasAlreadyStopped()
    {
        var bot = TestBotFactory.Create<CountingState>();

        await bot.MessageSender.StopAsync();
        await bot.MessageSender.StopAsync();

        Assert.AreEqual(0, bot.MessageSender.SnapshotQueue().Count);
    }
}
