CREATE PROCEDURE [trivia].[stp_UpsertAnswer]
    @PlayerId    UNIQUEIDENTIFIER,
    @DeviceToken UNIQUEIDENTIFIER,
    @SlideId     INT,
    @Value       NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @GameId INT, @Token UNIQUEIDENTIFIER, @Removed BIT, @Round INT;

    SELECT @Token = [DeviceToken], @Removed = [IsRemoved]
    FROM [trivia].[Players] WITH (UPDLOCK)
    WHERE [PlayerId] = @PlayerId;

    IF @Token IS NULL OR @Removed = 1 THROW 50011, 'PlayerRemoved', 1;
    IF @Token <> @DeviceToken THROW 50012, 'DeviceReplaced', 1;

    SELECT @GameId = [GameId] FROM [trivia].[Games] WHERE [IsActive] = 1;

    SELECT @Round = s.[RoundNumber]
    FROM [trivia].[Slides] s
    JOIN [trivia].[Games] g ON g.[DeckId] = s.[DeckId] AND g.[GameId] = @GameId
    JOIN [trivia].[ShownSlides] ss ON ss.[GameId] = @GameId AND ss.[Position] = s.[Position]
    WHERE s.[SlideId] = @SlideId AND s.[Kind] = 'question';

    IF @Round IS NULL THROW 50014, 'NotShown', 1;

    IF EXISTS (SELECT 1 FROM [trivia].[RoundLocks] WITH (UPDLOCK, HOLDLOCK) WHERE [GameId] = @GameId AND [RoundNumber] = @Round)
        THROW 50001, 'RoundLocked', 1;

    MERGE [trivia].[Answers] WITH (HOLDLOCK) AS t
    USING (SELECT @PlayerId AS PlayerId, @GameId AS GameId, @SlideId AS SlideId) AS s
        ON t.[PlayerId] = s.PlayerId AND t.[GameId] = s.GameId AND t.[SlideId] = s.SlideId
    WHEN MATCHED THEN
        UPDATE SET [Value] = @Value, [UpdatedDate] = GETUTCDATE()
    WHEN NOT MATCHED THEN
        INSERT ([PlayerId], [SlideId], [GameId], [Value]) VALUES (@PlayerId, @SlideId, @GameId, @Value);

    COMMIT;
END
