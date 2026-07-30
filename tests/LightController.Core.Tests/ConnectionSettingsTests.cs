using LightController.Core.Models;

namespace LightController.Core.Tests;

public sealed class ConnectionSettingsTests
{
    [Fact]
    public void TryCreate_WithValidEndpoint_ReturnsSettings()
    {
        var success = ConnectionSettings.TryCreate(
            "192.168.0.200",
            "5000",
            out var settings,
            out var errorMessage);

        Assert.True(success);
        Assert.NotNull(settings);
        Assert.Equal("192.168.0.200", settings.Host);
        Assert.Equal(5000, settings.Port);
        Assert.Empty(errorMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("not-a-number")]
    public void TryCreate_WithInvalidPort_ReturnsError(string port)
    {
        var success = ConnectionSettings.TryCreate(
            "127.0.0.1",
            port,
            out var settings,
            out var errorMessage);

        Assert.False(success);
        Assert.Null(settings);
        Assert.NotEmpty(errorMessage);
    }
}

