CREATE TABLE [AppDbo].[CustomerFavorite]
(
    [CustomerFavoriteId] bigint IDENTITY(1,1) NOT NULL,
    [CustomerId] bigint NOT NULL,
    [ProductKey] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_CustomerFavorite] PRIMARY KEY CLUSTERED ([CustomerFavoriteId]),
    CONSTRAINT [FK_CustomerFavorite_Customer] FOREIGN KEY ([CustomerId]) REFERENCES [AppDbo].[Customer] ([CustomerId]) ON DELETE CASCADE,
    CONSTRAINT [FK_CustomerFavorite_Product] FOREIGN KEY ([ProductKey]) REFERENCES [AppDbo].[Product] ([ProductKey]) ON DELETE CASCADE,
    CONSTRAINT [CK_CustomerFavorite_ProductKey]  CHECK (LEN(TRIM([ProductKey])) > 0),
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UQ_CustomerFavorite_Customer_Variant] ON [AppDbo].[CustomerFavorite] ([CustomerId], [ProductKey]);
GO