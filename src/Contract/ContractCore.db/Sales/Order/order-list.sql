CREATE PROCEDURE [App].[order-list]
    @CustomerId bigint = NULL,
    @Email nvarchar(320) = NULL,
    @Status varchar(20) = NULL,
    @Offset int = 0,
    @PageSize int = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Offset IS NULL OR @Offset < 0 OR @PageSize IS NULL OR @PageSize NOT BETWEEN 1 AND 500 THROW 51000, 'invalid-argument: pagination', 1;

    SELECT  *
    FROM    [AppDbo].[order-read]
    WHERE   (@CustomerId IS NULL OR [CustomerId] = @CustomerId)
      AND   (@Email IS NULL OR [Email] = @Email)
      AND   (@Status IS NULL OR [Status] = @Status)
    ORDER BY [CreatedUtc] DESC, [OrderId] DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
