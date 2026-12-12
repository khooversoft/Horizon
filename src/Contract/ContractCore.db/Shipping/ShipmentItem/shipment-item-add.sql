CREATE PROCEDURE [App].[shipment-item-add]
    @ShipmentId bigint,
    @OrderItemId bigint,
    @Quantity int,
    @JsonData varchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Quantity IS NULL OR @Quantity <= 0 THROW 51000, 'invalid-argument: Quantity', 1;

    BEGIN TRANSACTION;

    DECLARE @Ordered int, @Shipped int;

    SELECT  @Ordered = oi.[Quantity]
    FROM    [AppDbo].[OrderItem] oi WITH (UPDLOCK)
    JOIN    [AppDbo].[Shipment] s ON s.[OrderId] = oi.[OrderId]
    WHERE   oi.[OrderItemId] = @OrderItemId
      AND   s.[ShipmentId] = @ShipmentId;

    IF @Ordered IS NULL THROW 51001, 'not-found: order item for shipment order', 1;

    SELECT  @Shipped = COALESCE(SUM([Quantity]), 0)
    FROM    [AppDbo].[ShipmentItem]
    WHERE   [OrderItemId] = @OrderItemId;

    IF @Shipped + @Quantity > @Ordered THROW 51002, 'conflict: Quantity exceeds unshipped Quantity', 1;

    INSERT INTO [AppDbo].[ShipmentItem] ([ShipmentId], [OrderItemId], [Quantity], [JsonData])
    VALUES (@ShipmentId, @OrderItemId, @Quantity, @JsonData);

    COMMIT TRANSACTION;

    EXEC [App].[shipment-get] @ShipmentId = @ShipmentId;
END;
