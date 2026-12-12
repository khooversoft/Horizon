CREATE PROCEDURE [App].[variant-stock-adjust]
    @VariantId bigint,
    @Delta int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE  [AppDbo].[Variant]
    SET     [StockQty] = [StockQty] + @Delta
            ,[ModifiedUtc] = SYSUTCDATETIME()
    WHERE   [VariantId] = @VariantId
      AND   [StockQty] + @Delta >= 0;

    IF @@ROWCOUNT = 0 THROW 51002, 'conflict: variant not found or insufficient stock', 1;

    EXEC [App].[variant-get] @VariantId = @VariantId;
END;
