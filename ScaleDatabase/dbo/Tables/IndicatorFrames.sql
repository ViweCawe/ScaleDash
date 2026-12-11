CREATE TABLE dbo.IndicatorFrames (
    FrameId bigint IDENTITY CONSTRAINT PK_IndicatorFrames PRIMARY KEY,
    ArrivalId uniqueidentifier NOT NULL CONSTRAINT UQ_IndicatorFrames_Arrival UNIQUE,
    IndicatorId nvarchar(80) NOT NULL,
    StationId nvarchar(5) NOT NULL CONSTRAINT CK_IndicatorFrames_Station CHECK (StationId IN (N'Top', N'Lower')),
    ReceivedAtUtc datetime2(3) NOT NULL,
    RawBytes varbinary(4096) NOT NULL,
    Outcome nvarchar(16) NULL
);
GO
CREATE INDEX IX_IndicatorFrames_Pending
    ON dbo.IndicatorFrames (IndicatorId, FrameId) INCLUDE (Outcome) WHERE Outcome IS NULL;
