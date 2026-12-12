CREATE VIEW [AppDbo].[order-item-read]
AS
SELECT  t.[OrderItemId]
        ,t.[OrderId]
        ,t.[VariantId]
        ,t.[Sku]
        ,t.[ProductName]
        ,t.[Size]
        ,t.[Color]
        ,t.[UnitPriceCents]
        ,t.[Quantity]
        ,t.[LineTotalCents]
        ,COALESCE(s.[ShippedQty], 0) AS [ShippedQty]
        ,t.[CreatedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[OrderItem] t
LEFT JOIN
(
    SELECT  [OrderItemId], SUM([Quantity]) AS [ShippedQty]
    FROM    [AppDbo].[ShipmentItem]
    GROUP BY [OrderItemId]
) s ON s.[OrderItemId] = t.[OrderItemId];
