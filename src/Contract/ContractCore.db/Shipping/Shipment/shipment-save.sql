CREATE PROCEDURE [App].[shipment-save]
    @ShipmentId bigint = NULL,
    @OrderId bigint,
    @Carrier varchar(30) = NULL,
    @ServiceLevel varchar(50) = NULL,
    @TrackingNumber varchar(100) = NULL,
    @Status varchar(20) = 'pending',
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ShipmentId IS NULL
    BEGIN
        INSERT INTO [AppDbo].[Shipment] ([OrderId], [Carrier], [ServiceLevel], [TrackingNumber], [Status], [ShippedUtc], [DeliveredUtc], [JsonData])
        VALUES (@OrderId, @Carrier, @ServiceLevel, @TrackingNumber, @Status,
            CASE WHEN @Status <> 'pending' THEN SYSUTCDATETIME() END,
            CASE WHEN @Status = 'delivered' THEN SYSUTCDATETIME() END,
            @JsonData);

        SET @ShipmentId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE  [AppDbo].[Shipment]
        SET     [Carrier] = @Carrier
                ,[ServiceLevel] = @ServiceLevel
                ,[TrackingNumber] = @TrackingNumber
                ,[Status] = @Status
                ,[ShippedUtc] = CASE WHEN @Status <> 'pending' AND [ShippedUtc] IS NULL THEN SYSUTCDATETIME() ELSE [ShippedUtc] END
                ,[DeliveredUtc] = CASE WHEN @Status = 'delivered' AND [DeliveredUtc] IS NULL THEN SYSUTCDATETIME() ELSE [DeliveredUtc] END
                ,[JsonData] = @JsonData
                ,[ModifiedUtc] = SYSUTCDATETIME()
        WHERE   [ShipmentId] = @ShipmentId
          AND   [OrderId] = @OrderId;

        IF @@ROWCOUNT = 0 THROW 51001, 'not-found: shipment', 1;
    END;

    EXEC [App].[shipment-get] @ShipmentId = @ShipmentId;
END;
