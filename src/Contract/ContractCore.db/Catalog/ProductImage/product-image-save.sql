CREATE PROCEDURE [App].[product-image-save]
    @ProductImageId bigint = NULL,
    @ProductId bigint,
    @ImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ProductImageId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[ProductImage] ([ProductId], [ImageId])
        VALUES (@ProductId, @ImageId);

        SET @ProductImageId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[ProductImage]
        SET     [ImageId] = @ImageId
        WHERE   [ProductImageId] = @ProductImageId
          AND   [ProductId] = @ProductId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: product image', 1;
    END;

    EXEC [App].[product-image-get] @ProductImageId = @ProductImageId;
END;
