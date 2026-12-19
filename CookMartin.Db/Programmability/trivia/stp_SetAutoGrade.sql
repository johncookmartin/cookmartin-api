CREATE PROCEDURE [trivia].[stp_SetAutoGrade]
    @PlayerId   UNIQUEIDENTIFIER,
    @GameId     INT,
    @SlideId    INT,
    @AutoPoints DECIMAL(6,2),
    @IsMatched  BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [trivia].[Answers]
    SET [AutoPoints] = @AutoPoints, [IsMatched] = @IsMatched
    WHERE [PlayerId] = @PlayerId AND [GameId] = @GameId AND [SlideId] = @SlideId;
END
