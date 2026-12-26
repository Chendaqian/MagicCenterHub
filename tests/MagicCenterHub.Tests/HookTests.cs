using MagicCenterHub.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using System.IO.Pipes;

namespace MagicCenterHub.Tests;

[TestClass]
public class HookTests
{
    [TestMethod]
    [DataRow("{}")]
    [DataRow("not json")]
    [DataRow("[]")]
    [DataRow("{\"ledMode\":99}")]
    [DataRow("{\"ledMode\":-1}")]
    [DataRow("{\"ledMode\":2.5}")]
    [DataRow("{\"ledMode\":null}")]
    [DataRow("{\"ledMode\":\"3\"}")]
    public void InvalidMessagesAreIgnored(string json)
    {
        Assert.IsNull(NamedPipeListenerService.ParseMessage(json));
    }

    [TestMethod]
    public void AllModesIncludingOffAreAccepted()
    {
        for (int mode = 0; mode <= 19; mode++)
            Assert.AreEqual(mode, NamedPipeListenerService.ParseMessage($"{{\"ledMode\":{mode}}}")?.LedMode);
    }

    [TestMethod]
    public async Task SilentClientsTimeOutAndListenerRestartsAsync()
    {
        string name = $"MagicCenterHub.Tests.{Guid.NewGuid():N}";
        using NamedPipeListenerService listener = new(name);
        TaskCompletionSource<int> received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        listener.HookMessageReceived += message => received.TrySetResult(message.LedMode);
        listener.Start();
        using NamedPipeClientStream stalled = new(".", name, PipeDirection.Out);
        using NamedPipeClientStream stalledToo = new(".", name, PipeDirection.Out);
        await stalled.ConnectAsync(3000);
        await stalledToo.ConnectAsync(3000);
        await SendAsync(name, 0);
        Assert.AreEqual(0, await received.Task.WaitAsync(TimeSpan.FromSeconds(3)));

        listener.Stop();
        received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        listener.Start();
        await SendAsync(name, 19);
        Assert.AreEqual(19, await received.Task.WaitAsync(TimeSpan.FromSeconds(3)));
    }

    private static async Task SendAsync(string name, int mode)
    {
        using NamedPipeClientStream client = new(".", name, PipeDirection.Out);
        await client.ConnectAsync(3000);
        await using StreamWriter writer = new(client);
        await writer.WriteLineAsync($"{{\"ledMode\":{mode}}}");
    }
}
