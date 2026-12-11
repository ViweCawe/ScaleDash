using System.Net.Sockets;
using Microsoft.Extensions.Options;
using ScaleDashboardDemo.Hubs;

namespace ScaleDashboardDemo.Telemetry;

public sealed class ScaleTcpWorker(IOptions<TelemetryOptions> options, TelemetryStore store,
    DashboardUpdateService dashboard, TelemetryIngestion ingestion, TimeProvider clock, ILogger<ScaleTcpWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(options.Value.Stations.Where(station => station.Host.Length > 0)
            .Select(station => CollectAsync(station, stoppingToken)));

    private async Task CollectAsync(StationOptions station, CancellationToken ct)
    {
        if (!store.IsConfigured)
        {
            dashboard.Set(station.Id, "Database not configured");
            return;
        }

        var reconnectSeconds = 1;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await ingestion.RetryDatabaseAsync(station, () => ingestion.ProcessPendingAsync(station, "Connecting", ct),
                        "Connecting", ct);

                    using var client = new TcpClient();
                    client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                    try
                    {
                        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 30);
                        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 10);
                    }
                    catch (SocketException ex)
                    {
                        logger.LogDebug(ex, "Using OS keepalive defaults for {Station}", station.Id);
                    }

                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(5));
                        await client.ConnectAsync(station.Host, station.Port, timeout.Token);
                    }
                    dashboard.Set(station.Id, "Connected");
                    await ReadFramesAsync(station, client.GetStream(), () => reconnectSeconds = 1, ct);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested &&
                    ex is IOException or SocketException or OperationCanceledException)
                {
                    dashboard.Set(station.Id, "Reconnecting");
                    logger.LogWarning(ex, "{Station} feed disconnected. Reconnecting in {Delay} seconds",
                        station.Id, reconnectSeconds);
                    await Task.Delay(TimeSpan.FromSeconds(reconnectSeconds), ct);
                    reconnectSeconds = Math.Min(reconnectSeconds * 2, 30);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
    }

    private async Task ReadFramesAsync(StationOptions station, NetworkStream stream, Action onRecord, CancellationToken ct)
    {
        var frame = new CrlfBuffer();
        var buffer = new byte[4096];
        while (true)
        {
            var count = await stream.ReadAsync(buffer, ct);
            if (count == 0)
                throw new IOException("The indicator closed its TCP stream.");

            var receivedAt = clock.GetUtcNow().UtcDateTime;
            for (var i = 0; i < count; i++)
            {
                if (!frame.Push(buffer[i], out var raw))
                    continue;
                if (raw is null)
                {
                    logger.LogWarning("{Station} exceeded the {Limit}-byte frame limit", station.Id,
                        TelemetryOptions.MaximumFrameBytes);
                    continue;
                }

                var arrivalId = Guid.NewGuid();
                await ingestion.RetryDatabaseAsync(station, async () =>
                {
                    await store.StoreRawAsync(arrivalId, station, receivedAt, raw, ct);
                    await ingestion.ProcessPendingAsync(station, "Connected", ct);
                }, "Connected", ct);
                onRecord();
            }
        }
    }

}
