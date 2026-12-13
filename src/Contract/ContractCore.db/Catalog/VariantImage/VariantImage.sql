CREATE TABLE [AppDbo].[VariantImage]
(
    [VariantImageId] bigint IDENTITY(1,1) NOT NULL,
    [VariantId] bigint NOT NULL,
    [ImageId] bigint NOT NULL,
    CONSTRAINT [PK_VariantImage] PRIMARY KEY CLUSTERED ([VariantImageId]),
    CONSTRAINT [FK_VariantImage_Variant] FOREIGN KEY ([VariantId]) REFERENCES [AppDbo].[Variant] ([VariantId]) ON DELETE CASCADE,
    CONSTRAINT [FK_VariantImage_Image] FOREIGN KEY ([ImageId]) REFERENCES [AppDbo].[Image] ([ImageId]) ON DELETE CASCADE
);
GO
