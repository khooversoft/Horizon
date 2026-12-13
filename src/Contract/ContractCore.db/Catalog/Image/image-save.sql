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

    DECLARE @Result TABLE (ImageId bigint);

    MERGE [AppDbo].[Image] WITH (HOLDLOCK) AS t
    USING (SELECT @ImageId AS [ImageId]) AS s
        ON t.[ImageId] = s.[ImageId]
    WHEN MATCHED THEN
        UPDATE SET  [ImageKey] = @ImageKey
                    ,[DatalakePath] = @DatalakePath
                    ,[ContentType] = @ContentType
                    ,[AltText] = @AltText
                    ,[JsonData] = @JsonData
                    ,[ModifiedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET AND @ImageId IS NULL THEN
        INSERT ([ImageKey], [DatalakePath], [ContentType], [AltText], [JsonData])
        VALUES (@ImageKey, @DatalakePath, @ContentType, @AltText, @JsonData)

    OUTPUT inserted.ImageId INTO @Result;

    -- Return new IDs
    SELECT ImageId AS 'Id' FROM @Result;
END;
