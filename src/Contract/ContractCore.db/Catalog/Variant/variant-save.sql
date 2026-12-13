CREATE PROCEDURE [App].[variant-save]
    @VariantId bigint = NULL OUTPUT,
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

    DECLARE @Result TABLE (VariantId bigint);

    MERGE [AppDbo].[Variant] WITH (HOLDLOCK) AS t
    USING (SELECT @VariantId AS [VariantId]) AS s
        ON t.[VariantId] = s.[VariantId]
    WHEN MATCHED THEN
        UPDATE SET  [ProductId] = @ProductId
                    ,[VariantKey] = @VariantKey
                    ,[Sku] = @Sku
                    ,[Size] = @Size
                    ,[Color] = @Color
                    ,[PriceCents] = @PriceCents
                    ,[StockQty] = @StockQty
                    ,[Status] = @Status
                    ,[JsonData] = @JsonData
                    ,[ModifiedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET AND @VariantId IS NULL THEN
        INSERT ([ProductId], [VariantKey], [Sku], [Size], [Color], [PriceCents], [StockQty], [Status], [JsonData])
        VALUES (@ProductId, @VariantKey, @Sku, @Size, @Color, @PriceCents, @StockQty, @Status, @JsonData)

    OUTPUT inserted.VariantId INTO @Result;

    -- Return new IDs
    SELECT VariantId AS 'Id' FROM @Result;
END;
