CREATE VIEW [AppDbo].[variant-image-read]
AS
SELECT  t.[VariantImageId]
        ,t.[VariantId]
        ,v.[ProductId]
        ,t.[ImageId]
        ,i.[ImageKey]
        ,i.[DatalakePath]
        ,i.[ContentType]
        ,i.[AltText]
FROM    [AppDbo].[VariantImage] t
JOIN    [AppDbo].[Variant] v ON v.[VariantId] = t.[VariantId]
JOIN    [AppDbo].[Image] i ON i.[ImageId] = t.[ImageId];
