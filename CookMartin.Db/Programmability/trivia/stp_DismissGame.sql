CREATE PROCEDURE [trivia].[stp_DismissGame]
    @GameId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Games]
    SET [DismissedDate] = GETUTCDATE()
    WHERE [GameId] = @GameId AND [IsActive] = 0;

    IF @@ROWCOUNT = 0 THROW 50022, 'End the game first', 1;
END
