namespace ScaleDashboardDemo.Telemetry;

public sealed class TelemetryOptions
{
    public const int MaximumFrameBytes = 4096;
    public const int MaximumQueuePeople = 10000;
    public static readonly TimeZoneInfo SiteZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg");

    public SimulationOptions Simulation { get; init; } = new();
    public StationOptions[] Stations { get; init; } = [];
    public int MaximumDepartureIntervalMinutes { get; init; } = 30;
    public int QueueCountLifetimeMinutes { get; init; } = 5;

    public bool IsValid() =>
        Stations.Length == 2 &&
        Stations.Select(station => station.Id).ToHashSet(StringComparer.Ordinal).SetEquals(["Top", "Lower"]) &&
        Stations.Select(station => station.IndicatorId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 2 &&
        Stations.All(station => station.Id is "Top" or "Lower" && station.Name.Length is > 0 and <= 100 &&
            station.IndicatorId.Length is > 0 and <= 80 &&
            (station.Host.Length == 0 || Uri.CheckHostName(station.Host) != UriHostNameType.Unknown) &&
            station.Port is >= 1 and <= 65535) &&
        Stations.Where(station => station.Host.Length > 0)
            .Select(station => (station.Host.ToUpperInvariant(), station.Port)).Distinct().Count() ==
        Stations.Count(station => station.Host.Length > 0) &&
        MaximumDepartureIntervalMinutes is >= 1 and <= 180 &&
        QueueCountLifetimeMinutes is >= 1 and <= 60 &&
        Simulation.CycleSeconds is >= 6 and <= 60 &&
        (!Simulation.Enabled || Stations.All(station => station.Host.Length == 0));

    public static DateTime SiteTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), SiteZone);

    public static DateTime UtcTime(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), SiteZone);
}

public sealed class StationOptions
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string IndicatorId { get; init; } = "";
    public string Host { get; init; } = "";
    public int Port { get; init; } = 5;
}

public sealed class SimulationOptions
{
    public bool Enabled { get; init; }
    public int CycleSeconds { get; init; } = 20;
}
