CREATE PROCEDURE [App].[shipment-list]
    @OrderId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[shipment-read]
    WHERE   [OrderId] = @OrderId
    ORDER BY [CreatedUtc], [ShipmentId];
END;
