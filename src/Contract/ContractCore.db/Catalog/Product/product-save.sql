CREATE PROCEDURE [App].[product-save]
    @ProductId bigint = NULL,
    @ProductKey nvarchar(100),
    @Name nvarchar(200),
    @Description nvarchar(max) = NULL,
    @BasePriceCents int,
    @CurrencyCode char(3) = 'USD',
    @Status varchar(20) = 'draft',
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ProductId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Product] ([ProductKey], [Name], [Description], [BasePriceCents], [CurrencyCode], [Status], [JsonData])
        VALUES (@ProductKey, @Name, @Description, @BasePriceCents, @CurrencyCode, @Status, @JsonData);

        SET @ProductId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Product]
        SET     [ProductKey] = @ProductKey
                ,[Name] = @Name
                ,[Description] = @Description
                ,[BasePriceCents] = @BasePriceCents
                ,[CurrencyCode] = @CurrencyCode
                ,[Status] = @Status
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [ProductId] = @ProductId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: product', 1;
    END;

    EXEC [App].[product-get] @ProductId = @ProductId;
END;
