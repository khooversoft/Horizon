CREATE PROCEDURE [App].[customerFavorite-list]
    @CustomerId bigint,
    @Offset int = 0,
    @PageSize int = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CustomerId is NULL or @Offset IS NULL OR @Offset < 0 OR @PageSize IS NULL OR @PageSize NOT BETWEEN 1 AND 500 THROW 51000, 'invalid-argument: pagination', 1;

    SELECT  *
    FROM    [AppDbo].[customerFavorite-read]
    WHERE   [CustomerId] = @CustomerId
    ORDER BY [ProductKey]
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
