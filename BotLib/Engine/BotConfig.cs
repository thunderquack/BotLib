using System;
using System.Text.Json;

namespace BotLib.Engine
{
    internal class FsmBotConfig : ConfigStorage
    {
        public int MainAdminId => Convert.ToInt32(this["MainAdminId"]);

        public DateTime StartTime
        {
            get
            {
                if (this["StartTime"] == null)
                    this["StartTime"] = BotUtils.DateTimeToJsonString(DateTime.UtcNow);
                return BotUtils.JsonStringToDateTime(this["StartTime"]);
            }
            set => this["StartTime"] = JsonSerializer.Serialize(value);
        }

        public FsmBotConfig(string FileName) : base(FileName)
        {
        }
    }
}