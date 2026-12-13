CREATE PROCEDURE [App].[product-delete]
    @ProductId bigint = NULL,
    @ProductKey nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ProductId IS NULL AND @ProductKey IS NULL THROW 51000, 'invalid-argument: ProductId or ProductKey required', 1;
    IF @ProductId IS NULL SELECT @ProductId = [ProductId] FROM [AppDbo].[Product] WHERE [ProductKey] = @ProductKey;

    IF EXISTS (SELECT 1 FROM [AppDbo].[OrderItem] oi JOIN [AppDbo].[Variant] v ON v.[VariantId] = oi.[VariantId] WHERE v.[ProductId] = @ProductId)
        THROW 51002, 'conflict: product has ordered variants', 1;

    -- Cascades to [Variant], [VariantImage] and [ProductImage]; shared [Image] rows are managed through [App].[image-delete]
    DELETE FROM [AppDbo].[Product]
    WHERE   [ProductId] = @ProductId;
END;
