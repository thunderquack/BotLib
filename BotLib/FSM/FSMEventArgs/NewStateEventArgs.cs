namespace BotLib.Fsm.FsmEventArgs
{
    public class NewStateEventArgs : System.EventArgs
    {
        public BotState BotState { get; set; }
    }
}