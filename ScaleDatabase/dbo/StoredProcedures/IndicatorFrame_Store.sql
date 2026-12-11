CREATE PROCEDURE dbo.IndicatorFrame_Store
    @ArrivalId uniqueidentifier,
    @IndicatorId nvarchar(80),
    @StationId nvarchar(5),
    @ReceivedAtUtc datetime2(3),
    @RawBytes varbinary(4096)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT dbo.IndicatorFrames (ArrivalId, IndicatorId, StationId, ReceivedAtUtc, RawBytes)
    SELECT @ArrivalId, @IndicatorId, @StationId, @ReceivedAtUtc, @RawBytes
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.IndicatorFrames WITH (UPDLOCK, HOLDLOCK) WHERE ArrivalId = @ArrivalId
    );
END;
