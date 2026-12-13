CREATE TABLE [AppDbo].[ShipmentItem]
(
    [ShipmentItemId] bigint IDENTITY(1,1) NOT NULL,
    [ShipmentId] bigint NOT NULL,
    [OrderItemId] bigint NOT NULL,
    [Quantity] int NOT NULL,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ShipmentItem_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_ShipmentItem] PRIMARY KEY CLUSTERED ([ShipmentItemId]),
    CONSTRAINT [UQ_ShipmentItem_Shipment_OrderItem] UNIQUE NONCLUSTERED ([ShipmentId], [OrderItemId]),
    CONSTRAINT [FK_ShipmentItem_Shipment] FOREIGN KEY ([ShipmentId]) REFERENCES [AppDbo].[Shipment] ([ShipmentId]) ON DELETE CASCADE,
    -- NO ACTION: a cascade here would create multiple cascade paths from [Order]; [App].[order-delete] removes these rows explicitly
    CONSTRAINT [FK_ShipmentItem_OrderItem] FOREIGN KEY ([OrderItemId]) REFERENCES [AppDbo].[OrderItem] ([OrderItemId]),
    CONSTRAINT [CK_ShipmentItem_Quantity] CHECK ([Quantity] > 0),
    CONSTRAINT [CK_ShipmentItem_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_ShipmentItem_OrderItemId]
    ON [AppDbo].[ShipmentItem] ([OrderItemId]) INCLUDE ([Quantity]);
GO
