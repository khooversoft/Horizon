CREATE TABLE [AppDbo].[Variant]
(
    [VariantId] bigint IDENTITY(1,1) NOT NULL,
    [ProductId] bigint NOT NULL,
    [VariantKey] nvarchar(100) NOT NULL,
    [Sku] varchar(64) NOT NULL,
    [Size] varchar(20) NOT NULL,
    [Color] varchar(40) NOT NULL,
    [PriceCents] int NULL,
    [StockQty] int NOT NULL CONSTRAINT [DF_Variant_StockQty] DEFAULT (0),
    [Status] varchar(20) NOT NULL CONSTRAINT [DF_Variant_Status] DEFAULT ('active'),
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Variant_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Variant_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Variant] PRIMARY KEY CLUSTERED ([VariantId]),
    CONSTRAINT [UQ_Variant_VariantKey] UNIQUE NONCLUSTERED ([VariantKey]),
    CONSTRAINT [CK_Variant_VariantKey] CHECK (LEN(TRIM([VariantKey])) > 0),
    CONSTRAINT [UQ_Variant_Sku] UNIQUE NONCLUSTERED ([Sku]),
    CONSTRAINT [UQ_Variant_Product_Size_Color] UNIQUE NONCLUSTERED ([ProductId], [Size], [Color]),
    CONSTRAINT [FK_Variant_Product] FOREIGN KEY ([ProductId]) REFERENCES [AppDbo].[Product] ([ProductId]) ON DELETE CASCADE,
    CONSTRAINT [CK_Variant_Sku] CHECK (LEN(TRIM([Sku])) > 0),
    CONSTRAINT [CK_Variant_PriceCents] CHECK ([PriceCents] IS NULL OR [PriceCents] >= 0),
    CONSTRAINT [CK_Variant_StockQty] CHECK ([StockQty] >= 0),
    CONSTRAINT [CK_Variant_Status] CHECK ([Status] IN ('active','inactive')),
    CONSTRAINT [CK_Variant_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO
