CREATE PROCEDURE [App].[payment-save]
    @PaymentId bigint = NULL,
    @OrderId bigint,
    @Provider varchar(30),
    @ProviderRef varchar(100) = NULL,
    @Status varchar(20) = 'pending',
    @AmountCents int,
    @CurrencyCode char(3) = 'USD',
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @PaymentId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Payment] ([OrderId], [Provider], [ProviderRef], [Status], [AmountCents], [CurrencyCode], [JsonData])
        VALUES (@OrderId, @Provider, @ProviderRef, @Status, @AmountCents, @CurrencyCode, @JsonData);

        SET @PaymentId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Payment]
        SET     [Provider] = @Provider
                ,[ProviderRef] = @ProviderRef
                ,[Status] = @Status
                ,[AmountCents] = @AmountCents
                ,[CurrencyCode] = @CurrencyCode
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [PaymentId] = @PaymentId
          AND   [OrderId] = @OrderId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: payment', 1;
    END;

    EXEC [App].[payment-get] @PaymentId = @PaymentId;
END;
