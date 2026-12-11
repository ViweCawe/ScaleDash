CREATE PROCEDURE dbo.QueueObservation_Record
    @StationId nvarchar(5),
    @ObservedAtUtc datetime2(3),
    @PeopleWaiting int,
    @ServiceRunning bit
AS
BEGIN
    SET NOCOUNT ON;

    INSERT dbo.QueueObservations (StationId, ObservedAtUtc, PeopleWaiting, ServiceRunning)
    VALUES (@StationId, @ObservedAtUtc, @PeopleWaiting, @ServiceRunning);
END;
