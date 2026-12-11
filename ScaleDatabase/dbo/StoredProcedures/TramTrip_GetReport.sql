CREATE PROCEDURE dbo.TramTrip_GetReport
    @FromUtc datetime2(0),
    @ToUtc datetime2(0),
    @StationId nvarchar(5) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT
            COUNT_BIG(*) AS TripCount,
            COALESCE(SUM(CONVERT(bigint, People)), 0) AS People,
            COALESCE(SUM(Kg), 0) AS Kg
        FROM dbo.TramTrips WITH (HOLDLOCK)
        WHERE EndAtUtc >= @FromUtc AND EndAtUtc < @ToUtc
            AND (@StationId IS NULL OR StationId = @StationId);

        SELECT TOP (200)
            TripId, IndicatorId, StationId, Boot, Sequence, StartAtUtc, EndAtUtc, ReceivedAtUtc,
            People, Kg, PercentUsed, MaxKg, MaxPeople, Partial
        FROM dbo.TramTrips WITH (HOLDLOCK)
        WHERE EndAtUtc >= @FromUtc AND EndAtUtc < @ToUtc
            AND (@StationId IS NULL OR StationId = @StationId)
        ORDER BY EndAtUtc DESC, TripId DESC;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
