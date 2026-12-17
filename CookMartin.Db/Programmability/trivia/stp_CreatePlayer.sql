CREATE PROCEDURE [trivia].[stp_CreatePlayer]
    @PlayerId    UNIQUEIDENTIFIER,
    @GameId      INT,
    @Name        NVARCHAR(40),
    @Avatar      NVARCHAR(40),
    @DeviceToken UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [trivia].[Players] ([PlayerId], [GameId], [Name], [Avatar], [DeviceToken])
    VALUES (@PlayerId, @GameId, @Name, @Avatar, @DeviceToken);
END
