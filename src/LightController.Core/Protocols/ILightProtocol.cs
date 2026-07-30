using LightController.Core.Models;

namespace LightController.Core.Protocols;

public interface ILightProtocol
{
    string CreateSetCommand(bool isOn);

    string CreateGetStateCommand();

    string CreatePingCommand();

    LightCommandResponse ParseResponse(string rawMessage);

    LightRequestType ParseRequest(string rawMessage);
}

