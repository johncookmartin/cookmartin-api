CREATE PROCEDURE [trivia].[stp_GetAnswers]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.[PlayerId], a.[SlideId], a.[GameId], a.[Value], a.[AutoPoints], a.[IsMatched], a.[OverridePoints], a.[UpdatedDate]
    FROM [trivia].[Answers] a
    JOIN [trivia].[Players] p ON p.[PlayerId] = a.[PlayerId] AND p.[IsRemoved] = 0
    WHERE a.[GameId] = @GameId;
END
