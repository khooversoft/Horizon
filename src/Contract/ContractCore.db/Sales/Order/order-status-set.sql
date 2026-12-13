CREATE PROCEDURE [App].[order-status-set]
    @OrderId bigint,
    @Status varchar(20)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @Current varchar(20) = (SELECT [Status] FROM [AppDbo].[Order] WITH (UPDLOCK) WHERE [OrderId] = @OrderId);

    IF @Current IS NULL THROW 51001, 'not-found: order', 1;
    IF @Status = 'Cancelled' AND @Current NOT IN ('Pending','Paid') THROW 51002, 'conflict: order cannot be cancelled', 1;

    IF @Status = 'Cancelled'
    BEGIN
        UPDATE  v
        SET     [StockQty] = v.[StockQty] + i.[Quantity]
                ,[ModifiedUtc] = SYSUTCDATETIME()
        FROM    [AppDbo].[Variant] v
        JOIN    (SELECT [VariantId], SUM([Quantity]) AS [Quantity] FROM [AppDbo].[OrderItem] WHERE [OrderId] = @OrderId GROUP BY [VariantId]) i
                ON i.[VariantId] = v.[VariantId];
    END;

    UPDATE  [AppDbo].[Order]
    SET     [Status] = @Status
            ,[PlacedUtc] = CASE WHEN @Status = 'Paid' AND [PlacedUtc] IS NULL THEN SYSUTCDATETIME() ELSE [PlacedUtc] END
            ,[ModifiedUtc] = SYSUTCDATETIME()
    WHERE   [OrderId] = @OrderId;

    COMMIT TRANSACTION;

    EXEC [App].[order-get] @OrderId = @OrderId;
END;
