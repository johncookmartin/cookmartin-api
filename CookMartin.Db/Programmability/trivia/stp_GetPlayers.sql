CREATE PROCEDURE [trivia].[stp_GetPlayers]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PlayerId], [Name], [Avatar], [DeviceToken], [IsRemoved], [JoinedDate]
    FROM [trivia].[Players]
    WHERE [IsRemoved] = 0
    ORDER BY [JoinedDate];
END
