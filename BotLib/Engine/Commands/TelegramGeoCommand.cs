using BotLib.Engine.Exceptions;

namespace BotLib.Engine.Commands
{
    public class TelegramGeoCommand : TelegramCommand
    {
        public TelegramGeoCommand(long UserId, double latitude, double longitude)
            : base(TelegramCommandType.Geo, UserId, new[] { latitude, longitude })
        {
        }

        public TelegramGeoCommand(long UserId, object Argument)
            : base(TelegramCommandType.Geo, UserId, ValidateArgument(Argument))
        {
        }

        public double Latitude => ((double[])Argument)[0];

        public double Longitude => ((double[])Argument)[1];

        private static double[] ValidateArgument(object argument)
        {
            if (argument is null)
            {
                throw new InvalidCommandArgumentException("Command argument cannot be null", typeof(object));
            }

            if (argument is not double[] coordinates)
            {
                throw new InvalidCommandArgumentException("Invalid type of command's argument", argument.GetType());
            }

            if (coordinates.Length != 2)
            {
                throw new InvalidCommandArgumentException("The length of array is not 2", typeof(double[]));
            }

            return coordinates;
        }
    }
}
