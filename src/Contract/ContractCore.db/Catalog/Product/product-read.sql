CREATE VIEW [AppDbo].[product-read]
AS
SELECT  t.[ProductId]
        ,t.[ProductKey]
        ,t.[Name]
        ,t.[Description]
        ,t.[BasePriceCents]
        ,t.[CurrencyCode]
        ,t.[Status]
        ,t.[CreatedUtc]
        ,t.[ModifiedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[Product] t;
