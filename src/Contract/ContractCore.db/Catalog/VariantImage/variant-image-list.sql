CREATE PROCEDURE [App].[variant-image-list]
    @VariantId bigint = NULL,
    @VariantKey nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @VariantId IS NULL AND @VariantKey IS NULL THROW 51000, 'invalid-argument: VariantId or VariantKey required', 1;

    SELECT  *
    FROM    [AppDbo].[variant-image-read]
    WHERE   (@VariantId IS NOT NULL AND [VariantId] = @VariantId)
       OR   (@VariantId IS NULL AND [VariantKey] = @VariantKey)
    ORDER BY [VariantImageId];
END;
