using BotLib.Engine;
using BotLib.FSM;
using System;

namespace TestConsoleApp
{
    internal class TestMachine : BotMachine
    {
        public TestMachine(long UserId, TelegramMessageSender sender, Type InitStateType, TelegramFsmBot Bot) : base(UserId, sender, InitStateType, Bot)
        {
        }
    }
}