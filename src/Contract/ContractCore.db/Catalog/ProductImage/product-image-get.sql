CREATE PROCEDURE [App].[product-image-get]
    @ProductImageId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[product-image-read]
    WHERE   [ProductImageId] = @ProductImageId;
END;
