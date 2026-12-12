CREATE VIEW [AppDbo].[image-read]
AS
SELECT  t.[ImageId]
        ,t.[ImageKey]
        ,t.[DatalakePath]
        ,t.[ContentType]
        ,t.[AltText]
        ,t.[CreatedUtc]
        ,t.[ModifiedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[Image] t;
