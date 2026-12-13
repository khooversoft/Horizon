CREATE VIEW [AppDbo].[product-image-read]
AS
SELECT  t.[ProductImageId]
        ,t.[ProductId]
        ,p.[ProductKey]
        ,t.[ImageId]
        ,i.[ImageKey]
        ,i.[DatalakePath]
        ,i.[ContentType]
        ,i.[AltText]
FROM    [AppDbo].[ProductImage] t
JOIN    [AppDbo].[Product] p ON p.[ProductId] = t.[ProductId]
JOIN    [AppDbo].[Image] i ON i.[ImageId] = t.[ImageId];
