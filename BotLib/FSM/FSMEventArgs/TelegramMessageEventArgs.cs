using BotLib.Engine.Messages;

namespace BotLib.Fsm.FsmEventArgs
{
    public class TelegramMessageEventArgs : System.EventArgs
    {
        public bool Immediately { get; set; }
        public TelegramMessage TelegramMessage { get; set; }
    }
}