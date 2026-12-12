CREATE PROCEDURE [App].[image-delete]
    @ImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM [AppDbo].[Image] WITH (UPDLOCK, HOLDLOCK) WHERE [ImageId] = @ImageId)
        THROW 51001, 'not-found: image', 1;

    IF EXISTS (SELECT 1 FROM [AppDbo].[ProductImage] WHERE [ImageId] = @ImageId)
       OR EXISTS (SELECT 1 FROM [AppDbo].[VariantImage] WHERE [ImageId] = @ImageId)
        THROW 51002, 'conflict: image is referenced by a product or variant', 1;

    -- Return the deleted row so the caller can remove the blob from the data lake
    DELETE FROM [AppDbo].[Image]
    OUTPUT  deleted.[ImageId]
            ,deleted.[ImageKey]
            ,deleted.[DatalakePath]
            ,deleted.[ContentType]
            ,deleted.[AltText]
            ,deleted.[CreatedUtc]
            ,deleted.[ModifiedUtc]
            ,deleted.[JsonData]
    WHERE   [ImageId] = @ImageId;

    COMMIT TRANSACTION;
END;
