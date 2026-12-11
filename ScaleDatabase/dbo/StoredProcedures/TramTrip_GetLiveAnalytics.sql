CREATE PROCEDURE dbo.TramTrip_GetLiveAnalytics
    @FirstHourUtc datetime2(0),
    @AsOfUtc datetime2(3),
    @StationId nvarchar(5)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TripId, StationId, EndAtUtc, People, Kg
    INTO #RecentTrips
    FROM dbo.TramTrips
    WHERE EndAtUtc >= @FirstHourUtc AND EndAtUtc <= @AsOfUtc;

    SELECT
        COUNT_BIG(*) AS TripCount,
        COALESCE(SUM(CONVERT(bigint, People)), 0) AS People,
        COALESCE(SUM(Kg), 0) AS Kg
    FROM #RecentTrips
    WHERE StationId = @StationId AND EndAtUtc >= DATEADD(hour, -1, @AsOfUtc);

    SELECT DATEDIFF(hour, @FirstHourUtc, EndAtUtc) AS HourOffset, COUNT_BIG(*) AS TripCount
    FROM #RecentTrips
    WHERE StationId = @StationId
    GROUP BY DATEDIFF(hour, @FirstHourUtc, EndAtUtc)
    ORDER BY HourOffset;

    WITH LatestCabinTrips AS (
        SELECT StationId, EndAtUtc, Kg,
            ROW_NUMBER() OVER (PARTITION BY StationId ORDER BY EndAtUtc DESC, TripId DESC) AS TripOrder
        FROM #RecentTrips
    )
    SELECT StationId, EndAtUtc, Kg
    FROM LatestCabinTrips
    WHERE TripOrder <= 12
    ORDER BY EndAtUtc, StationId, TripOrder DESC;
END;
