using LightController.Core.Models;

namespace LightController.Core.Abstractions;

public interface ILightControllerClient : IAsyncDisposable
{
    bool IsConnected { get; }

    Task ConnectAsync(ConnectionSettings settings, CancellationToken cancellationToken = default);

    Task DisconnectAsync();

    Task<LightCommandResponse> SetLightAsync(
        bool isOn,
        CancellationToken cancellationToken = default);

    Task<LightCommandResponse> GetLightStateAsync(
        CancellationToken cancellationToken = default);

    Task<LightCommandResponse> PingAsync(
        CancellationToken cancellationToken = default);
}

