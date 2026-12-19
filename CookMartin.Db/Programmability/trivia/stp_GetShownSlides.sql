CREATE PROCEDURE [trivia].[stp_GetShownSlides]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Position] FROM [trivia].[ShownSlides] WHERE [GameId] = @GameId ORDER BY [Position];
END
