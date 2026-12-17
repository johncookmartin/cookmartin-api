CREATE PROCEDURE [trivia].[stp_GetDecks]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [DeckId], [Title], [CreatedDate]
    FROM [trivia].[Decks]
    ORDER BY [CreatedDate] DESC;
END
