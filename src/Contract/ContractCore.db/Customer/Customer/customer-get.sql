CREATE PROCEDURE [App].[customer-get]
    @CustomerId bigint = NULL,
    @Email nvarchar(320) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CustomerId IS NULL AND @Email IS NULL THROW 51000, 'invalid-argument: CustomerId or Email required', 1;

    SELECT  *
    FROM    [AppDbo].[customer-read]
    WHERE   (@CustomerId IS NOT NULL AND [CustomerId] = @CustomerId)
       OR   (@CustomerId IS NULL AND [Email] = @Email);
END;
