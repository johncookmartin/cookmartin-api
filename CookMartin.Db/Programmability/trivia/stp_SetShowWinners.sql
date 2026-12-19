CREATE PROCEDURE [trivia].[stp_SetShowWinners]
    @GameId      INT,
    @ShowWinners BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Games] SET [ShowWinners] = @ShowWinners WHERE [GameId] = @GameId;
END
