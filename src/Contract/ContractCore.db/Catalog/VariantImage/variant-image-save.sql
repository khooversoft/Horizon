CREATE PROCEDURE [App].[variant-image-save]
    @VariantImageId bigint = NULL OUTPUT,
    @VariantId bigint,
    @ImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result TABLE (VariantImageId bigint);

    -- An existing link can only be updated under the variant that owns it
    MERGE [AppDbo].[VariantImage] WITH (HOLDLOCK) AS t
    USING (SELECT @VariantImageId AS [VariantImageId], @VariantId AS [VariantId]) AS s
        ON t.[VariantImageId] = s.[VariantImageId] AND t.[VariantId] = s.[VariantId]
    WHEN MATCHED THEN
        UPDATE SET  [ImageId] = @ImageId
    WHEN NOT MATCHED BY TARGET AND @VariantImageId IS NULL THEN
        INSERT ([VariantId], [ImageId])
        VALUES (@VariantId, @ImageId)

    OUTPUT inserted.VariantImageId INTO @Result;

    -- Return new IDs
    SELECT VariantImageId AS 'Id' FROM @Result;
END;
