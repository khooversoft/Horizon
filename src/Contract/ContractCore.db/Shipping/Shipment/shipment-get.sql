CREATE PROCEDURE [App].[shipment-get]
    @ShipmentId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[shipment-read]
    WHERE   [ShipmentId] = @ShipmentId;

    SELECT  *
    FROM    [AppDbo].[shipment-item-read]
    WHERE   [ShipmentId] = @ShipmentId
    ORDER BY [ShipmentItemId];

    SELECT  *
    FROM    [AppDbo].[tracking-event-read]
    WHERE   [ShipmentId] = @ShipmentId
    ORDER BY [EventUtc], [TrackingEventId];
END;
