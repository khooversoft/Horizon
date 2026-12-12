CREATE VIEW [AppDbo].[shipment-read]
AS
SELECT  t.[ShipmentId]
        ,t.[OrderId]
        ,t.[Carrier]
        ,t.[ServiceLevel]
        ,t.[TrackingNumber]
        ,t.[Status]
        ,t.[ShippedUtc]
        ,t.[DeliveredUtc]
        ,t.[CreatedUtc]
        ,t.[ModifiedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[Shipment] t;
