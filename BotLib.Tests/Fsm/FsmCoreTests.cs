using BotLib.Engine.Commands;
using BotLib.Engine.Messages;
using BotLib.Fsm.FsmEventArgs;
using BotLib.Tests.TestSupport;

namespace BotLib.Tests.Fsm;

[TestClass]
public class FsmCoreTests
{
    [TestMethod]
    public void BotMachine_CreatesInitialState_AndCallsInitOnce()
    {
        CountingState.Reset();
        var bot = TestBotFactory.Create<CountingState>();

        var machine = bot.CreateMachine(100);

        Assert.IsInstanceOfType<CountingState>(machine.ActiveState);
        Assert.AreEqual(1, CountingState.InitCalls);
    }

    [TestMethod]
    public void BotMachine_StateTransition_UpdatesActiveState_AndInitializesNewState()
    {
        TransitionState.Reset();
        var bot = TestBotFactory.Create<TransitionState>();
        var machine = bot.CreateMachine(100);

        machine.ProcessCommand(new TelegramTextCommand(100, "go"));

        Assert.IsInstanceOfType<TransitionState.NextState>(machine.ActiveState);
        Assert.AreEqual(1, TransitionState.InitCalls);
        Assert.AreEqual(1, TransitionState.NextState.InitCalls);
    }

    [TestMethod]
    public void BotMachine_SetLastMessageId_UpdatesMachineAndState()
    {
        CountingState.Reset();
        var bot = TestBotFactory.Create<CountingState>();
        var machine = bot.CreateMachine(100);

        machine.SetLastMessageId(321);

        Assert.AreEqual(321, machine.LastMessageId);
        Assert.AreEqual(321, machine.ActiveState.LastMessageId);
    }

    [TestMethod]
    public void BotMachine_ReceiveParametricStart_RaisesEvent()
    {
        CountingState.Reset();
        var bot = TestBotFactory.Create<CountingState>();
        var machine = bot.CreateMachine(100);
        ParametricStartEventArgs? received = null;

        machine.ParametricStartReceived += (_, args) => received = args;
        machine.ReceiveParametricStart(new BotLib.Fsm.FsmEventArgs.ParametricStartEventArgs
        {
            ParametricCommand = "deep-link",
            UserId = 100
        });

        Assert.IsNotNull(received);
        Assert.AreEqual("deep-link", received!.ParametricCommand);
        Assert.AreEqual(100L, received.UserId);
    }

    [TestMethod]
    public void BotState_MessagePublishing_RoutesToExpectedQueues()
    {
        var bot = TestBotFactory.Create<MessagePublishingState>();
        var machine = bot.CreateMachine(100);
        var state = (MessagePublishingState)machine.ActiveState;

        bot.MessageSender.StopProcessing();
        bot.NonPriorityMessageSender.StopProcessing();

        state.PublishNormal("normal");
        state.PublishImmediate("immediate");
        state.PublishNonPriority("background");

        var normalQueue = bot.MessageSender.SnapshotQueue().ToArray();
        var backgroundQueue = bot.NonPriorityMessageSender.SnapshotQueue().ToArray();

        Assert.AreEqual(2, normalQueue.Length);
        Assert.AreEqual("immediate", ((TelegramTextMessage)normalQueue[0]).Text);
        Assert.AreEqual("normal", ((TelegramTextMessage)normalQueue[1]).Text);
        Assert.AreEqual(1, backgroundQueue.Length);
        Assert.AreEqual("background", ((TelegramTextMessage)backgroundQueue[0]).Text);
    }
}
