using System.Globalization;

namespace LightController.Core.Models;

public sealed record ConnectionSettings(
    string Host,
    int Port,
    TimeSpan ConnectTimeout,
    TimeSpan CommandTimeout)
{
    public static ConnectionSettings Default { get; } = new(
        "192.168.0.200",
        5000,
        TimeSpan.FromSeconds(3),
        TimeSpan.FromSeconds(2));

    public static bool TryCreate(
        string host,
        string portText,
        out ConnectionSettings? settings,
        out string errorMessage)
    {
        settings = null;

        if (string.IsNullOrWhiteSpace(host))
        {
            errorMessage = "IP 주소 또는 호스트 이름을 입력하세요.";
            return false;
        }

        if (!int.TryParse(
                portText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var port) ||
            port is < 1 or > 65535)
        {
            errorMessage = "포트는 1~65535 범위의 숫자여야 합니다.";
            return false;
        }

        settings = Default with
        {
            Host = host.Trim(),
            Port = port
        };
        errorMessage = string.Empty;
        return true;
    }
}

