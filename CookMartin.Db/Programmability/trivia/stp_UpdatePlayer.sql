CREATE PROCEDURE [trivia].[stp_UpdatePlayer]
    @PlayerId    UNIQUEIDENTIFIER,
    @DeviceToken UNIQUEIDENTIFIER,
    @Name        NVARCHAR(40),
    @Avatar      NVARCHAR(40)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Players]
    SET [Name] = @Name, [Avatar] = @Avatar
    WHERE [PlayerId] = @PlayerId AND [DeviceToken] = @DeviceToken AND [IsRemoved] = 0;

    IF @@ROWCOUNT = 0 THROW 50021, 'PlayerNotFound', 1;
END
