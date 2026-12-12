CREATE PROCEDURE [App].[image-save]
    @ImageId bigint = NULL,
    @ImageKey nvarchar(100),
    @DatalakePath nvarchar(800),
    @ContentType varchar(100) = NULL,
    @AltText nvarchar(400) = NULL,
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ImageId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Image] ([ImageKey], [DatalakePath], [ContentType], [AltText], [JsonData])
        VALUES (@ImageKey, @DatalakePath, @ContentType, @AltText, @JsonData);

        SET @ImageId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Image]
        SET     [ImageKey] = @ImageKey
                ,[DatalakePath] = @DatalakePath
                ,[ContentType] = @ContentType
                ,[AltText] = @AltText
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [ImageId] = @ImageId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: image', 1;
    END;

    EXEC [App].[image-get] @ImageId = @ImageId;
END;
