CREATE TABLE [AppDbo].[OrderItem]
(
    [OrderItemId] bigint IDENTITY(1,1) NOT NULL,
    [OrderId] bigint NOT NULL,
    [VariantId] bigint NOT NULL,
    [Sku] varchar(64) NOT NULL,
    [ProductName] nvarchar(200) NOT NULL,
    [Size] varchar(20) NOT NULL,
    [Color] varchar(40) NOT NULL,
    [UnitPriceCents] int NOT NULL,
    [Quantity] int NOT NULL,
    [LineTotalCents] AS ([UnitPriceCents] * [Quantity]) PERSISTED,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_OrderItem_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_OrderItem] PRIMARY KEY CLUSTERED ([OrderItemId]),
    CONSTRAINT [FK_OrderItem_Order] FOREIGN KEY ([OrderId]) REFERENCES [AppDbo].[Order] ([OrderId]) ON DELETE CASCADE,
    CONSTRAINT [FK_OrderItem_Variant] FOREIGN KEY ([VariantId]) REFERENCES [AppDbo].[Variant] ([VariantId]),
    CONSTRAINT [CK_OrderItem_UnitPriceCents] CHECK ([UnitPriceCents] >= 0),
    CONSTRAINT [CK_OrderItem_Quantity] CHECK ([Quantity] > 0),
    CONSTRAINT [CK_OrderItem_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_OrderItem_OrderId] ON [AppDbo].[OrderItem] ([OrderId]);
GO
