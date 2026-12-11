CREATE PROCEDURE dbo.IndicatorFrame_Process
    @FrameId bigint,
    @IndicatorId nvarchar(80),
    @Outcome nvarchar(16),
    @Boot bigint = NULL,
    @Sequence bigint = NULL,
    @DeviceAtUtc datetime2(0) = NULL,
    @Kind nvarchar(32) = NULL,
    @SettingsVersion nvarchar(256) = NULL,
    @ActiveScales int = NULL,
    @StartAtUtc datetime2(0) = NULL,
    @Groups int = NULL,
    @GroupsA int = NULL,
    @GroupsB int = NULL,
    @People int = NULL,
    @Kg decimal(10,1) = NULL,
    @PercentUsed decimal(10,1) = NULL,
    @ManualNet int = NULL,
    @Undos int = NULL,
    @Lost int = NULL,
    @Discarded int = NULL,
    @MaxKg decimal(10,1) = NULL,
    @MaxPeople int = NULL,
    @Partial bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Completed nvarchar(16), @StationId nvarchar(5), @ReceivedAtUtc datetime2(3);
    DECLARE @MissingBefore bigint = 0, @BootChanged bit = 0;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Completed = Outcome, @StationId = StationId, @ReceivedAtUtc = ReceivedAtUtc
        FROM dbo.IndicatorFrames WITH (UPDLOCK, HOLDLOCK)
        WHERE FrameId = @FrameId AND IndicatorId = @IndicatorId;

        IF @StationId IS NULL
            THROW 50001, 'Indicator frame was not found for this indicator.', 1;

        IF @Completed IS NOT NULL
            SET @Outcome = @Completed;
        ELSE
        BEGIN
            IF @Sequence IS NOT NULL
            BEGIN
                IF EXISTS (
                    SELECT 1 FROM dbo.IndicatorRecords WITH (UPDLOCK, HOLDLOCK)
                    WHERE IndicatorId = @IndicatorId AND Boot = @Boot AND Sequence = @Sequence
                )
                    SET @Outcome = N'Duplicate';
                ELSE
                BEGIN
                    DECLARE @LatestBoot bigint, @MaxSequence bigint;

                    SELECT TOP (1) @LatestBoot = Boot
                    FROM dbo.IndicatorRecords WHERE IndicatorId = @IndicatorId ORDER BY FrameId DESC;

                    SELECT @MaxSequence = COALESCE(MAX(Sequence), 0)
                    FROM dbo.IndicatorRecords WHERE IndicatorId = @IndicatorId AND Boot = @Boot;

                    IF @LatestBoot <> @Boot
                        SET @BootChanged = 1;
                    IF @Sequence > @MaxSequence
                        SET @MissingBefore = @Sequence - @MaxSequence - 1;

                    INSERT dbo.IndicatorRecords (
                        IndicatorId, Boot, Sequence, FrameId, Kind, DeviceAtUtc, Outcome,
                        MissingBefore, SettingsVersion, ActiveScales
                    )
                    VALUES (
                        @IndicatorId, @Boot, @Sequence, @FrameId, @Kind, @DeviceAtUtc, @Outcome,
                        @MissingBefore, @SettingsVersion, @ActiveScales
                    );

                    IF @Outcome = N'Trip'
                    BEGIN
                        INSERT dbo.TramTrips (
                            FrameId, IndicatorId, StationId, Boot, Sequence, StartAtUtc, EndAtUtc,
                            ReceivedAtUtc, [Groups], GroupsA, GroupsB, People, Kg, PercentUsed,
                            ManualNet, Undos, Lost, Discarded, MaxKg, MaxPeople, Partial
                        )
                        VALUES (
                            @FrameId, @IndicatorId, @StationId, @Boot, @Sequence, @StartAtUtc, @DeviceAtUtc,
                            @ReceivedAtUtc, @Groups, @GroupsA, @GroupsB, @People, @Kg, @PercentUsed,
                            @ManualNet, @Undos, @Lost, @Discarded, @MaxKg, @MaxPeople, @Partial
                        );
                    END;
                END;
            END;

            UPDATE dbo.IndicatorFrames SET Outcome = @Outcome WHERE FrameId = @FrameId;
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT @Outcome AS Outcome, @MissingBefore AS MissingBefore, @BootChanged AS BootChanged;
END;
