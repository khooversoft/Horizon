CREATE PROCEDURE [App].[product-list]
    @Status varchar(20) = NULL,
    @Offset int = 0,
    @PageSize int = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Offset IS NULL OR @Offset < 0 OR @PageSize IS NULL OR @PageSize NOT BETWEEN 1 AND 500 THROW 51000, 'invalid-argument: pagination', 1;

    SELECT  *
    FROM    [AppDbo].[product-read]
    WHERE   @Status IS NULL OR [Status] = @Status
    ORDER BY [Name], [ProductId]
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
