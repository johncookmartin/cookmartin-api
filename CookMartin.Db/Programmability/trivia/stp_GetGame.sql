CREATE PROCEDURE [trivia].[stp_GetGame]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [GameId], [DeckId], [Phase], [CurrentPosition], [RecapPosition], [ShowWinners], [IsActive],
           [MediaCommand], [MediaCommandSeq], [MediaStatus], [MediaStatusPosition], [StartedDate], [EndedDate], [DismissedDate]
    FROM [trivia].[Games]
    WHERE [GameId] = @GameId;
END
