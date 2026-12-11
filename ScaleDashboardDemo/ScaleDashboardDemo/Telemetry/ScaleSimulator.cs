using System.Text;
using Microsoft.Extensions.Options;
using ScaleDashboardDemo.Hubs;

namespace ScaleDashboardDemo.Telemetry;

public sealed class ScaleSimulator(IOptions<TelemetryOptions> options, TelemetryStore store, TelemetryIngestion ingestion,
    DashboardUpdateService dashboard, TimeProvider clock) : BackgroundService
{
    private const decimal MaximumKg = 5525m;
    private const int MaximumPeople = 65;

    private sealed class Cabin(StationOptions station)
    {
        public StationOptions Station { get; } = station;
        public long Sequence { get; set; }
        public int People { get; set; }
        public decimal Kg { get; set; }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Simulation.Enabled)
            return;

        var cabins = options.Value.Stations.Select(station => new Cabin(station)).ToArray();
        var startedAt = clock.GetUtcNow();
        var boot = startedAt.ToUnixTimeMilliseconds();
        foreach (var cabin in cabins)
        {
            await ingestion.RetryDatabaseAsync(cabin.Station,
                () => ingestion.ProcessPendingAsync(cabin.Station, "Connected", stoppingToken), "Connected", stoppingToken);
            await IngestAsync(cabin, startedAt,
                FormattableString.Invariant($"S,{++cabin.Sequence},{boot},{SiteTimestamp(startedAt)},0,ScaleDashDemo,1"), stoppingToken);
        }

        using var boardingTick = new PeriodicTimer(TimeSpan.FromSeconds(2), clock);
        while (await boardingTick.WaitForNextTickAsync(stoppingToken))
        {
            var now = clock.GetUtcNow();
            foreach (var cabin in cabins)
                await BoardAsync(cabin, now, stoppingToken);
            dashboard.Invalidate();

            if (now - startedAt < TimeSpan.FromSeconds(options.Value.Simulation.CycleSeconds))
                continue;

            // Both cabin summaries carry the same recorded car end for this simulated cycle.
            foreach (var cabin in cabins)
            {
                var record = FormattableString.Invariant(
                    $"T,{++cabin.Sequence},{boot},{SiteTimestamp(now)},0,{SiteTimestamp(startedAt)},{cabin.People},{cabin.People},0,{cabin.People},{cabin.Kg:F1},{(cabin.Kg / MaximumKg * 100):F1},+0,0,0,0,{MaximumKg:F1},{MaximumPeople},0");
                await IngestAsync(cabin, now, record, stoppingToken);
                cabin.Kg = 0;
                cabin.People = 0;
            }

            startedAt = now;
        }
    }

    private async Task BoardAsync(Cabin cabin, DateTimeOffset at, CancellationToken ct)
    {
        var count = Random.Shared.Next(cabin.People == 0 ? 1 : 0, 3);
        for (var index = 0; index < count && cabin.People < MaximumPeople; index++)
        {
            var kg = Random.Shared.Next(450, 1161) / 10m;
            if (cabin.Kg + kg > MaximumKg)
                return;

            var eventId = Guid.NewGuid();
            await ingestion.RetryDatabaseAsync(cabin.Station,
                () => store.RecordSimulatedWeighmentAsync(eventId, cabin.Station.Id, at.UtcDateTime, kg, ct),
                "Connected", ct);
            cabin.People++;
            cabin.Kg += kg;
        }
    }

    private Task IngestAsync(Cabin cabin, DateTimeOffset receivedAt, string line, CancellationToken ct)
    {
        var arrivalId = Guid.NewGuid();
        var raw = Encoding.ASCII.GetBytes(line + "\r\n");
        return ingestion.RetryDatabaseAsync(cabin.Station, async () =>
        {
            await store.StoreRawAsync(arrivalId, cabin.Station, receivedAt.UtcDateTime, raw, ct);
            await ingestion.ProcessPendingAsync(cabin.Station, "Connected", ct);
        }, "Connected", ct);
    }

    private static string SiteTimestamp(DateTimeOffset instant) =>
        TelemetryOptions.SiteTime(instant.UtcDateTime).ToString("yyyy-MM-dd'T'HH:mm:ss");
}
