using System.Net.Sockets;
using System.Text;
using LightController.Core.Abstractions;
using LightController.Core.Models;
using LightController.Core.Protocols;

namespace LightController.Core.Networking;

public sealed class TcpLightControllerClient : ILightControllerClient
{
    private readonly ILightProtocol _protocol;
    private readonly SemaphoreSlim _commandLock = new(1, 1);
    private TcpClient? _tcpClient;
    private NetworkStream? _stream;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private TimeSpan _commandTimeout = ConnectionSettings.Default.CommandTimeout;
    private bool _isDisposed;

    public TcpLightControllerClient(ILightProtocol protocol)
    {
        _protocol = protocol;
    }

    public bool IsConnected => _tcpClient is not null && _stream is not null;

    public async Task ConnectAsync(
        ConnectionSettings settings,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (IsConnected)
        {
            throw new InvalidOperationException("이미 컨트롤러에 연결되어 있습니다.");
        }

        var client = new TcpClient
        {
            NoDelay = true
        };
        client.Client.SetSocketOption(
            SocketOptionLevel.Socket,
            SocketOptionName.KeepAlive,
            true);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.ConnectTimeout);

        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, timeout.Token);

            _tcpClient = client;
            _stream = client.GetStream();
            _reader = new StreamReader(
                _stream,
                Encoding.ASCII,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);
            _writer = new StreamWriter(
                _stream,
                Encoding.ASCII,
                bufferSize: 1024,
                leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\r\n"
            };
            _commandTimeout = settings.CommandTimeout;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public Task<LightCommandResponse> SetLightAsync(
        bool isOn,
        CancellationToken cancellationToken = default) =>
        SendCommandAsync(_protocol.CreateSetCommand(isOn), cancellationToken);

    public Task<LightCommandResponse> GetLightStateAsync(
        CancellationToken cancellationToken = default) =>
        SendCommandAsync(_protocol.CreateGetStateCommand(), cancellationToken);

    public Task<LightCommandResponse> PingAsync(
        CancellationToken cancellationToken = default) =>
        SendCommandAsync(_protocol.CreatePingCommand(), cancellationToken);

    public Task DisconnectAsync()
    {
        CloseConnection();
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return ValueTask.CompletedTask;
        }

        _isDisposed = true;
        CloseConnection();
        _commandLock.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<LightCommandResponse> SendCommandAsync(
        string command,
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await _commandLock.WaitAsync(cancellationToken);

        try
        {
            var writer = _writer ??
                throw new InvalidOperationException("먼저 컨트롤러에 연결하세요.");
            var reader = _reader ??
                throw new InvalidOperationException("먼저 컨트롤러에 연결하세요.");

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_commandTimeout);

            await writer.WriteLineAsync(command.AsMemory(), timeout.Token);
            var rawResponse = await reader.ReadLineAsync(timeout.Token);

            if (rawResponse is null)
            {
                CloseConnection();
                throw new IOException("원격 컨트롤러가 연결을 종료했습니다.");
            }

            return _protocol.ParseResponse(rawResponse);
        }
        catch (IOException)
        {
            CloseConnection();
            throw;
        }
        catch (SocketException)
        {
            CloseConnection();
            throw;
        }
        catch (OperationCanceledException)
        {
            // A late response could be mistaken for the next command response.
            // Close the stream whenever a request is canceled or times out.
            CloseConnection();
            throw;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    private void CloseConnection()
    {
        _writer?.Dispose();
        _reader?.Dispose();
        _stream?.Dispose();
        _tcpClient?.Dispose();

        _writer = null;
        _reader = null;
        _stream = null;
        _tcpClient = null;
    }
}
