CREATE VIEW [AppDbo].[shipment-item-read]
AS
SELECT  t.[ShipmentItemId]
        ,t.[ShipmentId]
        ,t.[OrderItemId]
        ,oi.[Sku]
        ,oi.[ProductName]
        ,oi.[Size]
        ,oi.[Color]
        ,t.[Quantity]
        ,t.[CreatedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[ShipmentItem] t
JOIN    [AppDbo].[OrderItem] oi ON oi.[OrderItemId] = t.[OrderItemId];
