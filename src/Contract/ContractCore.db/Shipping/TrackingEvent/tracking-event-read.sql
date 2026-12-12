CREATE VIEW [AppDbo].[tracking-event-read]
AS
SELECT  t.[TrackingEventId]
        ,t.[ShipmentId]
        ,t.[StatusCode]
        ,t.[Description]
        ,t.[Location]
        ,t.[EventUtc]
        ,t.[CreatedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[TrackingEvent] t;
