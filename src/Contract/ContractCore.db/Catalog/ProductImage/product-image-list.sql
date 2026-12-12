CREATE PROCEDURE [App].[product-image-list]
    @ProductId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[product-image-read]
    WHERE   [ProductId] = @ProductId
    ORDER BY [ProductImageId];
END;
