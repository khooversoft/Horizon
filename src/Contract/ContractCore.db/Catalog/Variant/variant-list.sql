CREATE PROCEDURE [App].[variant-list]
    @ProductId bigint = NULL,
    @ProductKey nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ProductId IS NULL AND @ProductKey IS NULL THROW 51000, 'invalid-argument: ProductId or ProductKey required', 1;

    SELECT  *
    FROM    [AppDbo].[variant-read]
    WHERE   (@ProductId IS NOT NULL AND [ProductId] = @ProductId)
       OR   (@ProductId IS NULL AND [ProductKey] = @ProductKey)
    ORDER BY [Color], [Size], [VariantId];
END;
