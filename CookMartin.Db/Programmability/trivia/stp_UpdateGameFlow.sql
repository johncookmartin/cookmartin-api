CREATE PROCEDURE [trivia].[stp_UpdateGameFlow]
    @GameId           INT,
    @ExpectedPhase    NVARCHAR(20),
    @ExpectedPosition INT,
    @Phase            NVARCHAR(20),
    @CurrentPosition  INT,
    @RecapPosition    INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    UPDATE [trivia].[Games]
    SET [MediaCommand] = CASE WHEN [CurrentPosition] <> @CurrentPosition THEN NULL ELSE [MediaCommand] END,
        [MediaStatus]  = CASE WHEN [CurrentPosition] <> @CurrentPosition THEN NULL ELSE [MediaStatus] END,
        [Phase]           = @Phase,
        [CurrentPosition] = @CurrentPosition,
        [RecapPosition]   = @RecapPosition
    WHERE [GameId] = @GameId
      AND [Phase] = @ExpectedPhase
      AND [CurrentPosition] = @ExpectedPosition;

    IF @@ROWCOUNT = 0
        THROW 50020, 'The game moved on, try again', 1;

    IF @Phase = 'Slides'
       AND NOT EXISTS (SELECT 1 FROM [trivia].[ShownSlides] WHERE [GameId] = @GameId AND [Position] = @CurrentPosition)
        INSERT INTO [trivia].[ShownSlides] ([GameId], [Position]) VALUES (@GameId, @CurrentPosition);

    COMMIT;
END
