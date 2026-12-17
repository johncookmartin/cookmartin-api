CREATE PROCEDURE [trivia].[stp_GetPlayers]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PlayerId], [GameId], [Name], [Avatar], [DeviceToken], [IsRemoved], [JoinedDate]
    FROM [trivia].[Players]
    WHERE [GameId] = @GameId AND [IsRemoved] = 0
    ORDER BY [JoinedDate];
END
