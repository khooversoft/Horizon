CREATE PROCEDURE [App].[variant-image-delete]
    @VariantImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Removes only the link; the shared [Image] row (and its blob) is managed through [App].[image-delete]
    DELETE FROM [AppDbo].[VariantImage]
    WHERE   [VariantImageId] = @VariantImageId;
END;
