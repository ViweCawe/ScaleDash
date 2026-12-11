using Microsoft.Data.SqlClient;
using ScaleDashboardDemo.Hubs;

namespace ScaleDashboardDemo.Telemetry;

public sealed class TelemetryIngestion(TelemetryStore store, DashboardUpdateService dashboard,
    ILogger<TelemetryIngestion> logger)
{
    public async Task ProcessPendingAsync(StationOptions station, string state, CancellationToken ct)
    {
        while (await store.GetPendingAsync(station.IndicatorId, ct) is { } pending)
        {
            var parsed = StatisticsFrame.Parse(pending.RawBytes);
            var outcome = await store.ProcessAsync(station, pending, parsed, ct);
            if (outcome.BootChanged)
                logger.LogInformation("{Station} indicator boot identifier changed to {Boot}", station.Id, parsed.Header?.Boot);
            if (outcome.MissingBefore > 0)
                logger.LogWarning("{Station} missed {Count} sequence number(s) before record {Sequence}",
                    station.Id, outcome.MissingBefore, parsed.Header?.Sequence);
            if (outcome.Outcome is "Malformed" or "UnknownType")
                logger.LogWarning("{Station} frame {FrameId} marked {Outcome}", station.Id, pending.FrameId, outcome.Outcome);
            if (outcome.Outcome is "Startup" or "Trip")
                dashboard.Set(station.Id, state, pending.ReceivedAtUtc, forceRefresh: outcome.Outcome == "Trip");
        }
    }

    public async Task RetryDatabaseAsync(StationOptions station, Func<Task> operation, string resumeState,
        CancellationToken ct)
    {
        while (true)
        {
            try
            {
                await operation();
                dashboard.Set(station.Id, resumeState);
                return;
            }
            catch (SqlException ex) when (!ct.IsCancellationRequested)
            {
                dashboard.Set(station.Id, "Database unavailable");
                logger.LogWarning("SQL error {Number} for {Station}. Retrying in five seconds", ex.Number, station.Id);
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }
}
