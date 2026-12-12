CREATE PROCEDURE [App].[order-get]
    @OrderId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[order-read]
    WHERE   [OrderId] = @OrderId;

    SELECT  *
    FROM    [AppDbo].[order-item-read]
    WHERE   [OrderId] = @OrderId
    ORDER BY [OrderItemId];
END;
