CREATE PROCEDURE [App].[variant-image-get]
    @VariantImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[variant-image-read]
    WHERE   [VariantImageId] = @VariantImageId;
END;
