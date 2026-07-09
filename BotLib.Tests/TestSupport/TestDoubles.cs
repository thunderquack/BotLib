using BotLib.Engine;
using BotLib.Engine.Commands;
using BotLib.Engine.Messages;
using BotLib.Fsm;
using BotLib.Fsm.FsmEventArgs;
using BotLib.Fsm.HelperStates;
using System.Net.Http;
using Telegram.Bot.Types.Enums;

namespace BotLib.Tests.TestSupport;

internal sealed class TestBot : TelegramFsmBot
{
    public TestBot(Type initStateType, Type parametricInitStateType, Type botMachineType)
        : base("123456:TESTTOKEN", initStateType, parametricInitStateType, botMachineType, httpClient: new HttpClient())
    {
        MessageSender.StopProcessing();
        NonPriorityMessageSender.StopProcessing();
    }

    public override bool PerformPreCheckoutQuery(string InvoiceId, ref string OopsAnser) => true;

    protected override bool IsException(TelegramCommand command) => false;

    protected override void Init()
    {
        me = "test-bot";
    }
}

internal sealed class TestMachine : BotMachine
{
    public TestMachine(long UserId, TelegramMessageSender sender, Type initStateType, TelegramFsmBot bot)
        : base(UserId, sender, initStateType, bot)
    {
    }
}

internal sealed class CountingState : BotState
{
    public static int InitCalls { get; private set; }
    public static int ProcessCalls { get; private set; }

    public CountingState(long UserId, BotMachine Machine) : base(UserId, Machine)
    {
    }

    public static void Reset()
    {
        InitCalls = 0;
        ProcessCalls = 0;
    }

    public override void Init()
    {
        InitCalls++;
        PostMessage(new TelegramTextMessage(UserId, "counting-state"));
    }

    public override void ProcessCommand(TelegramCommand command)
    {
        ProcessCalls++;
    }
}

internal sealed class TransitionState : BotState
{
    public static int InitCalls { get; private set; }

    public TransitionState(long UserId, BotMachine Machine) : base(UserId, Machine)
    {
    }

    public static void Reset()
    {
        InitCalls = 0;
        NextState.InitCalls = 0;
    }

    public override void Init()
    {
        InitCalls++;
        PostMessage(new TelegramTextMessage(UserId, "transition-state"));
    }

    public override void ProcessCommand(TelegramCommand command)
    {
        ActivateState(new NextState(UserId, Machine));
    }

    internal sealed class NextState : BotState
    {
        public static int InitCalls { get; set; }

        public NextState(long UserId, BotMachine Machine) : base(UserId, Machine)
        {
        }

        public override void Init()
        {
            InitCalls++;
            PostMessage(new TelegramTextMessage(UserId, "next-state"));
        }

        public override void ProcessCommand(TelegramCommand command)
        {
        }
    }
}

internal sealed class MessagePublishingState : BotState
{
    public MessagePublishingState(long UserId, BotMachine Machine) : base(UserId, Machine)
    {
    }

    public override void Init()
    {
    }

    public override void ProcessCommand(TelegramCommand command)
    {
    }

    public void PublishNormal(string text)
    {
        PostMessage(new TelegramTextMessage(UserId, text));
    }

    public void PublishImmediate(string text)
    {
        PostMessage(new TelegramTextMessage(UserId, text), immediately: true);
    }

    public void PublishNonPriority(string text)
    {
        PostNonPriorityMessage(new TelegramTextMessage(UserId, text));
    }
}

internal sealed class MultipleButtonsTestState : MultipleButtonsState
{
    public MultipleButtonsTestState(long UserId, BotMachine Machine) : base(UserId, Machine)
    {
    }

    protected override Dictionary<string, string> ButtonList { get; } = new()
    {
        ["One"] = "one",
        ["Two"] = "two"
    };

    protected override bool DisableWebPreview => false;

    protected override string Message => "Pick one";

    protected override ParseMode MessageParseMode => ParseMode.Markdown;

    public override void ProcessCommand(TelegramCommand command)
    {
    }
}

internal sealed class TwoButtonsTestState : TwoButtonsState
{
    public TwoButtonsTestState(long UserId, BotMachine Machine) : base(UserId, Machine)
    {
    }

    protected override string ButtonACommand => "a";

    protected override string ButtonAText => "A";

    protected override string ButtonBCommand => "b";

    protected override string ButtonBText => "B";

    protected override bool DisableWebPreview => false;

    protected override string Message => "Two buttons";

    protected override ParseMode MessageParseMode => ParseMode.Markdown;

    public override void ProcessCommand(TelegramCommand command)
    {
    }
}

internal sealed class CheckBoxTestState : MultipleCheckBoxButtonsState
{
    public static List<string>? LastDoneValues { get; private set; }

    public CheckBoxTestState(long UserId, BotMachine Machine) : base(UserId, Machine)
    {
    }

    public static void Reset()
    {
        LastDoneValues = null;
    }

    protected override Dictionary<string, string> ButtonList { get; } = new()
    {
        ["Alpha"] = "alpha",
        ["Beta"] = "beta"
    };

    protected override bool DisableWebPreview => false;

    protected override string Message => "Choose values";

    protected override ParseMode MessageParseMode => ParseMode.Markdown;

    protected override string MainButton => "Done";

    protected override void Done(List<string> chosenValues)
    {
        LastDoneValues = chosenValues.ToList();
    }
}

internal static class TestBotFactory
{
    public static TestBot Create<TState>() where TState : BotState
    {
        return new TestBot(typeof(TState), typeof(TState), typeof(TestMachine));
    }
}
