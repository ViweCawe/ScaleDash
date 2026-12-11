CREATE PROCEDURE dbo.QueueObservation_GetLatest
    @StationId nvarchar(5)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) ObservedAtUtc, PeopleWaiting, ServiceRunning
    FROM dbo.QueueObservations
    WHERE StationId = @StationId
    ORDER BY ObservedAtUtc DESC, ObservationId DESC;
END;
