namespace XAMLViber.Protocol.Dto;

public sealed record SessionInfo(
    string SessionId,
    string? ProjectName,
    string? TargetFramework,
    DeviceInfo Device,
    SessionState State,
    DateTimeOffset StartedAt);

public enum SessionState
{
    Starting,
    Running,
    Paused,
    Stopped,
    Faulted,
}
