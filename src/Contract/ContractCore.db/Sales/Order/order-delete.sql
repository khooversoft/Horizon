CREATE PROCEDURE [App].[order-delete]
    @OrderId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Status check, stock restore and the multi-table delete must be atomic
    BEGIN TRANSACTION;

    DECLARE @Current varchar(20) = (SELECT [Status] FROM [AppDbo].[Order] WITH (UPDLOCK) WHERE [OrderId] = @OrderId);

    IF @Current IS NULL THROW 51001, 'not-found: order', 1;
    IF @Current NOT IN ('Pending','Cancelled') THROW 51002, 'conflict: only pending or cancelled orders can be deleted', 1;

    -- Pending orders still hold reserved stock; cancelled orders already returned it
    IF @Current = 'Pending'
    BEGIN
        UPDATE  v
        SET     [StockQty] = v.[StockQty] + i.[Quantity]
                ,[ModifiedUtc] = SYSUTCDATETIME()
        FROM    [AppDbo].[Variant] v
        JOIN    (SELECT [VariantId], SUM([Quantity]) AS [Quantity] FROM [AppDbo].[OrderItem] WHERE [OrderId] = @OrderId GROUP BY [VariantId]) i
                ON i.[VariantId] = v.[VariantId];
    END;

    -- [ShipmentItem] -> [OrderItem] is NO ACTION, so remove shipment lines before the cascade
    DELETE  si
    FROM    [AppDbo].[ShipmentItem] si
    JOIN    [AppDbo].[Shipment] s ON s.[ShipmentId] = si.[ShipmentId]
    WHERE   s.[OrderId] = @OrderId;

    -- Cascades to [OrderItem], [Payment], [Shipment] and [TrackingEvent]
    DELETE FROM [AppDbo].[Order]
    WHERE   [OrderId] = @OrderId;

    COMMIT TRANSACTION;
END;
