CREATE PROCEDURE [App].[tracking-event-add]
    @ShipmentId bigint,
    @StatusCode varchar(40),
    @Description nvarchar(400) = NULL,
    @Location nvarchar(200) = NULL,
    @EventUtc datetime2(3) = NULL,
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [AppDbo].[TrackingEvent] ([ShipmentId], [StatusCode], [Description], [Location], [EventUtc], [JsonData])
    VALUES (@ShipmentId, @StatusCode, @Description, @Location, COALESCE(@EventUtc, SYSUTCDATETIME()), @JsonData);

    SELECT  *
    FROM    [AppDbo].[tracking-event-read]
    WHERE   [TrackingEventId] = SCOPE_IDENTITY();
END;
