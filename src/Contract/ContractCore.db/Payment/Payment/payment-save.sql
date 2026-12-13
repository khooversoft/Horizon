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

    DECLARE @Result TABLE (PaymentId bigint);

    -- An existing payment can only be updated under the order that owns it
    MERGE [AppDbo].[Payment] WITH (HOLDLOCK) AS t
    USING (SELECT @PaymentId AS [PaymentId], @OrderId AS [OrderId]) AS s
        ON t.[PaymentId] = s.[PaymentId] AND t.[OrderId] = s.[OrderId]
    WHEN MATCHED THEN
        UPDATE SET  [Provider] = @Provider
                    ,[ProviderRef] = @ProviderRef
                    ,[Status] = @Status
                    ,[AmountCents] = @AmountCents
                    ,[CurrencyCode] = @CurrencyCode
                    ,[JsonData] = @JsonData
                    ,[ModifiedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET AND @PaymentId IS NULL THEN
        INSERT ([OrderId], [Provider], [ProviderRef], [Status], [AmountCents], [CurrencyCode], [JsonData])
        VALUES (@OrderId, @Provider, @ProviderRef, @Status, @AmountCents, @CurrencyCode, @JsonData)

    OUTPUT inserted.PaymentId INTO @Result;

    -- Return new IDs
    SELECT PaymentId AS 'Id' FROM @Result;
END;
