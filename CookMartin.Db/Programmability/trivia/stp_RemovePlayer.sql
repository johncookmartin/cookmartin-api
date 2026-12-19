CREATE PROCEDURE [trivia].[stp_RemovePlayer]
    @PlayerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Players] SET [IsRemoved] = 1 WHERE [PlayerId] = @PlayerId;
END
