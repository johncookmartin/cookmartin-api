CREATE PROCEDURE [trivia].[stp_SetOverrideGrade]
    @PlayerId       UNIQUEIDENTIFIER,
    @GameId         INT,
    @SlideId        INT,
    @OverridePoints DECIMAL(6,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @OverridePoints IS NOT NULL
       AND (@OverridePoints < 0 OR @OverridePoints > ISNULL((SELECT [Points] FROM [trivia].[Slides] WHERE [SlideId] = @SlideId), 0))
        THROW 50013, 'OverridePoints out of range', 1;

    UPDATE [trivia].[Answers]
    SET [OverridePoints] = @OverridePoints
    WHERE [PlayerId] = @PlayerId AND [GameId] = @GameId AND [SlideId] = @SlideId;
END
