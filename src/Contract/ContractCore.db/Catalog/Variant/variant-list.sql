CREATE PROCEDURE [App].[variant-list]
    @ProductId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT  *
    FROM    [AppDbo].[variant-read]
    WHERE   [ProductId] = @ProductId
    ORDER BY [Color], [Size], [VariantId];
END;
