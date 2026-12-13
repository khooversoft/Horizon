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

    DECLARE @Result TABLE ([CustomerId] bigint);

    MERGE [AppDbo].[Customer] WITH (HOLDLOCK) AS t
    USING (SELECT @CustomerId AS [CustomerId]) AS s
        ON t.[CustomerId] = s.[CustomerId]
    WHEN MATCHED THEN
        UPDATE SET  [Email] = @Email
                    ,[FirstName] = @FirstName
                    ,[LastName] = @LastName
                    ,[Phone] = @Phone
                    ,[JsonData] = @JsonData
                    ,[ModifiedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET AND @CustomerId IS NULL THEN
        INSERT ([Email], [FirstName], [LastName], [Phone], [JsonData])
        VALUES (@Email, @FirstName, @LastName, @Phone, @JsonData)

    OUTPUT inserted.[CustomerId] INTO @Result;

    -- Return new IDs
    SELECT [CustomerId] AS 'Id' FROM @Result;
END;
