using System.Collections.Concurrent;

namespace ScaleDashboardDemo.Hubs;

public sealed record FeedStatus(string State, DateTime? LastAcceptedUtc = null);

public sealed class DashboardUpdateService
{
    private readonly ConcurrentDictionary<string, FeedStatus> feeds = new();
    public event Action? Changed;

    public FeedStatus Get(string stationId) => feeds.GetValueOrDefault(stationId) ?? new FeedStatus("Not configured");

    public void Set(string stationId, string state, DateTime? acceptedAt = null, bool forceRefresh = false)
    {
        var previous = Get(stationId);
        var next = new FeedStatus(state, acceptedAt ?? previous.LastAcceptedUtc);
        if (previous == next && !forceRefresh)
            return;
        feeds[stationId] = next;
        Invalidate();
    }

    public void Invalidate() => Changed?.Invoke();
}
