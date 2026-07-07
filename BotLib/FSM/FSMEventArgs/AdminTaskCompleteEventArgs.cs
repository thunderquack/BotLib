using BotLib.Engine.AdminTasks;
using System;

namespace BotLib.Fsm.FsmEventArgs
{
    public class AdminTaskCompleteEventArgs : EventArgs
    {
        public AdminTaskCompleteEventArgs(AdminTask task)
        {
            this.AdminTask = task;
        }

        public AdminTask AdminTask { get; }
    }
}