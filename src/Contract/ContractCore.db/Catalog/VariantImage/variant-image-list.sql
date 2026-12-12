CREATE PROCEDURE [App].[variant-image-list]
    @VariantId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[variant-image-read]
    WHERE   [VariantId] = @VariantId
    ORDER BY [VariantImageId];
END;
