CREATE TABLE [AppDbo].[TrackingEvent]
(
    [TrackingEventId] bigint IDENTITY(1,1) NOT NULL,
    [ShipmentId] bigint NOT NULL,
    [StatusCode] varchar(40) NOT NULL,
    [Description] nvarchar(400) NULL,
    [Location] nvarchar(200) NULL,
    [EventUtc] datetime2(3) NOT NULL,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_TrackingEvent_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_TrackingEvent] PRIMARY KEY CLUSTERED ([TrackingEventId]),
    CONSTRAINT [FK_TrackingEvent_Shipment] FOREIGN KEY ([ShipmentId]) REFERENCES [AppDbo].[Shipment] ([ShipmentId]) ON DELETE CASCADE,
    CONSTRAINT [CK_TrackingEvent_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_TrackingEvent_ShipmentId]
    ON [AppDbo].[TrackingEvent] ([ShipmentId], [EventUtc]);
GO
