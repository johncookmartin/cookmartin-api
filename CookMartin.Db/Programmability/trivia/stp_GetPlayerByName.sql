CREATE PROCEDURE [trivia].[stp_GetPlayerByName]
    @Name NVARCHAR(40)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PlayerId], [Name], [Avatar], [DeviceToken], [IsRemoved], [JoinedDate]
    FROM [trivia].[Players]
    WHERE [Name] = @Name AND [IsRemoved] = 0;
END
