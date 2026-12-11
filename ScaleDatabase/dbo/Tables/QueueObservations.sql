CREATE TABLE dbo.QueueObservations (
    ObservationId bigint IDENTITY CONSTRAINT PK_QueueObservations PRIMARY KEY,
    StationId nvarchar(5) NOT NULL CONSTRAINT CK_QueueObservations_Station CHECK (StationId IN (N'Top', N'Lower')),
    ObservedAtUtc datetime2(3) NOT NULL,
    PeopleWaiting int NOT NULL CONSTRAINT CK_QueueObservations_Count CHECK (PeopleWaiting BETWEEN 0 AND 10000),
    ServiceRunning bit NOT NULL
);
GO
CREATE INDEX IX_QueueObservations_StationObserved
    ON dbo.QueueObservations (StationId, ObservedAtUtc DESC, ObservationId DESC)
    INCLUDE (PeopleWaiting, ServiceRunning);
