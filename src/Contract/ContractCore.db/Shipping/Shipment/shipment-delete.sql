CREATE PROCEDURE [App].[shipment-delete]
    @ShipmentId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Cascades to [ShipmentItem] and [TrackingEvent]
    DELETE FROM [AppDbo].[Shipment]
    WHERE   [ShipmentId] = @ShipmentId;
END;
