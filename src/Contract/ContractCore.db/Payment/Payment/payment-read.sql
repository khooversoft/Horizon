CREATE VIEW [AppDbo].[payment-read]
AS
SELECT  t.[PaymentId]
        ,t.[OrderId]
        ,t.[Provider]
        ,t.[ProviderRef]
        ,t.[Status]
        ,t.[AmountCents]
        ,t.[CurrencyCode]
        ,t.[CreatedUtc]
        ,t.[ModifiedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[Payment] t;
