CREATE PROCEDURE [App].[customerFavorite-save]
    @CustomerId bigint,
    @ProductKey nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result TABLE ([CustomerFavoriteId] bigint);

    MERGE [AppDbo].[CustomerFavorite] WITH (HOLDLOCK) AS t
    USING (SELECT @CustomerId AS [CustomerId], @ProductKey AS [ProductKey]) AS s
        ON t.[CustomerId] = s.[CustomerId]
        AND t.[ProductKey] = s.[ProductKey]
    WHEN NOT MATCHED BY TARGET THEN
        INSERT ([CustomerId], [ProductKey])
        VALUES (s.[CustomerId], s.[ProductKey])

    OUTPUT inserted.[CustomerFavoriteId] INTO @Result;

    -- Return new ID, nothing is returned when the favorite already exists
    SELECT [CustomerFavoriteId] AS 'Id' FROM @Result;
END;
