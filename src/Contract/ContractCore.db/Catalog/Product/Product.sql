CREATE TABLE [AppDbo].[Product]
(
    [ProductId] bigint IDENTITY(1,1) NOT NULL,
    [ProductKey] nvarchar(100) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NULL,
    [BasePriceCents] int NOT NULL,
    [CurrencyCode] char(3) NOT NULL CONSTRAINT [DF_Product_CurrencyCode] DEFAULT ('USD'),
    [Status] varchar(20) NOT NULL CONSTRAINT [DF_Product_Status] DEFAULT ('draft'),
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Product_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Product_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Product] PRIMARY KEY CLUSTERED ([ProductId]),
    CONSTRAINT [UQ_Product_ProductKey] UNIQUE NONCLUSTERED ([ProductKey]),
    CONSTRAINT [CK_Product_ProductKey] CHECK (LEN(TRIM([ProductKey])) > 0),
    CONSTRAINT [CK_Product_BasePriceCents] CHECK ([BasePriceCents] >= 0),
    CONSTRAINT [CK_Product_Status] CHECK ([Status] IN ('draft','active','archived')),
    CONSTRAINT [CK_Product_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_Product_Status] ON [AppDbo].[Product] ([Status]);
GO
