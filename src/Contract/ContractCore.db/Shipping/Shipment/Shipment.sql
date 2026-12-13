CREATE TABLE [AppDbo].[Shipment]
(
    [ShipmentId] bigint IDENTITY(1,1) NOT NULL,
    [OrderId] bigint NOT NULL,
    [Carrier] varchar(30) NULL,
    [ServiceLevel] varchar(50) NULL,
    [TrackingNumber] varchar(100) NULL,
    [Status] varchar(20) NOT NULL CONSTRAINT [DF_Shipment_Status] DEFAULT ('Pending'),
    [ShippedUtc] datetime2(3) NULL,
    [DeliveredUtc] datetime2(3) NULL,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Shipment_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Shipment_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Shipment] PRIMARY KEY CLUSTERED ([ShipmentId]),
    CONSTRAINT [FK_Shipment_Order] FOREIGN KEY ([OrderId]) REFERENCES [AppDbo].[Order] ([OrderId]) ON DELETE CASCADE,
    CONSTRAINT [CK_Shipment_Status] CHECK ([Status] IN ('Pending','Shipped','InTransit','Delivered','Returned','Exception')),
    CONSTRAINT [CK_Shipment_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_Shipment_OrderId]
    ON [AppDbo].[Shipment] ([OrderId]);
GO

CREATE NONCLUSTERED INDEX [IX_Shipment_TrackingNumber]
    ON [AppDbo].[Shipment] ([TrackingNumber])
    WHERE [TrackingNumber] IS NOT NULL;
GO
