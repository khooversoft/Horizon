CREATE VIEW [AppDbo].[product-image-read]
AS
SELECT  t.[ProductImageId]
        ,t.[ProductId]
        ,t.[ImageId]
        ,i.[ImageKey]
        ,i.[DatalakePath]
        ,i.[ContentType]
        ,i.[AltText]
FROM    [AppDbo].[ProductImage] t
JOIN    [AppDbo].[Image] i ON i.[ImageId] = t.[ImageId];
