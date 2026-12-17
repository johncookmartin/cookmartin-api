CREATE PROCEDURE [trivia].[stp_RotateDeviceToken]
    @PlayerId    UNIQUEIDENTIFIER,
    @DeviceToken UNIQUEIDENTIFIER,
    @Avatar      NVARCHAR(40)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Players]
    SET [DeviceToken] = @DeviceToken, [Avatar] = @Avatar
    WHERE [PlayerId] = @PlayerId;
END
