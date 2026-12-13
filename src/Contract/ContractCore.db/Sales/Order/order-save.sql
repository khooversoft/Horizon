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

    DECLARE @Result TABLE (OrderId bigint);

    -- Only pending orders can be updated
    MERGE [AppDbo].[Order] WITH (HOLDLOCK) AS t
    USING (SELECT @OrderId AS [OrderId]) AS s
        ON t.[OrderId] = s.[OrderId]
    WHEN MATCHED AND t.[Status] = 'Pending' THEN
        UPDATE SET  [CustomerId] = @CustomerId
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
    WHEN NOT MATCHED BY TARGET AND @OrderId IS NULL THEN
        INSERT ([CustomerId], [Email], [CurrencyCode], [ShippingCents], [TaxCents], [DiscountCents],
            [ShipName], [ShipLine1], [ShipLine2], [ShipCity], [ShipRegion], [ShipPostalCode], [ShipCountryCode], [JsonData])
        VALUES (@CustomerId, @Email, @CurrencyCode, @ShippingCents, @TaxCents, @DiscountCents,
            @ShipName, @ShipLine1, @ShipLine2, @ShipCity, @ShipRegion, @ShipPostalCode, @ShipCountryCode, @JsonData)

    OUTPUT inserted.OrderId INTO @Result;

    -- Return new IDs
    SELECT OrderId AS 'Id' FROM @Result;
END;
