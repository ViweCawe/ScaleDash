CREATE TABLE dbo.ScaleWeighments (
    ReadingId bigint IDENTITY CONSTRAINT PK_ScaleWeighments PRIMARY KEY,
    EventId uniqueidentifier NOT NULL CONSTRAINT UQ_ScaleWeighments_Event UNIQUE,
    StationId nvarchar(5) NOT NULL CONSTRAINT CK_ScaleWeighments_Station CHECK (StationId IN (N'Top', N'Lower')),
    RecordedAtUtc datetime2(3) NOT NULL,
    Kg decimal(10,1) NOT NULL CONSTRAINT CK_ScaleWeighments_Kg CHECK (Kg > 0),
    IsSimulated bit NOT NULL
);
GO
CREATE INDEX IX_ScaleWeighments_Recorded
    ON dbo.ScaleWeighments (RecordedAtUtc DESC, ReadingId DESC) INCLUDE (StationId, Kg, IsSimulated);
