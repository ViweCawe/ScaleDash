using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace ScaleDashboardDemo.Telemetry;

public sealed record PendingFrame(long FrameId, DateTime ReceivedAtUtc, byte[] RawBytes);
public sealed record ImportOutcome(string Outcome, long MissingBefore, bool BootChanged);
public sealed record TripRow(long TripId, string IndicatorId, string StationId, long Boot, long Sequence,
    DateTime StartAtUtc, DateTime EndAtUtc, DateTime ReceivedAtUtc, int People, decimal Kg, decimal PercentUsed,
    decimal MaxKg, int MaxPeople, bool Partial);
public sealed record QueueObservation(DateTime ObservedAtUtc, int PeopleWaiting, bool ServiceRunning);
public sealed record TripTotals(long TripCount, long People, decimal Kg);
public sealed record TripReport(TripTotals Totals, IReadOnlyList<TripRow> Rows);
public sealed record HourlyTripCount(int HourOffset, long TripCount);
public sealed record ScaleWeighment(long ReadingId, string StationId, DateTime RecordedAtUtc, decimal Kg, bool IsSimulated);
public sealed record TripChartPoint(string StationId, DateTime EndAtUtc, decimal Kg);
public sealed record LiveTripAnalytics(DateTime FirstHourUtc, TripTotals LastHour, IReadOnlyList<HourlyTripCount> Hours,
    IReadOnlyList<TripChartPoint> Trips)
{
    public const int DisplayHours = 8;
}

public sealed class TelemetryStore(IConfiguration configuration)
{
    private readonly string? connectionString = configuration.GetConnectionString("ScaleDatabase");

    public bool IsConfigured => !string.IsNullOrWhiteSpace(connectionString);

    public bool IsSimulationDatabase => IsConfigured &&
        new SqlConnectionStringBuilder(connectionString).InitialCatalog.Equals("ScaleDashDemo", StringComparison.OrdinalIgnoreCase);

    private async Task<SqlConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(ct);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task StoreRawAsync(Guid arrivalId, StationOptions station, DateTime receivedAtUtc,
        byte[] rawBytes, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        await connection.ExecuteAsync(Procedure("dbo.IndicatorFrame_Store",
            new { arrivalId, station.IndicatorId, StationId = station.Id, receivedAtUtc, rawBytes }, ct));
    }

    public async Task<PendingFrame?> GetPendingAsync(string indicatorId, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<PendingFrame>(
            Procedure("dbo.IndicatorFrame_GetPending", new { indicatorId }, ct));
    }

    public async Task<ImportOutcome> ProcessAsync(StationOptions station, PendingFrame pending,
        StatisticsFrame parsed, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        var header = parsed.Header;
        var trip = parsed.Trip;
        return await connection.QuerySingleAsync<ImportOutcome>(Procedure("dbo.IndicatorFrame_Process", new
        {
            pending.FrameId, station.IndicatorId, parsed.Outcome, Boot = header?.Boot,
            Sequence = header?.Sequence, DeviceAtUtc = header?.DeviceAtUtc, Kind = header?.Kind,
            parsed.SettingsVersion, parsed.ActiveScales, StartAtUtc = trip?.StartAtUtc,
            Groups = trip?.Groups, GroupsA = trip?.GroupsA, GroupsB = trip?.GroupsB, People = trip?.People,
            Kg = trip?.Kg, PercentUsed = trip?.PercentUsed, ManualNet = trip?.ManualNet, Undos = trip?.Undos,
            Lost = trip?.Lost, Discarded = trip?.Discarded, MaxKg = trip?.MaxKg, MaxPeople = trip?.MaxPeople,
            Partial = trip?.Partial
        }, ct));
    }

    public async Task<IReadOnlyList<TripRow>> RecentAsync(string stationId, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        return (await connection.QueryAsync<TripRow>(
            Procedure("dbo.TramTrip_GetRecent", new { stationId }, ct))).AsList();
    }

    public async Task<TripReport> ReportAsync(DateTime fromUtc, DateTime toUtc, string? stationId, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        using var query = await connection.QueryMultipleAsync(
            Procedure("dbo.TramTrip_GetReport", new { fromUtc, toUtc, stationId }, ct));
        var totals = await query.ReadSingleAsync<TripTotals>();
        var rows = (await query.ReadAsync<TripRow>()).AsList();
        return new(totals, rows);
    }

    public async Task<LiveTripAnalytics> LiveAnalyticsAsync(DateTime asOfUtc, string stationId, CancellationToken ct)
    {
        var local = TelemetryOptions.SiteTime(asOfUtc);
        var localHour = local.Date.AddHours(local.Hour);
        var firstHourUtc = TelemetryOptions.UtcTime(localHour.AddHours(1 - LiveTripAnalytics.DisplayHours));

        await using var connection = await OpenAsync(ct);
        using var query = await connection.QueryMultipleAsync(
            Procedure("dbo.TramTrip_GetLiveAnalytics", new { firstHourUtc, asOfUtc, stationId }, ct));
        var totals = await query.ReadSingleAsync<TripTotals>();
        var hours = (await query.ReadAsync<HourlyTripCount>()).AsList();
        var trips = (await query.ReadAsync<TripChartPoint>()).AsList();
        return new(firstHourUtc, totals, hours, trips);
    }

    public async Task<QueueObservation?> LatestQueueAsync(string stationId, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<QueueObservation>(
            Procedure("dbo.QueueObservation_GetLatest", new { stationId }, ct));
    }

    public async Task RecordQueueAsync(string stationId, DateTime observedAtUtc, int peopleWaiting,
        bool serviceRunning, CancellationToken ct)
    {
        if (stationId is not ("Top" or "Lower") || peopleWaiting is < 0 or > TelemetryOptions.MaximumQueuePeople)
            throw new ArgumentOutOfRangeException(nameof(peopleWaiting));

        await using var connection = await OpenAsync(ct);
        await connection.ExecuteAsync(Procedure("dbo.QueueObservation_Record",
            new { stationId, observedAtUtc, peopleWaiting, serviceRunning }, ct));
    }

    public async Task RecordSimulatedWeighmentAsync(Guid eventId, string stationId, DateTime recordedAtUtc,
        decimal kg, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        await connection.ExecuteAsync(Procedure("dbo.ScaleWeighment_RecordSimulation",
            new { eventId, stationId, recordedAtUtc, kg }, ct));
    }

    public async Task<IReadOnlyList<ScaleWeighment>> RecentWeighmentsAsync(CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        return (await connection.QueryAsync<ScaleWeighment>(
            Procedure("dbo.ScaleWeighment_GetRecent", new { }, ct))).AsList();
    }

    private static CommandDefinition Procedure(string name, object parameters, CancellationToken ct) =>
        new(name, parameters, commandType: CommandType.StoredProcedure, cancellationToken: ct);
}
