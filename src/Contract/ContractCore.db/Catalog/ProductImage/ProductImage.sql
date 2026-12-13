CREATE TABLE [AppDbo].[ProductImage]
(
    [ProductImageId] bigint IDENTITY(1,1) NOT NULL,
    [ProductId] bigint NOT NULL,
    [ImageId] bigint NOT NULL,
    CONSTRAINT [PK_ProductImage] PRIMARY KEY CLUSTERED ([ProductImageId]),
    CONSTRAINT [FK_ProductImage_Product] FOREIGN KEY ([ProductId]) REFERENCES [AppDbo].[Product] ([ProductId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ProductImage_Image] FOREIGN KEY ([ImageId]) REFERENCES [AppDbo].[Image] ([ImageId]) ON DELETE CASCADE
);
GO
