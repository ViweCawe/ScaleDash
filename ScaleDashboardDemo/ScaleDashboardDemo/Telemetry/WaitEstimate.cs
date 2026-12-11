using ScaleDashboardDemo.Hubs;

namespace ScaleDashboardDemo.Telemetry;

public sealed record WaitEstimate(double? TypicalIntervalMinutes, string Status, int? MinimumMinutes = null,
    int? MaximumMinutes = null)
{
    public static WaitEstimate Calculate(IReadOnlyList<TripRow> trips, QueueObservation? queue, FeedStatus feed,
        StationOptions station, TelemetryOptions options, DateTime now)
    {
        var maximumInterval = TimeSpan.FromMinutes(options.MaximumDepartureIntervalMinutes);
        var recent = trips.Where(trip => trip.IndicatorId.Equals(station.IndicatorId, StringComparison.OrdinalIgnoreCase) &&
            trip.EndAtUtc <= now && now - trip.EndAtUtc <= TimeSpan.FromHours(2)).ToArray();
        var intervals = new List<double>();
        var served = new List<int>();
        for (var i = 1; i < recent.Length; i++)
        {
            var newer = recent[i - 1];
            var older = recent[i];
            var interval = newer.EndAtUtc - older.EndAtUtc;
            if (newer.Boot != older.Boot || newer.Sequence - older.Sequence != 1 ||
                interval <= TimeSpan.Zero || interval > maximumInterval)
                continue;

            intervals.Add(interval.TotalMinutes);
            served.Add(Math.Clamp(newer.People, 0, newer.MaxPeople));
        }
        intervals.Sort();
        served.Sort();
        var enoughHistory = intervals.Count >= 3;
        double? typicalInterval = enoughHistory
            ? (intervals[(intervals.Count - 1) / 2] + intervals[intervals.Count / 2]) / 2
            : null;

        if (queue is { ServiceRunning: false })
            return new(typicalInterval, "Service paused");
        if (feed.State != "Connected" || recent.Length == 0 || now - recent[0].EndAtUtc > maximumInterval)
            return new(typicalInterval, "Waiting for a recent connected feed");
        if (queue is null || queue.ObservedAtUtc > now ||
            now - queue.ObservedAtUtc > TimeSpan.FromMinutes(options.QueueCountLifetimeMinutes))
            return new(typicalInterval, "A fresh queue count is needed");
        if (!enoughHistory || served[served.Count / 4] == 0)
            return new(typicalInterval, "Insufficient recent boarding data");

        var fastInterval = intervals[intervals.Count / 4];
        var slowInterval = intervals[(intervals.Count - 1) * 3 / 4];
        var highThroughput = served[(served.Count - 1) * 3 / 4];
        var lowThroughput = served[served.Count / 4];
        var elapsed = (now - recent[0].EndAtUtc).TotalMinutes;
        if (elapsed > slowInterval)
            return new(typicalInterval, "Awaiting the next car record");

        double Estimate(double interval, int throughput) =>
            Math.Max(0, interval - elapsed) + (Math.Ceiling((queue.PeopleWaiting + 1d) / throughput) - 1) * interval;

        return new(typicalInterval, "Estimated",
            (int)Math.Floor(Estimate(fastInterval, highThroughput)),
            (int)Math.Ceiling(Estimate(slowInterval, lowThroughput)));
    }
}
