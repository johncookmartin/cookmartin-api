CREATE PROCEDURE [trivia].[stp_SetMediaCommand]
    @GameId  INT,
    @Command NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Games]
    SET [MediaCommand] = @Command, [MediaCommandSeq] = [MediaCommandSeq] + 1
    WHERE [GameId] = @GameId;
END
