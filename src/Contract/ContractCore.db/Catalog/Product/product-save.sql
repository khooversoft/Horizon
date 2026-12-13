CREATE PROCEDURE [App].[product-save]
    @ProductId bigint = NULL,
    @ProductKey nvarchar(100),
    @Name nvarchar(200),
    @Description nvarchar(max) = NULL,
    @BasePriceCents int,
    @CurrencyCode char(3) = 'USD',
    @Status varchar(20) = 'Draft',
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result TABLE (ProductId bigint);

    MERGE [AppDbo].[Product] WITH (HOLDLOCK) AS t
    USING (SELECT @ProductId AS [ProductId]) AS s
        ON t.[ProductId] = s.[ProductId]
    WHEN MATCHED THEN
        UPDATE SET  [ProductKey] = @ProductKey
                    ,[Name] = @Name
                    ,[Description] = @Description
                    ,[BasePriceCents] = @BasePriceCents
                    ,[CurrencyCode] = @CurrencyCode
                    ,[Status] = @Status
                    ,[JsonData] = @JsonData
                    ,[ModifiedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET AND @ProductId IS NULL THEN
        INSERT ([ProductKey], [Name], [Description], [BasePriceCents], [CurrencyCode], [Status], [JsonData])
        VALUES (@ProductKey, @Name, @Description, @BasePriceCents, @CurrencyCode, @Status, @JsonData)

    OUTPUT inserted.ProductId INTO @Result;

    -- Return new IDs
    SELECT ProductId AS 'Id' FROM @Result;
END;
