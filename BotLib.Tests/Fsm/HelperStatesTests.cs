using BotLib.Engine.Commands;
using BotLib.Engine.Messages;
using BotLib.Tests.TestSupport;

namespace BotLib.Tests.Fsm;

[TestClass]
public class HelperStatesTests
{
    [TestMethod]
    public void MultipleButtonsState_Init_QueuesTypingAndKeyboardMessage()
    {
        var bot = TestBotFactory.Create<MultipleButtonsTestState>();

        bot.CreateMachine(100);
        var queue = bot.MessageSender.SnapshotQueue().ToArray();
        var keyboard = ((TelegramTextMessageWithKeyboard)queue[1]).ReplyMarkup.InlineKeyboard
            .Select(row => row.ToArray())
            .ToArray();

        Assert.AreEqual(2, queue.Length);
        Assert.AreEqual(TelegramMessageType.Typing, queue[0].MessageType);
        Assert.AreEqual(TelegramMessageType.TextWithKeyboard, queue[1].MessageType);
        Assert.AreEqual(1, keyboard.Length);
        Assert.AreEqual(2, keyboard[0].Length);
    }

    [TestMethod]
    public void TwoButtonsState_Init_BuildsTwoButtons()
    {
        var bot = TestBotFactory.Create<TwoButtonsTestState>();

        bot.CreateMachine(100);
        var keyboardMessage = (TelegramTextMessageWithKeyboard)bot.MessageSender.SnapshotQueue().Last();
        var keyboard = keyboardMessage.ReplyMarkup.InlineKeyboard
            .Select(row => row.ToArray())
            .ToArray();

        Assert.AreEqual(1, keyboard.Length);
        Assert.AreEqual(2, keyboard[0].Length);
    }

    [TestMethod]
    public void MultipleCheckBoxButtonsState_TogglesSelection_AndCallsDone()
    {
        CheckBoxTestState.Reset();
        var bot = TestBotFactory.Create<CheckBoxTestState>();
        var machine = bot.CreateMachine(100);
        var initialMessage = (TelegramTextMessageWithKeyboard)bot.MessageSender.SnapshotQueue().Last();
        var initialKeyboard = initialMessage.ReplyMarkup.InlineKeyboard
            .Select(row => row.ToArray())
            .ToArray();
        var firstOptionCallback = initialKeyboard[0][0].CallbackData;

        machine.SetLastMessageId(555);
        machine.ProcessCommand(new TelegramButtonPressedCommand(100, firstOptionCallback!));

        var editedMessage = (TelegramTextMessageWithKeyboardEdited)bot.MessageSender.SnapshotQueue().Last();
        var editedKeyboard = editedMessage.ReplyMarkup.InlineKeyboard
            .Select(row => row.ToArray())
            .ToArray();
        StringAssert.StartsWith(editedKeyboard[0][0].Text, "▪");
        var updatedMainButtonCallback = editedKeyboard[^1][0].CallbackData;

        machine.ProcessCommand(new TelegramButtonPressedCommand(100, updatedMainButtonCallback!));

        CollectionAssert.AreEqual(new[] { "alpha" }, CheckBoxTestState.LastDoneValues);
    }
}
