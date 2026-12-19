CREATE PROCEDURE [trivia].[stp_GetRecentGames]
    @SinceUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [GameId], [DeckId], [Phase], [CurrentPosition], [RecapPosition], [ShowWinners], [IsActive],
           [MediaCommand], [MediaCommandSeq], [MediaStatus], [MediaStatusPosition], [StartedDate], [EndedDate], [DismissedDate]
    FROM [trivia].[Games]
    WHERE [StartedDate] >= @SinceUtc
    ORDER BY [StartedDate] DESC;
END
