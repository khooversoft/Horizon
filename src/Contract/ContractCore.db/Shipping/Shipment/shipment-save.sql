CREATE PROCEDURE [App].[shipment-save]
    @ShipmentId bigint = NULL OUTPUT,
    @OrderId bigint,
    @Carrier varchar(30) = NULL,
    @ServiceLevel varchar(50) = NULL,
    @TrackingNumber varchar(100) = NULL,
    @Status varchar(20) = 'Pending',
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result TABLE (ShipmentId bigint);

    -- An existing shipment can only be updated under the order that owns it
    MERGE [AppDbo].[Shipment] WITH (HOLDLOCK) AS t
    USING (SELECT @ShipmentId AS [ShipmentId], @OrderId AS [OrderId]) AS s
        ON t.[ShipmentId] = s.[ShipmentId] AND t.[OrderId] = s.[OrderId]
    WHEN MATCHED THEN
        UPDATE SET  [Carrier] = @Carrier
                    ,[ServiceLevel] = @ServiceLevel
                    ,[TrackingNumber] = @TrackingNumber
                    ,[Status] = @Status
                    ,[ShippedUtc] = CASE WHEN @Status <> 'Pending' AND t.[ShippedUtc] IS NULL THEN SYSUTCDATETIME() ELSE t.[ShippedUtc] END
                    ,[DeliveredUtc] = CASE WHEN @Status = 'Delivered' AND t.[DeliveredUtc] IS NULL THEN SYSUTCDATETIME() ELSE t.[DeliveredUtc] END
                    ,[JsonData] = @JsonData
                    ,[ModifiedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET AND @ShipmentId IS NULL THEN
        INSERT ([OrderId], [Carrier], [ServiceLevel], [TrackingNumber], [Status], [ShippedUtc], [DeliveredUtc], [JsonData])
        VALUES (@OrderId, @Carrier, @ServiceLevel, @TrackingNumber, @Status,
            CASE WHEN @Status <> 'Pending' THEN SYSUTCDATETIME() END,
            CASE WHEN @Status = 'Delivered' THEN SYSUTCDATETIME() END,
            @JsonData)

    OUTPUT inserted.ShipmentId INTO @Result;

    -- Return new IDs
    SELECT ShipmentId AS 'Id' FROM @Result;
END;
