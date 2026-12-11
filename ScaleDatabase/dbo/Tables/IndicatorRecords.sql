CREATE TABLE dbo.IndicatorRecords (
    IndicatorId nvarchar(80) NOT NULL,
    Boot bigint NOT NULL,
    Sequence bigint NOT NULL CONSTRAINT CK_IndicatorRecords_Sequence CHECK (Sequence > 0),
    FrameId bigint NOT NULL CONSTRAINT UQ_IndicatorRecords_Frame UNIQUE
        CONSTRAINT FK_IndicatorRecords_Frame REFERENCES dbo.IndicatorFrames (FrameId),
    Kind nvarchar(32) NOT NULL,
    DeviceAtUtc datetime2(0) NOT NULL,
    Outcome nvarchar(16) NOT NULL,
    MissingBefore bigint NOT NULL,
    SettingsVersion nvarchar(256) NULL,
    ActiveScales int NULL,
    CONSTRAINT PK_IndicatorRecords PRIMARY KEY (IndicatorId, Boot, Sequence)
);
GO
CREATE INDEX IX_IndicatorRecords_LastFrame ON dbo.IndicatorRecords (IndicatorId, FrameId DESC) INCLUDE (Boot);
