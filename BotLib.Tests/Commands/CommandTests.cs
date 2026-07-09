using BotLib.Engine.Commands;
using BotLib.Engine.Exceptions;

namespace BotLib.Tests.Commands;

[TestClass]
public class CommandTests
{
    [TestMethod]
    public void TelegramGeoCommand_TypedConstructor_StoresCoordinates()
    {
        var command = new TelegramGeoCommand(42, 10.5, 20.5);

        Assert.AreEqual(TelegramCommandType.Geo, command.CommandType);
        Assert.AreEqual(10.5, command.Latitude);
        Assert.AreEqual(20.5, command.Longitude);
    }

    [TestMethod]
    public void TelegramGeoCommand_ObjectConstructor_RejectsWrongLength()
    {
        Assert.ThrowsExactly<InvalidCommandArgumentException>(() => new TelegramGeoCommand(42, new[] { 1.0 }));
    }

    [TestMethod]
    public void TelegramTextCommand_RejectsWrongType()
    {
        Assert.ThrowsExactly<InvalidCommandArgumentException>(() => new TelegramTextCommand(42, 123));
    }

    [TestMethod]
    public void TelegramFileCommand_ExposesBinaryPayload()
    {
        byte[] data = [1, 2, 3];
        var command = new TelegramFileCommand(42, data, "file.bin");

        CollectionAssert.AreEqual(data, command.RawBytes);
        Assert.AreEqual("AQID", command.FileText);
        Assert.AreEqual("file.bin", command.FileName);
    }

    [TestMethod]
    public void TelegramPhotoCommand_RejectsNonBinaryPayload()
    {
        Assert.ThrowsExactly<InvalidCommandArgumentException>(() => new TelegramPhotoCommand(42, "bad", "caption"));
    }
}
