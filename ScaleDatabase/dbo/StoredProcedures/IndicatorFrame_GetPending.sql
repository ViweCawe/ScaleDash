CREATE PROCEDURE dbo.IndicatorFrame_GetPending
    @IndicatorId nvarchar(80)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) FrameId, ReceivedAtUtc, RawBytes
    FROM dbo.IndicatorFrames
    WHERE IndicatorId = @IndicatorId AND Outcome IS NULL
    ORDER BY FrameId;
END;
