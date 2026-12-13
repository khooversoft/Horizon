CREATE TABLE [AppDbo].[Order]
(
    [OrderId] bigint IDENTITY(1,1) NOT NULL,
    [CustomerId] bigint NULL,
    [Email] nvarchar(320) NOT NULL,
    [Status] varchar(20) NOT NULL CONSTRAINT [DF_Order_Status] DEFAULT ('Pending'),
    [CurrencyCode] char(3) NOT NULL CONSTRAINT [DF_Order_CurrencyCode] DEFAULT ('USD'),
    [SubtotalCents] int NOT NULL CONSTRAINT [DF_Order_SubtotalCents] DEFAULT (0),
    [ShippingCents] int NOT NULL CONSTRAINT [DF_Order_ShippingCents] DEFAULT (0),
    [TaxCents] int NOT NULL CONSTRAINT [DF_Order_TaxCents] DEFAULT (0),
    [DiscountCents] int NOT NULL CONSTRAINT [DF_Order_DiscountCents] DEFAULT (0),
    [TotalCents] AS ([SubtotalCents] + [ShippingCents] + [TaxCents] - [DiscountCents]) PERSISTED,
    [ShipName] nvarchar(200) NULL,
    [ShipLine1] nvarchar(200) NULL,
    [ShipLine2] nvarchar(200) NULL,
    [ShipCity] nvarchar(100) NULL,
    [ShipRegion] nvarchar(100) NULL,
    [ShipPostalCode] varchar(20) NULL,
    [ShipCountryCode] char(2) NULL,
    [PlacedUtc] datetime2(3) NULL,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Order_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Order_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Order] PRIMARY KEY CLUSTERED ([OrderId]),
    CONSTRAINT [FK_Order_Customer] FOREIGN KEY ([CustomerId]) REFERENCES [AppDbo].[Customer] ([CustomerId]) ON DELETE SET NULL,
    CONSTRAINT [CK_Order_Email] CHECK ([Email] LIKE '%_@_%'),
    CONSTRAINT [CK_Order_Status] CHECK ([Status] IN ('Pending','Paid','PartiallyShipped','Shipped','Delivered','Cancelled','Refunded')),
    CONSTRAINT [CK_Order_Amounts] CHECK ([SubtotalCents] >= 0 AND [ShippingCents] >= 0 AND [TaxCents] >= 0 AND [DiscountCents] >= 0),
    CONSTRAINT [CK_Order_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_Order_CustomerId] ON [AppDbo].[Order] ([CustomerId]);
GO

CREATE NONCLUSTERED INDEX [IX_Order_Email] ON [AppDbo].[Order] ([Email]);
GO

CREATE NONCLUSTERED INDEX [IX_Order_Status] ON [AppDbo].[Order] ([Status], [CreatedUtc]);
GO
