namespace LightController.Core.Models;

public sealed record LightCommandResponse(
    bool IsSuccess,
    string RawMessage,
    string DisplayMessage,
    bool? IsLightOn = null);

