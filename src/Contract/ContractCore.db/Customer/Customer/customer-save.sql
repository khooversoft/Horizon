CREATE PROCEDURE [App].[customer-save]
    @CustomerId bigint = NULL,
    @Email nvarchar(320),
    @FirstName nvarchar(100) = NULL,
    @LastName nvarchar(100) = NULL,
    @Phone varchar(30) = NULL,
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CustomerId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Customer] ([Email], [FirstName], [LastName], [Phone], [JsonData])
        VALUES (@Email, @FirstName, @LastName, @Phone, @JsonData);

        SET @CustomerId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Customer]
        SET     [Email] = @Email
                ,[FirstName] = @FirstName
                ,[LastName] = @LastName
                ,[Phone] = @Phone
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [CustomerId] = @CustomerId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: customer', 1;
    END;

    EXEC [App].[customer-get] @CustomerId = @CustomerId;
END;
