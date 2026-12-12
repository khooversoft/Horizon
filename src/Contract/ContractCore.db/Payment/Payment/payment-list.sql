CREATE PROCEDURE [App].[payment-list]
    @OrderId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[payment-read]
    WHERE   [OrderId] = @OrderId
    ORDER BY [CreatedUtc], [PaymentId];
END;
