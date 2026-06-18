namespace SuperMTP.Engine;

/// <summary>
/// Represents a discovered MTP/WPD portable device.
/// </summary>
public sealed class DeviceInfo
{
    public required string DeviceId   { get; init; }
    public required string FriendlyName { get; init; }
    public required string Manufacturer { get; init; }
    public required string Description  { get; init; }

    public override string ToString() => FriendlyName;
}
