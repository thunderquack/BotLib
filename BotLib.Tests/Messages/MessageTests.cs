using BotLib.Engine.Messages;

namespace BotLib.Tests.Messages;

[TestClass]
public class MessageTests
{
    [TestMethod]
    public void TelegramTextMessage_TruncatesLongText()
    {
        string text = new('x', TelegramTextMessage.TEXT_LENGTH + 10);

        var message = new TelegramTextMessage(10, text);

        Assert.AreEqual(TelegramTextMessage.TEXT_LENGTH, message.Text.Length);
    }

    [TestMethod]
    public void TelegramTextMessageWithKeyboard_PacksButtonsIntoRowsOfThree()
    {
        var message = new TelegramTextMessageWithKeyboard(10, "hello")
            .AddCallbackButton("1", "1")
            .AddCallbackButton("2", "2")
            .AddCallbackButton("3", "3")
            .AddCallbackButton("4", "4");

        var keyboard = message.ReplyMarkup.InlineKeyboard
            .Select(row => row.ToArray())
            .ToArray();

        Assert.AreEqual(2, keyboard.Length);
        Assert.AreEqual(3, keyboard[0].Length);
        Assert.AreEqual(1, keyboard[1].Length);
    }

    [TestMethod]
    public void TelegramTextMessageWithKeyboard_GetMessageToHide_DependsOnMessageId()
    {
        var message = new TelegramTextMessageWithKeyboard(10, "hello");

        Assert.IsInstanceOfType<TelegramEmptyMessage>(message.GetMessageToHide());

        message.SetMessageId(77);
        var hideMessage = message.GetMessageToHide();

        Assert.IsInstanceOfType<TelegramTextMessageWithKeyboardHide>(hideMessage);
        Assert.AreEqual(77, ((TelegramTextMessageWithKeyboardHide)hideMessage).OriginalMessageId);
    }

    [TestMethod]
    public void TelegramTextMessageWithKeyboardEdited_CanReplaceTextAndClearKeyboard()
    {
        var original = new TelegramTextMessageWithKeyboard(10, "old")
            .AddCallbackButton("1", "1")
            .AddCallbackButton("2", "2");

        var edited = new TelegramTextMessageWithKeyboardEdited(11, original, "new", clearKeyboard: true);

        Assert.AreEqual("new", edited.Text);
        Assert.AreEqual(11, edited.OriginalMessageId);
        Assert.AreEqual(0, edited.ReplyMarkup.InlineKeyboard.Count());
    }
}
