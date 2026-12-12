CREATE VIEW [AppDbo].[customer-read]
AS
SELECT  t.[CustomerId]
        ,t.[Email]
        ,t.[FirstName]
        ,t.[LastName]
        ,t.[Phone]
        ,t.[CreatedUtc]
        ,t.[ModifiedUtc]
        ,t.[JsonData]
FROM    [AppDbo].[Customer] t;
