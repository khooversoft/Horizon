CREATE PROCEDURE [App].[variant-image-delete]
    @VariantImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Removes only the link; the shared [Image] row (and its blob) is managed through [App].[image-delete]
    DELETE FROM [AppDbo].[VariantImage]
    OUTPUT  deleted.[VariantImageId]
            ,deleted.[VariantId]
            ,deleted.[ImageId]
    WHERE   [VariantImageId] = @VariantImageId;

    IF @@ROWCOUNT = 0 THROW 51001, 'not-found: variant image', 1;
END;
