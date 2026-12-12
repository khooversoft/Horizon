CREATE PROCEDURE [App].[payment-get]
    @PaymentId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[payment-read]
    WHERE   [PaymentId] = @PaymentId;
END;
