CREATE PROCEDURE [trivia].[stp_GetPlayer]
    @PlayerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PlayerId], [GameId], [Name], [Avatar], [DeviceToken], [IsRemoved], [JoinedDate]
    FROM [trivia].[Players]
    WHERE [PlayerId] = @PlayerId;
END
