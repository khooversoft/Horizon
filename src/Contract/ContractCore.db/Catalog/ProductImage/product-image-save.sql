CREATE PROCEDURE [App].[product-image-save]
    @ProductImageId bigint = NULL OUTPUT,
    @ProductId bigint,
    @ImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result TABLE (ProductImageId bigint);

    -- An existing link can only be updated under the product that owns it
    MERGE [AppDbo].[ProductImage] WITH (HOLDLOCK) AS t
    USING (SELECT @ProductImageId AS [ProductImageId], @ProductId AS [ProductId]) AS s
        ON t.[ProductImageId] = s.[ProductImageId] AND t.[ProductId] = s.[ProductId]
    WHEN MATCHED THEN
        UPDATE SET  [ImageId] = @ImageId
    WHEN NOT MATCHED BY TARGET AND @ProductImageId IS NULL THEN
        INSERT ([ProductId], [ImageId])
        VALUES (@ProductId, @ImageId)

    OUTPUT inserted.ProductImageId INTO @Result;

    -- Return new IDs
    SELECT ProductImageId AS 'Id' FROM @Result;
END;
