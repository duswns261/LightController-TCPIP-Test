using System.Collections.ObjectModel;
using System.IO;
using System.Net.Sockets;
using LightController.Core.Abstractions;
using LightController.Core.Models;
using LightController.Wpf.Infrastructure;
using LightController.Wpf.Models;

namespace LightController.Wpf.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ILightControllerClient _client;
    private string _host = ConnectionSettings.Default.Host;
    private string _portText = ConnectionSettings.Default.Port.ToString();
    private bool _isConnected;
    private bool _isBusy;
    private string _connectionStatus = "연결 안 됨";
    private string _lightStateText = "UNKNOWN";
    private string _lastResponse = "아직 수신한 응답이 없습니다.";

    public MainViewModel(ILightControllerClient client)
    {
        _client = client;

        ConnectCommand = new AsyncRelayCommand(
            ConnectAsync,
            () => !IsConnected && !IsBusy);
        DisconnectCommand = new AsyncRelayCommand(
            DisconnectAsync,
            () => IsConnected && !IsBusy);
        TurnOnCommand = new AsyncRelayCommand(
            () => SetLightAsync(true),
            () => IsConnected && !IsBusy);
        TurnOffCommand = new AsyncRelayCommand(
            () => SetLightAsync(false),
            () => IsConnected && !IsBusy);
        QueryStateCommand = new AsyncRelayCommand(
            QueryStateAsync,
            () => IsConnected && !IsBusy);
        PingCommand = new AsyncRelayCommand(
            PingAsync,
            () => IsConnected && !IsBusy);
        ClearLogCommand = new AsyncRelayCommand(
            ClearLogAsync,
            () => !IsBusy && Logs.Count > 0);
    }

    public string Host
    {
        get => _host;
        set => SetProperty(ref _host, value);
    }

    public string PortText
    {
        get => _portText;
        set => SetProperty(ref _portText, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (SetProperty(ref _isConnected, value))
            {
                OnPropertyChanged(nameof(CanEditEndpoint));
                NotifyCommands();
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanEditEndpoint));
                NotifyCommands();
            }
        }
    }

    public bool CanEditEndpoint => !IsConnected && !IsBusy;

    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    public string LightStateText
    {
        get => _lightStateText;
        private set => SetProperty(ref _lightStateText, value);
    }

    public string LastResponse
    {
        get => _lastResponse;
        private set => SetProperty(ref _lastResponse, value);
    }

    public ObservableCollection<CommunicationLogItem> Logs { get; } = [];

    public AsyncRelayCommand ConnectCommand { get; }

    public AsyncRelayCommand DisconnectCommand { get; }

    public AsyncRelayCommand TurnOnCommand { get; }

    public AsyncRelayCommand TurnOffCommand { get; }

    public AsyncRelayCommand QueryStateCommand { get; }

    public AsyncRelayCommand PingCommand { get; }

    public AsyncRelayCommand ClearLogCommand { get; }

    private async Task ConnectAsync()
    {
        if (!ConnectionSettings.TryCreate(
                Host,
                PortText,
                out var settings,
                out var validationError))
        {
            LastResponse = validationError;
            AddLog("ERROR", validationError);
            return;
        }

        IsBusy = true;
        ConnectionStatus = "연결 중...";
        AddLog("INFO", $"CONNECT {settings!.Host}:{settings.Port}");

        try
        {
            await _client.ConnectAsync(settings);
            IsConnected = true;
            ConnectionStatus = $"연결됨 · {settings.Host}:{settings.Port}";
            LastResponse = "TCP 연결에 성공했습니다.";
            AddLog("INFO", "CONNECTED");

            await QueryStateCoreAsync();
        }
        catch (OperationCanceledException)
        {
            HandleConnectionFailure("연결 시간이 초과되었습니다.");
        }
        catch (SocketException exception)
        {
            HandleConnectionFailure($"소켓 연결 실패: {exception.SocketErrorCode}");
        }
        catch (Exception exception) when (
            exception is IOException or InvalidOperationException)
        {
            HandleConnectionFailure(exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DisconnectAsync()
    {
        IsBusy = true;

        try
        {
            await _client.DisconnectAsync();
            AddLog("INFO", "DISCONNECTED");
            LastResponse = "연결을 종료했습니다.";
        }
        finally
        {
            IsConnected = false;
            ConnectionStatus = "연결 안 됨";
            LightStateText = "UNKNOWN";
            IsBusy = false;
        }
    }

    private Task SetLightAsync(bool isOn) =>
        ExecuteCommandAsync(
            isOn ? "SET LIGHT ON" : "SET LIGHT OFF",
            () => _client.SetLightAsync(isOn));

    private Task QueryStateAsync() =>
        ExecuteCommandAsync("GET LIGHT", () => _client.GetLightStateAsync());

    private Task PingAsync() =>
        ExecuteCommandAsync("PING", () => _client.PingAsync());

    private async Task QueryStateCoreAsync()
    {
        AddLog("TX", "GET LIGHT");
        var response = await _client.GetLightStateAsync();
        ApplyResponse(response);
    }

    private async Task ExecuteCommandAsync(
        string commandText,
        Func<Task<LightCommandResponse>> operation)
    {
        IsBusy = true;
        AddLog("TX", commandText);

        try
        {
            var response = await operation();
            ApplyResponse(response);
        }
        catch (OperationCanceledException)
        {
            await HandleCommunicationFailureAsync("명령 응답 시간이 초과되었습니다.");
        }
        catch (SocketException exception)
        {
            await HandleCommunicationFailureAsync(
                $"통신 오류: {exception.SocketErrorCode}");
        }
        catch (Exception exception) when (
            exception is IOException or InvalidOperationException)
        {
            await HandleCommunicationFailureAsync(exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task ClearLogAsync()
    {
        Logs.Clear();
        NotifyCommands();
        return Task.CompletedTask;
    }

    private void ApplyResponse(LightCommandResponse response)
    {
        AddLog("RX", response.RawMessage);
        LastResponse = response.DisplayMessage;

        if (response.IsLightOn.HasValue)
        {
            LightStateText = response.IsLightOn.Value ? "ON" : "OFF";
        }
    }

    private void HandleConnectionFailure(string message)
    {
        IsConnected = false;
        ConnectionStatus = "연결 실패";
        LastResponse = message;
        AddLog("ERROR", message);
    }

    private async Task HandleCommunicationFailureAsync(string message)
    {
        await _client.DisconnectAsync();
        IsConnected = false;
        ConnectionStatus = "통신 끊김";
        LightStateText = "UNKNOWN";
        LastResponse = message;
        AddLog("ERROR", message);
    }

    private void AddLog(string direction, string message)
    {
        Logs.Add(new CommunicationLogItem(DateTime.Now, direction, message));
        NotifyCommands();
    }

    private void NotifyCommands()
    {
        ConnectCommand?.RaiseCanExecuteChanged();
        DisconnectCommand?.RaiseCanExecuteChanged();
        TurnOnCommand?.RaiseCanExecuteChanged();
        TurnOffCommand?.RaiseCanExecuteChanged();
        QueryStateCommand?.RaiseCanExecuteChanged();
        PingCommand?.RaiseCanExecuteChanged();
        ClearLogCommand?.RaiseCanExecuteChanged();
    }
}
