CREATE PROCEDURE [App].[variant-save]
    @VariantId bigint = NULL,
    @ProductId bigint,
    @VariantKey nvarchar(100),
    @Sku varchar(64),
    @Size varchar(20),
    @Color varchar(40),
    @PriceCents int = NULL,
    @StockQty int = 0,
    @Status varchar(20) = 'active',
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @VariantId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Variant] ([ProductId], [VariantKey], [Sku], [Size], [Color], [PriceCents], [StockQty], [Status], [JsonData])
        VALUES (@ProductId, @VariantKey, @Sku, @Size, @Color, @PriceCents, @StockQty, @Status, @JsonData);

        SET @VariantId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Variant]
        SET     [ProductId] = @ProductId
                ,[VariantKey] = @VariantKey
                ,[Sku] = @Sku
                ,[Size] = @Size
                ,[Color] = @Color
                ,[PriceCents] = @PriceCents
                ,[StockQty] = @StockQty
                ,[Status] = @Status
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [VariantId] = @VariantId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: variant', 1;
    END;

    EXEC [App].[variant-get] @VariantId = @VariantId;
END;
