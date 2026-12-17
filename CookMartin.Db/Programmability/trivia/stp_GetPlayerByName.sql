CREATE PROCEDURE [trivia].[stp_GetPlayerByName]
    @GameId INT,
    @Name   NVARCHAR(40)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PlayerId], [GameId], [Name], [Avatar], [DeviceToken], [IsRemoved], [JoinedDate]
    FROM [trivia].[Players]
    WHERE [GameId] = @GameId AND [Name] = @Name AND [IsRemoved] = 0;
END
