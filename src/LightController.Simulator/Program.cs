using System.Net;
using System.Net.Sockets;
using System.Text;
using LightController.Core.Protocols;

var options = SimulatorOptions.Parse(args);
var protocol = new AsciiLightProtocol();
var state = new LightStateStore();
using var shutdown = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};

var listener = new TcpListener(options.BindAddress, options.Port);
listener.Start();

Console.WriteLine("Light Controller Simulator");
Console.WriteLine($"Listening : {options.BindAddress}:{options.Port}");
Console.WriteLine("Protocol  : ASCII + CRLF");
Console.WriteLine("Stop      : Ctrl+C");
Console.WriteLine();

try
{
    while (!shutdown.IsCancellationRequested)
    {
        var client = await listener.AcceptTcpClientAsync(shutdown.Token);
        _ = HandleClientAsync(
            client,
            protocol,
            state,
            options.ResponseDelay,
            shutdown.Token);
    }
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
    // Normal shutdown.
}
finally
{
    listener.Stop();
}

static async Task HandleClientAsync(
    TcpClient client,
    ILightProtocol protocol,
    LightStateStore state,
    TimeSpan responseDelay,
    CancellationToken cancellationToken)
{
    var remote = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] CONNECT {remote}");

    using (client)
    {
        await using var stream = client.GetStream();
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

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var request = await reader.ReadLineAsync(cancellationToken);
                if (request is null)
                {
                    break;
                }

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] RX {remote} | {request}");

                if (responseDelay > TimeSpan.Zero)
                {
                    await Task.Delay(responseDelay, cancellationToken);
                }

                var response = protocol.ParseRequest(request) switch
                {
                    LightRequestType.SetOn => SetAndRespond(state, true),
                    LightRequestType.SetOff => SetAndRespond(state, false),
                    LightRequestType.GetState => ToStateResponse(state.IsOn),
                    LightRequestType.Ping => "PONG",
                    _ => "ERR UNKNOWN_COMMAND"
                };

                await writer.WriteLineAsync(response.AsMemory(), cancellationToken);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] TX {remote} | {response}");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (IOException exception)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] ERROR {remote} | {exception.Message}");
        }
        finally
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] DISCONNECT {remote}");
        }
    }
}

static string SetAndRespond(LightStateStore state, bool isOn)
{
    state.IsOn = isOn;
    return ToStateResponse(isOn);
}

static string ToStateResponse(bool isOn) =>
    isOn ? "OK LIGHT ON" : "OK LIGHT OFF";

internal sealed class LightStateStore
{
    private int _isOn;

    public bool IsOn
    {
        get => Volatile.Read(ref _isOn) == 1;
        set => Interlocked.Exchange(ref _isOn, value ? 1 : 0);
    }
}

internal sealed record SimulatorOptions(
    IPAddress BindAddress,
    int Port,
    TimeSpan ResponseDelay)
{
    public static SimulatorOptions Parse(string[] arguments)
    {
        var bindAddress = IPAddress.Any;
        var port = 5000;
        var responseDelay = TimeSpan.Zero;

        for (var index = 0; index < arguments.Length; index++)
        {
            switch (arguments[index])
            {
                case "--ip" when index + 1 < arguments.Length:
                    if (!IPAddress.TryParse(arguments[++index], out bindAddress))
                    {
                        throw new ArgumentException("--ip 값이 올바른 IP 주소가 아닙니다.");
                    }
                    break;

                case "--port" when index + 1 < arguments.Length:
                    if (!int.TryParse(arguments[++index], out port) ||
                        port is < 1 or > 65535)
                    {
                        throw new ArgumentException("--port 값은 1~65535여야 합니다.");
                    }
                    break;

                case "--delay-ms" when index + 1 < arguments.Length:
                    if (!int.TryParse(arguments[++index], out var delayMilliseconds) ||
                        delayMilliseconds < 0)
                    {
                        throw new ArgumentException("--delay-ms 값은 0 이상의 정수여야 합니다.");
                    }
                    responseDelay = TimeSpan.FromMilliseconds(delayMilliseconds);
                    break;

                default:
                    throw new ArgumentException(
                        $"알 수 없는 인수입니다: {arguments[index]}");
            }
        }

        return new SimulatorOptions(bindAddress, port, responseDelay);
    }
}
