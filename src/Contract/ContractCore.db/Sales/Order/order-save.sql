CREATE PROCEDURE [App].[order-save]
    @OrderId bigint = NULL,
    @CustomerId bigint = NULL,
    @Email nvarchar(320),
    @CurrencyCode char(3) = 'USD',
    @ShippingCents int = 0,
    @TaxCents int = 0,
    @DiscountCents int = 0,
    @ShipName nvarchar(200) = NULL,
    @ShipLine1 nvarchar(200) = NULL,
    @ShipLine2 nvarchar(200) = NULL,
    @ShipCity nvarchar(100) = NULL,
    @ShipRegion nvarchar(100) = NULL,
    @ShipPostalCode varchar(20) = NULL,
    @ShipCountryCode char(2) = NULL,
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @OrderId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Order] ([CustomerId], [Email], [CurrencyCode], [ShippingCents], [TaxCents], [DiscountCents],
            [ShipName], [ShipLine1], [ShipLine2], [ShipCity], [ShipRegion], [ShipPostalCode], [ShipCountryCode], [JsonData])
        VALUES (@CustomerId, @Email, @CurrencyCode, @ShippingCents, @TaxCents, @DiscountCents,
            @ShipName, @ShipLine1, @ShipLine2, @ShipCity, @ShipRegion, @ShipPostalCode, @ShipCountryCode, @JsonData);

        SET @OrderId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Order]
        SET     [CustomerId] = @CustomerId
                ,[Email] = @Email
                ,[CurrencyCode] = @CurrencyCode
                ,[ShippingCents] = @ShippingCents
                ,[TaxCents] = @TaxCents
                ,[DiscountCents] = @DiscountCents
                ,[ShipName] = @ShipName
                ,[ShipLine1] = @ShipLine1
                ,[ShipLine2] = @ShipLine2
                ,[ShipCity] = @ShipCity
                ,[ShipRegion] = @ShipRegion
                ,[ShipPostalCode] = @ShipPostalCode
                ,[ShipCountryCode] = @ShipCountryCode
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [OrderId] = @OrderId
          AND   [Status] = 'pending';

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: pending order', 1;
    END;

    EXEC [App].[order-get] @OrderId = @OrderId;
END;
