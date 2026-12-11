CREATE PROCEDURE dbo.TramTrip_GetRecent
    @StationId nvarchar(5)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (24)
        TripId, IndicatorId, StationId, Boot, Sequence, StartAtUtc, EndAtUtc, ReceivedAtUtc,
        People, Kg, PercentUsed, MaxKg, MaxPeople, Partial
    FROM dbo.TramTrips
    WHERE StationId = @StationId
    ORDER BY EndAtUtc DESC, TripId DESC;
END;
