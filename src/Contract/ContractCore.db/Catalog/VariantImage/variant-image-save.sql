CREATE PROCEDURE [App].[variant-image-save]
    @VariantImageId bigint = NULL,
    @VariantId bigint,
    @ImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @VariantImageId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[VariantImage] ([VariantId], [ImageId])
        VALUES (@VariantId, @ImageId);

        SET @VariantImageId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[VariantImage]
        SET     [ImageId] = @ImageId
        WHERE   [VariantImageId] = @VariantImageId
          AND   [VariantId] = @VariantId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: variant image', 1;
    END;

    EXEC [App].[variant-image-get] @VariantImageId = @VariantImageId;
END;
