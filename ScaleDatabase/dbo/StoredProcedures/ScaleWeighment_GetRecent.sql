CREATE PROCEDURE dbo.ScaleWeighment_GetRecent
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (20) ReadingId, StationId, RecordedAtUtc, Kg, IsSimulated
    FROM dbo.ScaleWeighments
    ORDER BY RecordedAtUtc DESC, ReadingId DESC;
END;
