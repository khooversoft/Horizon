CREATE TABLE [AppDbo].[Payment]
(
    [PaymentId] bigint IDENTITY(1,1) NOT NULL,
    [OrderId] bigint NOT NULL,
    [Provider] varchar(30) NOT NULL,
    [ProviderRef] varchar(100) NULL,
    [Status] varchar(20) NOT NULL CONSTRAINT [DF_Payment_Status] DEFAULT ('pending'),
    [AmountCents] int NOT NULL,
    [CurrencyCode] char(3) NOT NULL CONSTRAINT [DF_Payment_CurrencyCode] DEFAULT ('USD'),
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Payment_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Payment_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Payment] PRIMARY KEY CLUSTERED ([PaymentId]),
    CONSTRAINT [FK_Payment_Order] FOREIGN KEY ([OrderId]) REFERENCES [AppDbo].[Order] ([OrderId]) ON DELETE CASCADE,
    CONSTRAINT [CK_Payment_Status] CHECK ([Status] IN ('pending','authorized','captured','failed','refunded')),
    CONSTRAINT [CK_Payment_AmountCents] CHECK ([AmountCents] >= 0),
    CONSTRAINT [CK_Payment_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_Payment_OrderId] ON [AppDbo].[Payment] ([OrderId]);
GO

CREATE UNIQUE NONCLUSTERED INDEX [IX_Payment_ProviderRef]
    ON [AppDbo].[Payment] ([Provider], [ProviderRef])
    WHERE [ProviderRef] IS NOT NULL;
GO
