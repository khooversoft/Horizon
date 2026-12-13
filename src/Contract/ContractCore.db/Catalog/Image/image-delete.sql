CREATE PROCEDURE [App].[image-delete]
    @ImageId bigint = NULL,
    @ImageKey nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ImageId IS NULL AND @ImageKey IS NULL THROW 51000, 'invalid-argument: ImageId or ImageKey required', 1;

    -- Cascades to [ProductImage] and [VariantImage]; the caller owns removing the blob from the data lake
    DELETE FROM [AppDbo].[Image]
    WHERE   (@ImageId IS NOT NULL AND [ImageId] = @ImageId)
       OR   (@ImageId IS NULL AND [ImageKey] = @ImageKey);
END;
