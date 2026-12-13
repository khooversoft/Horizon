CREATE PROCEDURE [App].[variant-delete]
    @VariantId bigint = NULL,
    @VariantKey nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @VariantId IS NULL AND @VariantKey IS NULL THROW 51000, 'invalid-argument: VariantId or VariantKey required', 1;

    IF @VariantId IS NULL SELECT @VariantId = [VariantId] FROM [AppDbo].[Variant] WHERE [VariantKey] = @VariantKey;

    IF EXISTS (SELECT 1 FROM [AppDbo].[OrderItem] WHERE [VariantId] = @VariantId)
        THROW 51002, 'conflict: variant has been ordered', 1;

    -- Cascades to [VariantImage]; shared [Image] rows are managed through [App].[image-delete]
    DELETE FROM [AppDbo].[Variant]
    WHERE   [VariantId] = @VariantId;
END;
