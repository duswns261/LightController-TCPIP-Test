namespace LightController.Wpf.Models;

public sealed record CommunicationLogItem(
    DateTime Timestamp,
    string Direction,
    string Message)
{
    public string TimestampText => Timestamp.ToString("HH:mm:ss.fff");
}

