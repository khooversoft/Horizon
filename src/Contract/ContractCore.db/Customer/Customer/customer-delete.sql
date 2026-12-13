CREATE PROCEDURE [App].[customer-delete]
    @CustomerId bigint = NULL,
    @Email nvarchar(320) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CustomerId IS NULL AND @Email IS NULL THROW 51000, 'invalid-argument: CustomerId or Email required', 1;

    -- Orders are retained as guest orders ([Order].[CustomerId] is set to NULL)
    DELETE FROM [AppDbo].[Customer]
    WHERE   (@CustomerId IS NOT NULL AND [CustomerId] = @CustomerId)
       OR   (@CustomerId IS NULL AND [Email] = @Email);

    IF @@ROWCOUNT = 0 THROW 51001, 'not-found: customer', 1;
END;
