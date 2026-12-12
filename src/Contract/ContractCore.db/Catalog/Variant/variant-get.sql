CREATE PROCEDURE [App].[variant-get]
    @VariantId bigint = NULL,
    @VariantKey nvarchar(100) = NULL,
    @Sku varchar(64) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @VariantId IS NULL AND @VariantKey IS NULL AND @Sku IS NULL THROW 51000, 'invalid-argument: VariantId, VariantKey or Sku required', 1;

    SELECT  *
    FROM    [AppDbo].[variant-read]
    WHERE   (@VariantId IS NOT NULL AND [VariantId] = @VariantId)
       OR   (@VariantId IS NULL AND @VariantKey IS NOT NULL AND [VariantKey] = @VariantKey)
       OR   (@VariantId IS NULL AND @VariantKey IS NULL AND [Sku] = @Sku);
END;
