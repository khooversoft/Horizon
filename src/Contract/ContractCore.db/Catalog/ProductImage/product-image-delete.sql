CREATE PROCEDURE [App].[product-image-delete]
    @ProductImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Removes only the link; the shared [Image] row (and its blob) is managed through [App].[image-delete]
    DELETE FROM [AppDbo].[ProductImage]
    OUTPUT  deleted.[ProductImageId]
            ,deleted.[ProductId]
            ,deleted.[ImageId]
    WHERE   [ProductImageId] = @ProductImageId;

    IF @@ROWCOUNT = 0 THROW 51001, 'not-found: product image', 1;
END;
