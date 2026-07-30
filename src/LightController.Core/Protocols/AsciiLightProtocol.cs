using LightController.Core.Models;

namespace LightController.Core.Protocols;

public sealed class AsciiLightProtocol : ILightProtocol
{
    public const string SetOnCommand = "SET LIGHT ON";
    public const string SetOffCommand = "SET LIGHT OFF";
    public const string GetStateCommand = "GET LIGHT";
    public const string PingCommand = "PING";

    public string CreateSetCommand(bool isOn) =>
        isOn ? SetOnCommand : SetOffCommand;

    public string CreateGetStateCommand() => GetStateCommand;

    public string CreatePingCommand() => PingCommand;

    public LightCommandResponse ParseResponse(string rawMessage)
    {
        var normalized = Normalize(rawMessage);

        return normalized switch
        {
            "OK LIGHT ON" => new(
                true,
                rawMessage,
                "라이트가 켜졌습니다.",
                true),
            "OK LIGHT OFF" => new(
                true,
                rawMessage,
                "라이트가 꺼졌습니다.",
                false),
            "PONG" => new(
                true,
                rawMessage,
                "컨트롤러가 응답했습니다."),
            _ when normalized.StartsWith("ERR ", StringComparison.Ordinal) => new(
                false,
                rawMessage,
                normalized[4..]),
            _ => new(
                false,
                rawMessage,
                "정의되지 않은 응답입니다.")
        };
    }

    public LightRequestType ParseRequest(string rawMessage) =>
        Normalize(rawMessage) switch
        {
            SetOnCommand => LightRequestType.SetOn,
            SetOffCommand => LightRequestType.SetOff,
            GetStateCommand => LightRequestType.GetState,
            PingCommand => LightRequestType.Ping,
            _ => LightRequestType.Unknown
        };

    private static string Normalize(string value) =>
        value.Trim().ToUpperInvariant();
}

