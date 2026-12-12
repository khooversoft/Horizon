CREATE PROCEDURE [App].[image-get]
    @ImageId bigint = NULL,
    @ImageKey nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ImageId IS NULL AND @ImageKey IS NULL THROW 51000, 'invalid-argument: ImageId or ImageKey required', 1;

    SELECT  *
    FROM    [AppDbo].[image-read]
    WHERE   (@ImageId IS NOT NULL AND [ImageId] = @ImageId)
       OR   (@ImageId IS NULL AND [ImageKey] = @ImageKey);
END;
