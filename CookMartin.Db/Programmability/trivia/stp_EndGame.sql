CREATE PROCEDURE [trivia].[stp_EndGame]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Games]
    SET [Phase] = 'Final', [IsActive] = 0, [EndedDate] = GETUTCDATE()
    WHERE [GameId] = @GameId;
END
