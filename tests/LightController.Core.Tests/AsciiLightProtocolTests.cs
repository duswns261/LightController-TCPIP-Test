using LightController.Core.Protocols;

namespace LightController.Core.Tests;

public sealed class AsciiLightProtocolTests
{
    private readonly AsciiLightProtocol _protocol = new();

    [Theory]
    [InlineData(true, "SET LIGHT ON")]
    [InlineData(false, "SET LIGHT OFF")]
    public void CreateSetCommand_ReturnsExpectedCommand(
        bool isOn,
        string expected)
    {
        var actual = _protocol.CreateSetCommand(isOn);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("SET LIGHT ON", LightRequestType.SetOn)]
    [InlineData(" set light off ", LightRequestType.SetOff)]
    [InlineData("GET LIGHT", LightRequestType.GetState)]
    [InlineData("ping", LightRequestType.Ping)]
    [InlineData("INVALID", LightRequestType.Unknown)]
    public void ParseRequest_ReturnsExpectedRequest(
        string raw,
        LightRequestType expected)
    {
        var actual = _protocol.ParseRequest(raw);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("OK LIGHT ON", true)]
    [InlineData("OK LIGHT OFF", false)]
    public void ParseResponse_ParsesLightState(string raw, bool expectedState)
    {
        var response = _protocol.ParseResponse(raw);

        Assert.True(response.IsSuccess);
        Assert.Equal(expectedState, response.IsLightOn);
    }

    [Fact]
    public void ParseResponse_MapsControllerError()
    {
        var response = _protocol.ParseResponse("ERR INTERLOCK_ACTIVE");

        Assert.False(response.IsSuccess);
        Assert.Equal("INTERLOCK_ACTIVE", response.DisplayMessage);
    }
}

