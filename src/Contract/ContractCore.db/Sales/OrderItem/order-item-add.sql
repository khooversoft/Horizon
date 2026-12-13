CREATE PROCEDURE [App].[order-item-add]
    @OrderId bigint,
    @VariantId bigint,
    @Quantity int,
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Quantity IS NULL OR @Quantity <= 0 THROW 51000, 'invalid-argument: Quantity', 1;

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM [AppDbo].[Order] WITH (UPDLOCK) WHERE [OrderId] = @OrderId AND [Status] = 'Pending')
        THROW 51001, 'not-found: pending order', 1;

    UPDATE  [AppDbo].[Variant]
    SET     [StockQty] = [StockQty] - @Quantity
            ,[ModifiedUtc] = SYSUTCDATETIME()
    WHERE   [VariantId] = @VariantId
      AND   [Status] = 'active'
      AND   [StockQty] >= @Quantity;

    IF @@ROWCOUNT = 0 THROW 51002, 'conflict: variant unavailable or insufficient stock', 1;

    INSERT INTO [AppDbo].[OrderItem] ([OrderId], [VariantId], [Sku], [ProductName], [Size], [Color], [UnitPriceCents], [Quantity], [JsonData])
    SELECT  @OrderId
            ,v.[VariantId]
            ,v.[Sku]
            ,p.[Name]
            ,v.[Size]
            ,v.[Color]
            ,COALESCE(v.[PriceCents], p.[BasePriceCents])
            ,@Quantity
            ,@JsonData
    FROM    [AppDbo].[Variant] v
    JOIN    [AppDbo].[Product] p ON p.[ProductId] = v.[ProductId]
    WHERE   v.[VariantId] = @VariantId;

    UPDATE  o
    SET     [SubtotalCents] = (SELECT COALESCE(SUM([LineTotalCents]), 0) FROM [AppDbo].[OrderItem] WHERE [OrderId] = @OrderId)
            ,[ModifiedUtc] = SYSUTCDATETIME()
    FROM    [AppDbo].[Order] o
    WHERE   o.[OrderId] = @OrderId;

    COMMIT TRANSACTION;

    EXEC [App].[order-get] @OrderId = @OrderId;
END;
