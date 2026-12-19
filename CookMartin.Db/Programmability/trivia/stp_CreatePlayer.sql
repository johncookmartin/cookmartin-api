CREATE PROCEDURE [trivia].[stp_CreatePlayer]
    @PlayerId    UNIQUEIDENTIFIER,
    @Name        NVARCHAR(40),
    @Avatar      NVARCHAR(40),
    @DeviceToken UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [trivia].[Players] ([PlayerId], [Name], [Avatar], [DeviceToken])
    VALUES (@PlayerId, @Name, @Avatar, @DeviceToken);
END
