CREATE PROCEDURE [App].[payment-delete]
    @PaymentId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM [AppDbo].[Payment]
    WHERE   [PaymentId] = @PaymentId;
END;
