CREATE VIEW [AppDbo].[customerFavorite-read]
AS
SELECT  t.[CustomerFavoriteId]
        ,t.[CustomerId]
        ,t.[ProductKey]
FROM    [AppDbo].[CustomerFavorite] t;
