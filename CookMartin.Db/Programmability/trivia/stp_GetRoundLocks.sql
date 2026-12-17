CREATE PROCEDURE [trivia].[stp_GetRoundLocks]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [GameId], [RoundNumber], [LockedDate] FROM [trivia].[RoundLocks] WHERE [GameId] = @GameId ORDER BY [RoundNumber];
END
