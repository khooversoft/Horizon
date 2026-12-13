CREATE PROCEDURE [App].[customerFavorite-get]
    @CustomerId bigint,
    @ProductKey nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CustomerId IS NULL OR @ProductKey IS NULL THROW 51000, 'invalid-argument: CustomerId and ProductKey required', 1;

    SELECT  *
    FROM    [AppDbo].[customerFavorite-read]
    WHERE   [CustomerId] = @CustomerId
    AND     [ProductKey] = @ProductKey;
END;
