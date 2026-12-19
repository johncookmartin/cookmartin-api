CREATE PROCEDURE [trivia].[stp_GetSlidesByDeck]
    @DeckId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [SlideId], [DeckId], [Position], [RoundNumber], [Kind], [Title], [Text], [PhotoUrl], [VideoUrl], [AudioUrl],
           [QuestionType], [OptionsJson], [Answer], [AcceptJson], [Points]
    FROM [trivia].[Slides]
    WHERE [DeckId] = @DeckId
    ORDER BY [Position];
END
