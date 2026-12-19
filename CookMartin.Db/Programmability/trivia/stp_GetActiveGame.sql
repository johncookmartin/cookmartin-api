CREATE PROCEDURE [trivia].[stp_GetActiveGame]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [GameId], [DeckId], [Phase], [CurrentPosition], [RecapPosition], [ShowWinners], [IsActive],
           [MediaCommand], [MediaCommandSeq], [MediaStatus], [MediaStatusPosition], [StartedDate], [EndedDate], [DismissedDate]
    FROM [trivia].[Games]
    WHERE [IsActive] = 1;
END
