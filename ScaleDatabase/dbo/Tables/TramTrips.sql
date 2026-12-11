CREATE TABLE dbo.TramTrips (
    TripId bigint IDENTITY CONSTRAINT PK_TramTrips PRIMARY KEY,
    FrameId bigint NOT NULL CONSTRAINT UQ_TramTrips_Frame UNIQUE
        CONSTRAINT FK_TramTrips_Record REFERENCES dbo.IndicatorRecords (FrameId),
    IndicatorId nvarchar(80) NOT NULL,
    StationId nvarchar(5) NOT NULL CONSTRAINT CK_TramTrips_Station CHECK (StationId IN (N'Top', N'Lower')),
    Boot bigint NOT NULL,
    Sequence bigint NOT NULL,
    StartAtUtc datetime2(0) NOT NULL,
    EndAtUtc datetime2(0) NOT NULL,
    ReceivedAtUtc datetime2(3) NOT NULL,
    [Groups] int NOT NULL,
    GroupsA int NOT NULL,
    GroupsB int NOT NULL,
    People int NOT NULL,
    Kg decimal(10,1) NOT NULL,
    PercentUsed decimal(10,1) NOT NULL,
    ManualNet int NOT NULL,
    Undos int NOT NULL,
    Lost int NOT NULL,
    Discarded int NOT NULL,
    MaxKg decimal(10,1) NOT NULL CONSTRAINT CK_TramTrips_MaxKg CHECK (MaxKg > 0),
    MaxPeople int NOT NULL CONSTRAINT CK_TramTrips_MaxPeople CHECK (MaxPeople > 0),
    Partial bit NOT NULL
);
GO
CREATE INDEX IX_TramTrips_StationEnd ON dbo.TramTrips (StationId, EndAtUtc DESC, TripId DESC);
GO
CREATE INDEX IX_TramTrips_End ON dbo.TramTrips (EndAtUtc DESC, TripId DESC)
    INCLUDE (StationId, People, Kg);
