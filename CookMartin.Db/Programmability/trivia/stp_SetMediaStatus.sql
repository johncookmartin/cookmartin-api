CREATE PROCEDURE [trivia].[stp_SetMediaStatus]
    @GameId   INT,
    @Position INT,
    @Status   NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Games]
    SET [MediaStatus] = @Status, [MediaStatusPosition] = @Position
    WHERE [GameId] = @GameId;
END
