CREATE PROCEDURE dbo.ScaleWeighment_RecordSimulation
    @EventId uniqueidentifier,
    @StationId nvarchar(5),
    @RecordedAtUtc datetime2(3),
    @Kg decimal(10,1)
AS
BEGIN
    SET NOCOUNT ON;

    IF UPPER(DB_NAME()) <> N'SCALEDASHDEMO'
        THROW 50002, 'Simulated readings require the ScaleDashDemo database.', 1;

    INSERT dbo.ScaleWeighments (EventId, StationId, RecordedAtUtc, Kg, IsSimulated)
    SELECT @EventId, @StationId, @RecordedAtUtc, @Kg, 1
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.ScaleWeighments WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId
    );
END;
