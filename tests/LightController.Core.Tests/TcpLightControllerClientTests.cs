using System.Net;
using System.Net.Sockets;
using System.Text;
using LightController.Core.Models;
using LightController.Core.Networking;
using LightController.Core.Protocols;

namespace LightController.Core.Tests;

public sealed class TcpLightControllerClientTests
{
    [Fact]
    public async Task SetLightAsync_ExchangesFramedRequestAndResponse()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var serverTask = Task.Run(async () =>
        {
            using var serverClient =
                await listener.AcceptTcpClientAsync(cancellationToken);
            await using var stream = serverClient.GetStream();
            using var reader = new StreamReader(
                stream,
                Encoding.ASCII,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);
            await using var writer = new StreamWriter(
                stream,
                Encoding.ASCII,
                bufferSize: 1024,
                leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\r\n"
            };

            var request = await reader.ReadLineAsync(cancellationToken);
            Assert.Equal("SET LIGHT ON", request);
            await writer.WriteLineAsync(
                "OK LIGHT ON".AsMemory(),
                cancellationToken);
        }, cancellationToken);

        await using var client =
            new TcpLightControllerClient(new AsciiLightProtocol());
        var settings = new ConnectionSettings(
            "127.0.0.1",
            port,
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1));

        await client.ConnectAsync(settings, cancellationToken);
        var response = await client.SetLightAsync(true, cancellationToken);

        Assert.True(response.IsSuccess);
        Assert.True(response.IsLightOn is true);
        await serverTask;
        listener.Stop();
    }
}
